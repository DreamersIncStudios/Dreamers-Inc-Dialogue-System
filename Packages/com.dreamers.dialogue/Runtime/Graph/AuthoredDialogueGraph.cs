using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Dreamers.Dialogue.Graph
{
    public sealed class AuthoredDialogueGraph
    {
        private readonly ReadOnlyCollection<AuthoredNode> _nodes;

        public GraphId GraphId { get; }
        public int SchemaVersion { get; }
        public int ContentVersion { get; }
        public NodeId EntryNodeId { get; }
        public IReadOnlyList<AuthoredNode> Nodes => _nodes;

        public AuthoredDialogueGraph(
            GraphId graphId,
            int schemaVersion,
            int contentVersion,
            NodeId entryNodeId,
            IEnumerable<AuthoredNode> nodes)
        {
            GraphId = graphId;
            SchemaVersion = schemaVersion;
            ContentVersion = contentVersion;
            EntryNodeId = entryNodeId;
            _nodes = Array.AsReadOnly(nodes == null ? new AuthoredNode[0] : nodes.ToArray());
        }
    }

    public sealed class AuthoredNode
    {
        private readonly ReadOnlyCollection<NodeId> _outgoingNodeIds;

        public NodeId NodeId { get; }
        public NodeTypeId NodeTypeId { get; }
        public string ContentJson { get; }
        public IReadOnlyList<NodeId> OutgoingNodeIds => _outgoingNodeIds;

        public AuthoredNode(NodeId nodeId, NodeTypeId nodeTypeId, string contentJson, params NodeId[] outgoingNodeIds)
            : this(nodeId, nodeTypeId, contentJson, (IEnumerable<NodeId>)outgoingNodeIds)
        {
        }

        public AuthoredNode(NodeId nodeId, NodeTypeId nodeTypeId, string contentJson, IEnumerable<NodeId> outgoingNodeIds)
        {
            NodeId = nodeId;
            NodeTypeId = nodeTypeId;
            ContentJson = contentJson;
            _outgoingNodeIds = Array.AsReadOnly(outgoingNodeIds == null ? new NodeId[0] : outgoingNodeIds.ToArray());
        }
    }
}