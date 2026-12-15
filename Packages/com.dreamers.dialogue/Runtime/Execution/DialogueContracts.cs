using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using UnityEngine;

namespace Dreamers.Dialogue.Execution
{
    public static class DialogueNodeTypeIds
    {
        public const string Entry = "entry";
        public const string Line = "line";
        public const string Choice = "choice";
        public const string Branch = "branch";
        public const string Action = "action";
        public const string Terminal = "terminal";
        public const string NestedGraph = "nested-graph";
    }

    public sealed class DialogueLinePresentation
    {
        public string SpeakerId { get; }
        public string Text { get; }
        public string PortraitReference { get; }
        public string VoiceReference { get; }
        public long SessionGeneration { get; }

        internal DialogueLinePresentation(
            string speakerId,
            string text,
            string portraitReference,
            string voiceReference,
            long sessionGeneration)
        {
            SpeakerId = speakerId;
            Text = text;
            PortraitReference = portraitReference;
            VoiceReference = voiceReference;
            SessionGeneration = sessionGeneration;
        }
    }

    public sealed class DialogueChoice
    {
        public string Id { get; }
        public string Text { get; }

        internal DialogueChoice(string id, string text)
        {
            Id = id;
            Text = text;
        }
    }

    public sealed class DialogueChoiceSet
    {
        private readonly ReadOnlyCollection<DialogueChoice> _choices;

        public IReadOnlyList<DialogueChoice> Choices => _choices;
        public long SessionGeneration { get; }

        internal DialogueChoiceSet(IEnumerable<DialogueChoice> choices, long sessionGeneration)
        {
            _choices = Array.AsReadOnly(new List<DialogueChoice>(choices).ToArray());
            SessionGeneration = sessionGeneration;
        }
    }

    public enum DialoguePresentationClearReason
    {
        Completed,
        Cancelled,
        Failed,
        Replaced
    }

    public interface IDialoguePresentation
    {
        Awaitable PresentLineAsync(DialogueLinePresentation line, CancellationToken cancellationToken);

        Awaitable<int> PresentChoicesAsync(DialogueChoiceSet choices, CancellationToken cancellationToken);

        void Clear(DialoguePresentationClearReason reason);
    }

    public interface IDialogueAction
    {
        Awaitable ExecuteAsync(DialogueContext context, string payloadJson, CancellationToken cancellationToken);
    }

    public interface IDialogueCondition
    {
        bool Evaluate(DialogueContext context, string payloadJson);
    }

    public interface IDialogueGraphResolver
    {
        bool TryResolve(Graph.GraphId graphId, out Compilation.CompiledDialogueGraph graph);
    }

    public interface IDialogueNodeExecutor
    {
        Awaitable<DialogueNodeExecutionResult> ExecuteAsync(
            DialogueContext context,
            Compilation.CompiledNode node,
            CancellationToken cancellationToken);
    }

    public enum DialogueExecutionState : byte
    {
        Idle,
        EnteringNode,
        ExecutingActions,
        PresentingLine,
        PresentingChoices,
        WaitingForPlayer,
        EvaluatingConditions,
        Advancing,
        Completed,
        Cancelled,
        Failed
    }

    public enum DialogueResultStatus
    {
        Completed,
        Cancelled,
        Failed
    }

    public enum DialogueStopReason
    {
        Requested,
        Replaced,
        ExternalCancellation
    }

    public sealed class DialogueDiagnostic
    {
        public string Code { get; }
        public string Message { get; }
        public Graph.GraphId GraphId { get; }
        public Graph.NodeId NodeId { get; }

        public DialogueDiagnostic(string code, string message, Graph.GraphId graphId, Graph.NodeId nodeId)
        {
            Code = code;
            Message = message;
            GraphId = graphId;
            NodeId = nodeId;
        }
    }

    public sealed class DialogueResult
    {
        private readonly ReadOnlyCollection<DialogueDiagnostic> _diagnostics;

        public DialogueResultStatus Status { get; }
        public DialogueStopReason? StopReason { get; }
        public IReadOnlyList<DialogueDiagnostic> Diagnostics => _diagnostics;

        private DialogueResult(
            DialogueResultStatus status,
            DialogueStopReason? stopReason,
            IEnumerable<DialogueDiagnostic> diagnostics)
        {
            Status = status;
            StopReason = stopReason;
            _diagnostics = Array.AsReadOnly(diagnostics == null
                ? new DialogueDiagnostic[0]
                : new List<DialogueDiagnostic>(diagnostics).ToArray());
        }

        internal static DialogueResult Completed()
        {
            return new DialogueResult(DialogueResultStatus.Completed, null, null);
        }

        internal static DialogueResult Cancelled(DialogueStopReason reason)
        {
            return new DialogueResult(DialogueResultStatus.Cancelled, reason, null);
        }

        internal static DialogueResult Failed(DialogueDiagnostic diagnostic)
        {
            return new DialogueResult(DialogueResultStatus.Failed, null, new[] { diagnostic });
        }
    }

    public sealed class DialogueNodeExecutionResult
    {
        public enum ResultKind
        {
            Advance,
            EnterGraph,
            Complete
        }

        public ResultKind Kind { get; }
        public int EdgeIndex { get; }
        public Compilation.CompiledDialogueGraph Graph { get; }

        private DialogueNodeExecutionResult(
            ResultKind kind,
            int edgeIndex,
            Compilation.CompiledDialogueGraph graph)
        {
            Kind = kind;
            EdgeIndex = edgeIndex;
            Graph = graph;
        }

        public static DialogueNodeExecutionResult Advance(int edgeIndex)
        {
            return new DialogueNodeExecutionResult(ResultKind.Advance, edgeIndex, null);
        }

        public static DialogueNodeExecutionResult EnterGraph(Compilation.CompiledDialogueGraph graph)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            return new DialogueNodeExecutionResult(ResultKind.EnterGraph, -1, graph);
        }

        public static DialogueNodeExecutionResult Complete()
        {
            return new DialogueNodeExecutionResult(ResultKind.Complete, -1, null);
        }
    }
}