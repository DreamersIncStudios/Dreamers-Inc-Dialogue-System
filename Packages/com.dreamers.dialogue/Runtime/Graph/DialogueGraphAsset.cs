using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dreamers.Dialogue.Graph
{
    [CreateAssetMenu(menuName = "Dreamers/Dialogue/Dialogue Graph", fileName = "DialogueGraph")]
    public sealed class DialogueGraphAsset : ScriptableObject
    {
        [SerializeField] private string _graphId;
        [SerializeField] private int _schemaVersion = 1;
        [SerializeField] private int _contentVersion = 1;
        [SerializeField] private string _entryNodeId;
        [SerializeField] private List<DialogueNodeAsset> _nodes = new List<DialogueNodeAsset>();

        public string GraphId
        {
            get => _graphId;
            set => _graphId = value;
        }

        public int SchemaVersion
        {
            get => _schemaVersion;
            set => _schemaVersion = value;
        }

        public int ContentVersion
        {
            get => _contentVersion;
            set => _contentVersion = value;
        }

        public string EntryNodeId
        {
            get => _entryNodeId;
            set => _entryNodeId = value;
        }

        public List<DialogueNodeAsset> Nodes
        {
            get => _nodes;
            set => _nodes = value;
        }
    }

    [Serializable]
    public sealed class DialogueNodeAsset
    {
        [SerializeField] private string _id;
        [SerializeField] private string _typeId;
        [SerializeField, TextArea] private string _contentJson;
        [SerializeField] private List<string> _outgoingNodeIds = new List<string>();

        public string Id
        {
            get => _id;
            set => _id = value;
        }

        public string TypeId
        {
            get => _typeId;
            set => _typeId = value;
        }

        public string ContentJson
        {
            get => _contentJson;
            set => _contentJson = value;
        }

        public List<string> OutgoingNodeIds
        {
            get => _outgoingNodeIds;
            set => _outgoingNodeIds = value;
        }
    }

    public interface IAuthoredGraphAdapter<in TGraph>
    {
        AuthoredDialogueGraph Adapt(TGraph source);
    }

    public sealed class DialogueGraphAssetAdapter : IAuthoredGraphAdapter<DialogueGraphAsset>
    {
        public AuthoredDialogueGraph Adapt(DialogueGraphAsset source)
        {
            if (source == null)
            {
                return null;
            }

            var nodes = source.Nodes == null
                ? null
                : source.Nodes.Select(node => node == null
                    ? null
                    : new AuthoredNode(
                        NodeId.From(node.Id),
                        NodeTypeId.From(node.TypeId),
                        node.ContentJson,
                        node.OutgoingNodeIds == null
                            ? null
                            : node.OutgoingNodeIds.Select(NodeId.From)));

            return new AuthoredDialogueGraph(
                GraphId.From(source.GraphId),
                source.SchemaVersion,
                source.ContentVersion,
                NodeId.From(source.EntryNodeId),
                nodes);
        }
    }
}