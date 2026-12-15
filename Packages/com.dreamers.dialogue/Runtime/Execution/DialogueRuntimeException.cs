using System;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Execution
{
    internal sealed class DialogueRuntimeException : Exception
    {
        public string Code { get; }
        public GraphId GraphId { get; }
        public NodeId NodeId { get; }

        public DialogueRuntimeException(string code, string message, GraphId graphId, NodeId nodeId)
            : base(message)
        {
            Code = code;
            GraphId = graphId;
            NodeId = nodeId;
        }
    }
}