using System;
using System.Collections.Generic;
using System.Threading;
using Dreamers.Dialogue.Compilation;
using Dreamers.Dialogue.Graph;
using UnityEngine;

namespace Dreamers.Dialogue.Execution
{
    internal static class BuiltInDialogueNodeExecutors
    {
        public static DialogueNodeExecutorRegistry CreateRegistry()
        {
            var registry = new DialogueNodeExecutorRegistry();
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Entry), new EntryExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Line), new LineExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Choice), new ChoiceExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Branch), new BranchExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Action), new ActionExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.Terminal), new TerminalExecutor());
            registry.Register(NodeTypeId.From(DialogueNodeTypeIds.NestedGraph), new NestedGraphExecutor());
            return registry;
        }

        private static void RequireEdges(DialogueContext context, CompiledNode node, int minimum, int maximum)
        {
            if (node.OutgoingNodeIndices.Count < minimum || node.OutgoingNodeIndices.Count > maximum)
            {
                throw Error(context, "DIALOGUE_EDGE_CARDINALITY_INVALID",
                    $"Node type '{node.NodeTypeId}' requires between {minimum} and {maximum} outgoing connections, but has {node.OutgoingNodeIndices.Count}.");
            }
        }

        private static T ParsePayload<T>(DialogueContext context, CompiledNode node) where T : class
        {
            if (string.IsNullOrWhiteSpace(node.ContentJson))
            {
                throw Error(context, "DIALOGUE_PAYLOAD_MISSING", $"Node '{node.NodeId}' has no JSON payload.");
            }

            try
            {
                var payload = JsonUtility.FromJson<T>(node.ContentJson);
                if (payload == null)
                {
                    throw Error(context, "DIALOGUE_PAYLOAD_INVALID", $"Node '{node.NodeId}' has a null or invalid payload.");
                }

                return payload;
            }
            catch (DialogueRuntimeException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw Error(context, "DIALOGUE_PAYLOAD_INVALID", $"Node '{node.NodeId}' payload could not be parsed: {exception.Message}");
            }
        }

        private static DialogueNodeExecutionResult AdvanceOrComplete(CompiledNode node)
        {
            return node.OutgoingNodeIndices.Count == 0
                ? DialogueNodeExecutionResult.Complete()
                : DialogueNodeExecutionResult.Advance(0);
        }

        private static Awaitable<T> FromResult<T>(T result)
        {
            var completionSource = new AwaitableCompletionSource<T>();
            completionSource.SetResult(result);
            return completionSource.Awaitable;
        }

        private static void Transition(DialogueContext context, DialogueExecutionState state)
        {
            if (!context.TryTransition(state, out var error))
            {
                throw Error(context, "DIALOGUE_STATE_TRANSITION_INVALID", error);
            }
        }

        private static DialogueRuntimeException Error(DialogueContext context, string code, string message)
        {
            return new DialogueRuntimeException(code, message, context.Session.CurrentGraph.GraphId, context.Session.CurrentNodeId);
        }

        [Serializable]
        private sealed class LinePayload
        {
            public string speakerId;
            public string text;
            public string portraitReference;
            public string voiceReference;
        }

        [Serializable]
        private sealed class ChoicePayload
        {
            public ChoicePayloadItem[] choices;
        }

        [Serializable]
        private sealed class ChoicePayloadItem
        {
            public string id;
            public string text;
        }

        [Serializable]
        private sealed class ActionPayload
        {
            public string actionId;
            public string payloadJson;
        }

        [Serializable]
        private sealed class BranchPayload
        {
            public string conditionId;
            public string payloadJson;
        }

        [Serializable]
        private sealed class NestedGraphPayload
        {
            public string graphId;
        }

        private sealed class EntryExecutor : IDialogueNodeExecutor
        {
            public Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RequireEdges(context, node, 1, 1);
                if (!string.IsNullOrWhiteSpace(node.ContentJson) && node.ContentJson.Trim() != "{}")
                {
                    throw Error(context, "DIALOGUE_PAYLOAD_UNEXPECTED", "Entry nodes must not contain a payload; use an empty payload or {}.");
                }

                return FromResult(DialogueNodeExecutionResult.Advance(0));
            }
        }

        private sealed class LineExecutor : IDialogueNodeExecutor
        {
            public async Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                RequireEdges(context, node, 0, 1);
                var payload = ParsePayload<LinePayload>(context, node);
                if (string.IsNullOrWhiteSpace(payload.text))
                {
                    throw Error(context, "DIALOGUE_LINE_TEXT_MISSING", "Line node payload must include non-whitespace text.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                Transition(context, DialogueExecutionState.PresentingLine);
                var presentation = context.Presentation.PresentLineAsync(new DialogueLinePresentation(
                    payload.speakerId,
                    payload.text,
                    payload.portraitReference,
                    payload.voiceReference,
                    context.Session.Generation), cancellationToken);
                Transition(context, DialogueExecutionState.WaitingForPlayer);
                await presentation;
                cancellationToken.ThrowIfCancellationRequested();
                return AdvanceOrComplete(node);
            }
        }

        private sealed class ChoiceExecutor : IDialogueNodeExecutor
        {
            public async Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                RequireEdges(context, node, 1, int.MaxValue);
                var payload = ParsePayload<ChoicePayload>(context, node);
                if (payload.choices == null || payload.choices.Length != node.OutgoingNodeIndices.Count)
                {
                    throw Error(context, "DIALOGUE_CHOICE_EDGE_COUNT_MISMATCH",
                        "Choice payload count must match the node's ordered outgoing connections.");
                }

                var choiceIds = new HashSet<string>(StringComparer.Ordinal);
                var choices = new List<DialogueChoice>(payload.choices.Length);
                foreach (var choice in payload.choices)
                {
                    if (choice == null || string.IsNullOrWhiteSpace(choice.id) || string.IsNullOrWhiteSpace(choice.text))
                    {
                        throw Error(context, "DIALOGUE_CHOICE_INVALID", "Each choice must include a stable ID and non-whitespace text.");
                    }

                    if (!choiceIds.Add(choice.id))
                    {
                        throw Error(context, "DIALOGUE_CHOICE_ID_DUPLICATE", $"Choice ID '{choice.id}' is duplicated.");
                    }

                    choices.Add(new DialogueChoice(choice.id, choice.text));
                }

                cancellationToken.ThrowIfCancellationRequested();
                Transition(context, DialogueExecutionState.PresentingChoices);
                var selectedChoice = context.Presentation.PresentChoicesAsync(
                    new DialogueChoiceSet(choices, context.Session.Generation), cancellationToken);
                Transition(context, DialogueExecutionState.WaitingForPlayer);
                var selectedIndex = await selectedChoice;
                cancellationToken.ThrowIfCancellationRequested();
                if (selectedIndex < 0 || selectedIndex >= choices.Count)
                {
                    throw Error(context, "DIALOGUE_CHOICE_SELECTION_INVALID",
                        $"Presenter returned choice index {selectedIndex}, but there are {choices.Count} choices.");
                }

                return DialogueNodeExecutionResult.Advance(selectedIndex);
            }
        }

        private sealed class BranchExecutor : IDialogueNodeExecutor
        {
            public Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                RequireEdges(context, node, 2, 2);
                var payload = ParsePayload<BranchPayload>(context, node);
                if (string.IsNullOrWhiteSpace(payload.conditionId))
                {
                    throw Error(context, "DIALOGUE_CONDITION_ID_MISSING", "Branch payload must include a registered conditionId.");
                }

                if (!context.Conditions.TryCreate(payload.conditionId, out var condition))
                {
                    throw Error(context, "DIALOGUE_CONDITION_UNKNOWN", $"No condition is registered with ID '{payload.conditionId}'.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                Transition(context, DialogueExecutionState.EvaluatingConditions);
                return FromResult(DialogueNodeExecutionResult.Advance(condition.Evaluate(context, payload.payloadJson) ? 0 : 1));
            }
        }

        private sealed class ActionExecutor : IDialogueNodeExecutor
        {
            public async Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                RequireEdges(context, node, 0, 1);
                var payload = ParsePayload<ActionPayload>(context, node);
                if (string.IsNullOrWhiteSpace(payload.actionId))
                {
                    throw Error(context, "DIALOGUE_ACTION_ID_MISSING", "Action payload must include a registered actionId.");
                }

                if (!context.Actions.TryCreate(payload.actionId, out var action))
                {
                    throw Error(context, "DIALOGUE_ACTION_UNKNOWN", $"No action is registered with ID '{payload.actionId}'.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                Transition(context, DialogueExecutionState.ExecutingActions);
                await action.ExecuteAsync(context, payload.payloadJson, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                return AdvanceOrComplete(node);
            }
        }

        private sealed class TerminalExecutor : IDialogueNodeExecutor
        {
            public Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RequireEdges(context, node, 0, 0);
                if (!string.IsNullOrWhiteSpace(node.ContentJson) && node.ContentJson.Trim() != "{}")
                {
                    throw Error(context, "DIALOGUE_PAYLOAD_UNEXPECTED", "Terminal nodes must not contain a payload; use an empty payload or {}.");
                }

                return FromResult(DialogueNodeExecutionResult.Complete());
            }
        }

        private sealed class NestedGraphExecutor : IDialogueNodeExecutor
        {
            public Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
                DialogueContext context,
                CompiledNode node,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RequireEdges(context, node, 0, 1);
                var payload = ParsePayload<NestedGraphPayload>(context, node);
                var graphId = GraphId.From(payload.graphId);
                if (!graphId.IsValid)
                {
                    throw Error(context, "DIALOGUE_NESTED_GRAPH_ID_INVALID", "Nested graph payload must include a valid graphId.");
                }

                if (context.GraphResolver == null || !context.GraphResolver.TryResolve(graphId, out var graph))
                {
                    throw Error(context, "DIALOGUE_NESTED_GRAPH_NOT_FOUND", $"Nested graph '{graphId}' could not be resolved.");
                }

                if (graph == null || graph.GraphId != graphId)
                {
                    throw Error(context, "DIALOGUE_NESTED_GRAPH_MISMATCH",
                        $"The resolver returned a graph that does not match requested ID '{graphId}'.");
                }

                return FromResult(DialogueNodeExecutionResult.EnterGraph(graph));
            }
        }
    }
}