using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Compilation
{
    public sealed class CompiledDialogueGraph
    {
        private readonly ReadOnlyCollection<CompiledNode> _nodes;
        private readonly Dictionary<NodeId, int> _nodeIndicesById;

        public GraphId GraphId { get; }
        public int SchemaVersion { get; }
        public int ContentVersion { get; }
        public int EntryNodeIndex { get; }
        public IReadOnlyList<CompiledNode> Nodes => _nodes;

        internal CompiledDialogueGraph(
            GraphId graphId,
            int schemaVersion,
            int contentVersion,
            int entryNodeIndex,
            CompiledNode[] nodes,
            Dictionary<NodeId, int> nodeIndicesById)
        {
            GraphId = graphId;
            SchemaVersion = schemaVersion;
            ContentVersion = contentVersion;
            EntryNodeIndex = entryNodeIndex;
            _nodes = Array.AsReadOnly((CompiledNode[])nodes.Clone());
            _nodeIndicesById = nodeIndicesById;
        }

        public bool TryGetNodeIndex(NodeId nodeId, out int index)
        {
            return _nodeIndicesById.TryGetValue(nodeId, out index);
        }
    }

    public sealed class CompiledNode
    {
        private readonly ReadOnlyCollection<int> _outgoingNodeIndices;

        public NodeId NodeId { get; }
        public NodeTypeId NodeTypeId { get; }
        public string ContentJson { get; }
        public IReadOnlyList<int> OutgoingNodeIndices => _outgoingNodeIndices;

        internal CompiledNode(NodeId nodeId, NodeTypeId nodeTypeId, string contentJson, int[] outgoingNodeIndices)
        {
            NodeId = nodeId;
            NodeTypeId = nodeTypeId;
            ContentJson = contentJson;
            _outgoingNodeIndices = Array.AsReadOnly((int[])outgoingNodeIndices.Clone());
        }
    }
}