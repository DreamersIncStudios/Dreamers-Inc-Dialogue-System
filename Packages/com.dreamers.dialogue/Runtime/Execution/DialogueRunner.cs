using System;
using System.Threading;
using Dreamers.Dialogue.Compilation;
using Dreamers.Dialogue.Graph;
using UnityEngine;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueRunner
    {
        private readonly IDialoguePresentation _presentation;
        private readonly DialogueRunnerOptions _options;
        private long _generation;

        public DialogueNodeExecutorRegistry NodeExecutors { get; }
        public DialogueActionRegistry Actions { get; }
        public DialogueConditionRegistry Conditions { get; }
        public IDialogueGraphResolver GraphResolver { get; }
        public DialogueServiceRegistry Services { get; }
        public bool IsRunning => CurrentSession != null && CurrentSession.IsRunning;
        public DialogueSession CurrentSession { get; private set; }

        public DialogueRunner(
            IDialoguePresentation presentation,
            DialogueNodeExecutorRegistry nodeExecutors = null,
            DialogueActionRegistry actions = null,
            DialogueConditionRegistry conditions = null,
            IDialogueGraphResolver graphResolver = null,
            DialogueServiceRegistry services = null,
            DialogueRunnerOptions options = null)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            NodeExecutors = nodeExecutors ?? BuiltInDialogueNodeExecutors.CreateRegistry();
            Actions = actions ?? new DialogueActionRegistry();
            Conditions = conditions ?? new DialogueConditionRegistry();
            GraphResolver = graphResolver;
            Services = services ?? new DialogueServiceRegistry();
            _options = options ?? new DialogueRunnerOptions();
        }

        public async Awaitable<DialogueResult> StartAsync(
            CompiledDialogueGraph graph,
            CancellationToken cancellationToken = default)
        {
            if (graph == null)
            {
                return DialogueResult.Failed(new DialogueDiagnostic(
                    "DIALOGUE_GRAPH_MISSING",
                    "A compiled dialogue graph is required to start a session.",
                    default,
                    default));
            }

            if (CurrentSession != null && CurrentSession.IsRunning)
            {
                Stop(DialogueStopReason.Replaced);
            }

            var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var session = new DialogueSession(graph, ++_generation, linkedCancellation);
            CurrentSession = session;
            var context = new DialogueContext(session, _presentation, Actions, Conditions, GraphResolver, Services);
            using (cancellationToken.Register(() => session.RecordStopReason(DialogueStopReason.ExternalCancellation)))
            {
                try
                {
                    if (session.CancellationToken.IsCancellationRequested)
                    {
                        session.RequestStop(DialogueStopReason.ExternalCancellation);
                        return DialogueResult.Cancelled(session.StopReason);
                    }

                    return await ExecuteSessionAsync(context);
                }
                catch (OperationCanceledException)
                {
                    await Awaitable.MainThreadAsync();
                    if (session.IsRunning)
                    {
                        StopSession(session, session.CancellationToken.IsCancellationRequested
                            ? session.StopReason
                            : DialogueStopReason.Requested);
                    }

                    return DialogueResult.Cancelled(session.StopReason);
                }
                catch (DialogueRuntimeException exception)
                {
                    return Fail(session, exception.Code, exception.Message, exception.GraphId, exception.NodeId);
                }
                catch (Exception exception)
                {
                    return Fail(session, "DIALOGUE_RUNTIME_EXCEPTION", exception.Message,
                        session.CurrentGraph.GraphId, session.CurrentNodeId);
                }
                finally
                {
                    session.Dispose();
                }
            }
        }

        public void Stop(DialogueStopReason reason = DialogueStopReason.Requested)
        {
            if (CurrentSession == null || !CurrentSession.IsRunning)
            {
                return;
            }

            StopSession(CurrentSession, reason);
        }

        private async Awaitable<DialogueResult> ExecuteSessionAsync(DialogueContext context)
        {
            var session = context.Session;
            Transition(session, DialogueExecutionState.EnteringNode);

            while (true)
            {
                context.ThrowIfCancellationRequested();
                if (!IsCurrent(session))
                {
                    return DialogueResult.Cancelled(session.StopReason);
                }

                if (session.NodeExecutionCount >= _options.MaximumNodeExecutions)
                {
                    throw RuntimeError(session, "DIALOGUE_EXECUTION_LIMIT_EXCEEDED",
                        $"The session reached the configured maximum of {_options.MaximumNodeExecutions} node executions.");
                }

                session.NodeExecutionCount++;
                var node = session.CurrentNode;
                if (!NodeExecutors.TryGet(node.NodeTypeId, out var executor))
                {
                    throw RuntimeError(session, "DIALOGUE_NODE_EXECUTOR_MISSING",
                        $"No executor is registered for node type '{node.NodeTypeId}'.");
                }

                var executionResult = await executor.ExecuteAsync(context, node, session.CancellationToken);
                await Awaitable.MainThreadAsync();
                context.ThrowIfCancellationRequested();
                if (!IsCurrent(session))
                {
                    return DialogueResult.Cancelled(session.StopReason);
                }

                Transition(session, DialogueExecutionState.Advancing);
                switch (executionResult.Kind)
                {
                    case DialogueNodeExecutionResult.ResultKind.Advance:
                        if (!session.TryAdvance(executionResult.EdgeIndex, out var edgeError))
                        {
                            throw RuntimeError(session, "DIALOGUE_EDGE_SELECTION_INVALID", edgeError);
                        }

                        Transition(session, DialogueExecutionState.EnteringNode);
                        break;

                    case DialogueNodeExecutionResult.ResultKind.EnterGraph:
                        if (session.NestedGraphDepth >= _options.MaximumNestedGraphDepth)
                        {
                            throw RuntimeError(session, "DIALOGUE_NESTED_GRAPH_DEPTH_EXCEEDED",
                                $"The session exceeded the configured nested graph depth of {_options.MaximumNestedGraphDepth}.");
                        }

                        if (!session.TryPushGraph(executionResult.Graph, out var graphError))
                        {
                            throw RuntimeError(session, "DIALOGUE_NESTED_GRAPH_INVALID", graphError);
                        }

                        Transition(session, DialogueExecutionState.EnteringNode);
                        break;

                    case DialogueNodeExecutionResult.ResultKind.Complete:
                        if (!session.TryCompleteGraph(out var sessionCompleted, out var completionError))
                        {
                            throw RuntimeError(session, "DIALOGUE_NESTED_GRAPH_RETURN_INVALID", completionError);
                        }

                        if (sessionCompleted)
                        {
                            Transition(session, DialogueExecutionState.Completed);
                            _generation++;
                            _presentation.Clear(DialoguePresentationClearReason.Completed);
                            return DialogueResult.Completed();
                        }

                        Transition(session, DialogueExecutionState.EnteringNode);
                        break;

                    default:
                        throw RuntimeError(session, "DIALOGUE_EXECUTION_RESULT_INVALID",
                            $"Node executor returned unsupported result kind '{executionResult.Kind}'.");
                }
            }
        }

        private void StopSession(DialogueSession session, DialogueStopReason reason)
        {
            if (session == null || !session.IsRunning)
            {
                return;
            }

            if (ReferenceEquals(CurrentSession, session))
            {
                _generation++;
            }

            session.RequestStop(reason);
            _presentation.Clear(reason == DialogueStopReason.Replaced
                ? DialoguePresentationClearReason.Replaced
                : DialoguePresentationClearReason.Cancelled);
        }

        private DialogueResult Fail(
            DialogueSession session,
            string code,
            string message,
            GraphId graphId,
            NodeId nodeId)
        {
            if (!ReferenceEquals(CurrentSession, session) || session.State == DialogueExecutionState.Cancelled)
            {
                return DialogueResult.Cancelled(session.StopReason);
            }

            session.MarkFailed();
            _generation++;
            var diagnostic = new DialogueDiagnostic(code, message, graphId, nodeId);
            _presentation.Clear(DialoguePresentationClearReason.Failed);
            return DialogueResult.Failed(diagnostic);
        }

        private bool IsCurrent(DialogueSession session)
        {
            return ReferenceEquals(CurrentSession, session) && session.Generation == _generation;
        }

        private static void Transition(DialogueSession session, DialogueExecutionState state)
        {
            if (!session.TryTransition(state, out var error))
            {
                throw RuntimeError(session, "DIALOGUE_STATE_TRANSITION_INVALID", error);
            }
        }

        private static DialogueRuntimeException RuntimeError(DialogueSession session, string code, string message)
        {
            return new DialogueRuntimeException(code, message, session.CurrentGraph.GraphId, session.CurrentNodeId);
        }
    }
}