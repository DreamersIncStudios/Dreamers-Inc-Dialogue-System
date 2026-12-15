using System;
using System.Collections.Generic;
using System.Threading;
using Dreamers.Dialogue.Compilation;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueSession : IDisposable
    {
        private readonly List<DialogueExecutionFrame> _frames = new List<DialogueExecutionFrame>();
        private readonly CancellationToken _cancellationToken;
        private int _stopReason = (int)DialogueStopReason.Requested;

        internal CancellationTokenSource CancellationSource { get; }
        internal DialogueStopReason StopReason => (DialogueStopReason)Volatile.Read(ref _stopReason);
        internal int NodeExecutionCount { get; set; }

        public long Generation { get; }
        public DialogueStateMachine StateMachine { get; } = new DialogueStateMachine();
        public DialogueExecutionState State => StateMachine.State;
        public CompiledDialogueGraph CurrentGraph => _frames[_frames.Count - 1].Graph;
        public int CurrentNodeIndex => _frames[_frames.Count - 1].NodeIndex;
        public CompiledNode CurrentNode => CurrentGraph.Nodes[CurrentNodeIndex];
        public NodeId CurrentNodeId => CurrentNode.NodeId;
        public int NestedGraphDepth => _frames.Count - 1;
        public CancellationToken CancellationToken => _cancellationToken;
        public bool IsRunning => State != DialogueExecutionState.Idle
            && State != DialogueExecutionState.Completed
            && State != DialogueExecutionState.Cancelled
            && State != DialogueExecutionState.Failed;

        internal DialogueSession(CompiledDialogueGraph graph, long generation, CancellationTokenSource cancellationSource)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            Generation = generation;
            CancellationSource = cancellationSource ?? throw new ArgumentNullException(nameof(cancellationSource));
            _cancellationToken = CancellationSource.Token;
            _frames.Add(new DialogueExecutionFrame(graph, graph.EntryNodeIndex));
        }

        internal bool TryTransition(DialogueExecutionState nextState, out string error)
        {
            return StateMachine.TryTransition(nextState, out error);
        }

        internal bool TryAdvance(int edgeIndex, out string error)
        {
            var edges = CurrentNode.OutgoingNodeIndices;
            if (edgeIndex < 0 || edgeIndex >= edges.Count)
            {
                error = $"Edge index {edgeIndex} is outside the current node's {edges.Count} outgoing connections.";
                return false;
            }

            _frames[_frames.Count - 1].NodeIndex = edges[edgeIndex];
            error = null;
            return true;
        }

        internal bool TryPushGraph(CompiledDialogueGraph graph, out string error)
        {
            if (graph == null || graph.Nodes.Count == 0 || graph.EntryNodeIndex < 0 || graph.EntryNodeIndex >= graph.Nodes.Count)
            {
                error = "The nested graph is null or has an invalid entry point.";
                return false;
            }

            _frames.Add(new DialogueExecutionFrame(graph, graph.EntryNodeIndex));
            error = null;
            return true;
        }

        internal bool TryCompleteGraph(out bool sessionCompleted, out string error)
        {
            while (_frames.Count > 1)
            {
                _frames.RemoveAt(_frames.Count - 1);
                var parentFrame = _frames[_frames.Count - 1];
                var returnEdges = parentFrame.Graph.Nodes[parentFrame.NodeIndex].OutgoingNodeIndices;
                if (returnEdges.Count > 1)
                {
                    error = "A nested graph call must have zero or one continuation connection.";
                    sessionCompleted = false;
                    return false;
                }

                if (returnEdges.Count == 1)
                {
                    parentFrame.NodeIndex = returnEdges[0];
                    sessionCompleted = false;
                    error = null;
                    return true;
                }
            }

            sessionCompleted = true;
            error = null;
            return true;
        }

        internal void RequestStop(DialogueStopReason reason)
        {
            RecordStopReason(reason);
            if (IsRunning || State == DialogueExecutionState.Idle)
            {
                TryTransition(DialogueExecutionState.Cancelled, out _);
            }

            if (!CancellationSource.IsCancellationRequested)
            {
                CancellationSource.Cancel();
            }
        }

        internal void RecordStopReason(DialogueStopReason reason)
        {
            Interlocked.Exchange(ref _stopReason, (int)reason);
        }

        internal void MarkFailed()
        {
            TryTransition(DialogueExecutionState.Failed, out _);
        }

        public void Dispose()
        {
            CancellationSource.Dispose();
        }

        private sealed class DialogueExecutionFrame
        {
            public CompiledDialogueGraph Graph { get; }
            public int NodeIndex { get; set; }

            public DialogueExecutionFrame(CompiledDialogueGraph graph, int nodeIndex)
            {
                Graph = graph;
                NodeIndex = nodeIndex;
            }
        }
    }
}