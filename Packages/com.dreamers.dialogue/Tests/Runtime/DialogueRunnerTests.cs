using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dreamers.Dialogue.Compilation;
using Dreamers.Dialogue.Execution;
using Dreamers.Dialogue.Graph;
using NUnit.Framework;
using UnityEngine;

namespace Dreamers.Dialogue.Tests
{
    public sealed class DialogueRunnerTests
    {
        [Test]
        public async Task StartAsync_ExecutesLineActionAndTerminal()
        {
            var presenter = new FakePresentation();
            var action = new RecordingAction();
            var actions = new DialogueActionRegistry();
            actions.Register("record", () => action);
            var runner = new DialogueRunner(presenter, actions: actions);
            var graph = CompileGraph("main", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "line"),
                Node("line", DialogueNodeTypeIds.Line, "{\"speakerId\":\"guide\",\"text\":\"Welcome\"}", "action"),
                Node("action", DialogueNodeTypeIds.Action, "{\"actionId\":\"record\",\"payloadJson\":\"42\"}", "end"),
                Node("end", DialogueNodeTypeIds.Terminal, "{}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Completed));
            Assert.That(presenter.Lines.Select(line => line.Text), Is.EqualTo(new[] { "Welcome" }));
            Assert.That(presenter.Lines[0].SpeakerId, Is.EqualTo("guide"));
            Assert.That(action.Payloads, Is.EqualTo(new[] { "42" }));
            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.Completed));
            Assert.That(presenter.ClearReasons, Is.EqualTo(new[] { DialoguePresentationClearReason.Completed }));
        }

        [Test]
        public async Task StartAsync_ChoiceUsesSelectedOrderedConnection()
        {
            var presenter = new FakePresentation { SelectedChoiceIndex = 1 };
            var runner = new DialogueRunner(presenter);
            var graph = CompileGraph("choice", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "choice-node"),
                Node("choice-node", DialogueNodeTypeIds.Choice,
                    "{\"choices\":[{\"id\":\"left\",\"text\":\"Left\"},{\"id\":\"right\",\"text\":\"Right\"}]}",
                    "left-line", "right-line"),
                Node("left-line", DialogueNodeTypeIds.Line, "{\"text\":\"left path\"}"),
                Node("right-line", DialogueNodeTypeIds.Line, "{\"text\":\"right path\"}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Completed));
            Assert.That(presenter.ChoiceSets.Single().Choices.Select(choice => choice.Id), Is.EqualTo(new[] { "left", "right" }));
            Assert.That(presenter.Lines.Select(line => line.Text), Is.EqualTo(new[] { "right path" }));
        }

        [Test]
        public async Task StartAsync_BranchEvaluatesRegisteredCondition()
        {
            var presenter = new FakePresentation();
            var conditions = new DialogueConditionRegistry();
            conditions.Register("is-ready", () => new ConstantCondition(true));
            var runner = new DialogueRunner(presenter, conditions: conditions);
            var graph = CompileGraph("branch", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "branch-node"),
                Node("branch-node", DialogueNodeTypeIds.Branch,
                    "{\"conditionId\":\"is-ready\",\"payloadJson\":\"{}\"}", "ready", "not-ready"),
                Node("ready", DialogueNodeTypeIds.Line, "{\"text\":\"ready\"}"),
                Node("not-ready", DialogueNodeTypeIds.Line, "{\"text\":\"not ready\"}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Completed));
            Assert.That(presenter.Lines.Select(line => line.Text), Is.EqualTo(new[] { "ready" }));
        }

        [Test]
        public async Task StartAsync_NestedGraphReturnsToCallerContinuation()
        {
            var presenter = new FakePresentation();
            var resolver = new DialogueGraphResolver();
            resolver.Register(CompileGraph("nested", "nested-entry",
                Node("nested-entry", DialogueNodeTypeIds.Entry, "", "nested-line"),
                Node("nested-line", DialogueNodeTypeIds.Line, "{\"text\":\"inside\"}", "nested-end"),
                Node("nested-end", DialogueNodeTypeIds.Terminal, "{}")));
            var runner = new DialogueRunner(presenter, graphResolver: resolver);
            var graph = CompileGraph("main", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "call"),
                Node("call", DialogueNodeTypeIds.NestedGraph, "{\"graphId\":\"nested\"}", "return-line"),
                Node("return-line", DialogueNodeTypeIds.Line, "{\"text\":\"returned\"}", "end"),
                Node("end", DialogueNodeTypeIds.Terminal, "{}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Completed));
            Assert.That(presenter.Lines.Select(line => line.Text), Is.EqualTo(new[] { "inside", "returned" }));
        }

        [Test]
        public async Task StartAsync_UnknownNodeExecutorReturnsDiagnostic()
        {
            var runner = new DialogueRunner(new FakePresentation());
            var graph = CompileGraph("unknown-node", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "unknown"),
                Node("unknown", "custom-node", "{}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Failed));
            Assert.That(result.Diagnostics.Single().Code, Is.EqualTo("DIALOGUE_NODE_EXECUTOR_MISSING"));
        }

        [Test]
        public async Task StartAsync_UnknownActionReturnsDiagnostic()
        {
            var runner = new DialogueRunner(new FakePresentation());
            var graph = CompileGraph("unknown-action", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "action"),
                Node("action", DialogueNodeTypeIds.Action, "{\"actionId\":\"missing\"}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Failed));
            Assert.That(result.Diagnostics.Single().Code, Is.EqualTo("DIALOGUE_ACTION_UNKNOWN"));
        }

        [Test]
        public async Task StartAsync_UnknownConditionReturnsDiagnostic()
        {
            var runner = new DialogueRunner(new FakePresentation());
            var graph = CompileGraph("unknown-condition", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "branch"),
                Node("branch", DialogueNodeTypeIds.Branch, "{\"conditionId\":\"missing\"}", "yes", "no"),
                Node("yes", DialogueNodeTypeIds.Terminal, "{}"),
                Node("no", DialogueNodeTypeIds.Terminal, "{}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Failed));
            Assert.That(result.Diagnostics.Single().Code, Is.EqualTo("DIALOGUE_CONDITION_UNKNOWN"));
        }

        [Test]
        public async Task StartAsync_InvalidChoiceResponseReturnsDiagnostic()
        {
            var presenter = new FakePresentation { SelectedChoiceIndex = 4 };
            var runner = new DialogueRunner(presenter);
            var graph = CompileGraph("invalid-choice", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "choice-node"),
                Node("choice-node", DialogueNodeTypeIds.Choice,
                    "{\"choices\":[{\"id\":\"only\",\"text\":\"Only\"}]}", "end"),
                Node("end", DialogueNodeTypeIds.Terminal, "{}"));

            var result = await runner.StartAsync(graph);

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Failed));
            Assert.That(result.Diagnostics.Single().Code, Is.EqualTo("DIALOGUE_CHOICE_SELECTION_INVALID"));
        }

        [Test]
        public async Task Stop_CancelsPendingPresentation()
        {
            var presenter = new FakePresentation { PendingLine = new TaskCompletionSource<bool>() };
            var runner = new DialogueRunner(presenter);
            var graph = CreatePendingLineGraph("pending-line");
            var execution = runner.StartAsync(graph);

            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.WaitingForPlayer));
            runner.Stop();
            var result = await execution;

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Cancelled));
            Assert.That(result.StopReason, Is.EqualTo(DialogueStopReason.Requested));
            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.Cancelled));
            Assert.That(presenter.ClearReasons.Last(), Is.EqualTo(DialoguePresentationClearReason.Cancelled));
        }

        [Test]
        public async Task StartAsync_ExternalCancellationTokenCancelsPendingPresentation()
        {
            var presenter = new FakePresentation { PendingLine = new TaskCompletionSource<bool>() };
            var runner = new DialogueRunner(presenter);
            var cancellationSource = new CancellationTokenSource();
            var execution = runner.StartAsync(CreatePendingLineGraph("external-cancel"), cancellationSource.Token);

            cancellationSource.Cancel();
            var result = await execution;

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Cancelled));
            Assert.That(result.StopReason, Is.EqualTo(DialogueStopReason.ExternalCancellation));
            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.Cancelled));
            Assert.That(presenter.ClearReasons.Last(), Is.EqualTo(DialoguePresentationClearReason.Cancelled));
            cancellationSource.Dispose();
        }

        [Test]
        public async Task Stop_CancelsPendingAction()
        {
            var action = new PendingAction();
            var actions = new DialogueActionRegistry();
            actions.Register("pending", () => action);
            var presenter = new FakePresentation();
            var runner = new DialogueRunner(presenter, actions: actions);
            var graph = CompileGraph("pending-action", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "action"),
                Node("action", DialogueNodeTypeIds.Action, "{\"actionId\":\"pending\"}"));
            var execution = runner.StartAsync(graph);

            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.ExecutingActions));
            runner.Stop();
            action.Complete();
            var result = await execution;

            Assert.That(result.Status, Is.EqualTo(DialogueResultStatus.Cancelled));
            Assert.That(runner.CurrentSession.State, Is.EqualTo(DialogueExecutionState.Cancelled));
        }

        [Test]
        public async Task StartAsync_ReplacementRejectsStalePresenterCompletion()
        {
            var presenter = new FakePresentation
            {
                PendingLine = new TaskCompletionSource<bool>(),
                IgnoreLineCancellation = true
            };
            var runner = new DialogueRunner(presenter);
            var firstExecution = runner.StartAsync(CreatePendingLineGraph("old"));
            var oldGeneration = runner.CurrentSession.Generation;

            var replacementResult = await runner.StartAsync(CompileGraph("replacement", "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "end"),
                Node("end", DialogueNodeTypeIds.Terminal, "{}")));
            var clearsBeforeStaleCompletion = presenter.ClearReasons.ToArray();
            presenter.PendingLine.SetResult(true);
            var oldResult = await firstExecution;

            Assert.That(replacementResult.Status, Is.EqualTo(DialogueResultStatus.Completed));
            Assert.That(oldResult.Status, Is.EqualTo(DialogueResultStatus.Cancelled));
            Assert.That(runner.CurrentSession.Generation, Is.GreaterThan(oldGeneration));
            Assert.That(presenter.ClearReasons, Is.EqualTo(clearsBeforeStaleCompletion));
        }

        [Test]
        public void StateMachine_RejectsIllegalTransitionsWithoutChangingState()
        {
            var stateMachine = new DialogueStateMachine();

            var succeeded = stateMachine.TryTransition(DialogueExecutionState.Completed, out var error);

            Assert.That(succeeded, Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(stateMachine.State, Is.EqualTo(DialogueExecutionState.Idle));
        }

        private static CompiledDialogueGraph CreatePendingLineGraph(string graphId)
        {
            return CompileGraph(graphId, "entry",
                Node("entry", DialogueNodeTypeIds.Entry, "", "line"),
                Node("line", DialogueNodeTypeIds.Line, "{\"text\":\"waiting\"}"));
        }

        private static CompiledDialogueGraph CompileGraph(string graphId, string entryNodeId, params AuthoredNode[] nodes)
        {
            var authoredGraph = new AuthoredDialogueGraph(
                GraphId.From(graphId),
                1,
                1,
                NodeId.From(entryNodeId),
                nodes);
            var result = new DialogueGraphCompiler().Compile(authoredGraph);
            Assert.That(result.Succeeded, Is.True,
                string.Join("; ", result.Diagnostics.Select(diagnostic => diagnostic.Message)));
            return result.Graph;
        }

        private static AuthoredNode Node(string id, string type, string content, params string[] outgoingIds)
        {
            return new AuthoredNode(
                NodeId.From(id),
                NodeTypeId.From(type),
                content,
                outgoingIds.Select(NodeId.From));
        }

        private sealed class FakePresentation : IDialoguePresentation
        {
            public readonly List<DialogueLinePresentation> Lines = new List<DialogueLinePresentation>();
            public readonly List<DialogueChoiceSet> ChoiceSets = new List<DialogueChoiceSet>();
            public readonly List<DialoguePresentationClearReason> ClearReasons = new List<DialoguePresentationClearReason>();
            public int SelectedChoiceIndex { get; set; }
            public TaskCompletionSource<bool> PendingLine { get; set; }
            public bool IgnoreLineCancellation { get; set; }

            public async Awaitable PresentLineAsync(DialogueLinePresentation line, CancellationToken cancellationToken)
            {
                Lines.Add(line);
                if (PendingLine == null)
                {
                    await Task.CompletedTask;
                    return;
                }

                if (IgnoreLineCancellation)
                {
                    await PendingLine.Task;
                    return;
                }

                await AwaitWithCancellation(PendingLine.Task, cancellationToken);
            }

            public async Awaitable<int> PresentChoicesAsync(DialogueChoiceSet choices, CancellationToken cancellationToken)
            {
                ChoiceSets.Add(choices);
                await Task.CompletedTask;
                cancellationToken.ThrowIfCancellationRequested();
                return SelectedChoiceIndex;
            }

            public void Clear(DialoguePresentationClearReason reason)
            {
                ClearReasons.Add(reason);
            }

            private static async Task AwaitWithCancellation(Task task, CancellationToken cancellationToken)
            {
                var cancellation = new TaskCompletionSource<bool>();
                using (cancellationToken.Register(() => cancellation.TrySetResult(true)))
                {
                    var completedTask = await Task.WhenAny(task, cancellation.Task);
                    if (completedTask != task)
                    {
                        throw new OperationCanceledException(cancellationToken);
                    }

                    await task;
                }
            }
        }

        private sealed class RecordingAction : IDialogueAction
        {
            public readonly List<string> Payloads = new List<string>();

            public async Awaitable ExecuteAsync(DialogueContext context, string payloadJson, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Payloads.Add(payloadJson);
                await Task.CompletedTask;
            }
        }

        private sealed class PendingAction : IDialogueAction
        {
            private readonly TaskCompletionSource<bool> _completion = new TaskCompletionSource<bool>();

            public async Awaitable ExecuteAsync(DialogueContext context, string payloadJson, CancellationToken cancellationToken)
            {
                await _completion.Task;
            }

            public void Complete()
            {
                _completion.SetResult(true);
            }
        }

        private sealed class ConstantCondition : IDialogueCondition
        {
            private readonly bool _result;

            public ConstantCondition(bool result)
            {
                _result = result;
            }

            public bool Evaluate(DialogueContext context, string payloadJson)
            {
                return _result;
            }
        }
    }
}