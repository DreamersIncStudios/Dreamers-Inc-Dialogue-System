using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Compilation
{
    public enum CompilationDiagnosticSeverity
    {
        Info,
        Warning,
        Error
    }

    public static class CompilationDiagnosticCodes
    {
        public const string AdapterMissing = "DIALOGUE_ADAPTER_MISSING";
        public const string GraphInputMissing = "DIALOGUE_GRAPH_INPUT_MISSING";
        public const string GraphIdMissing = "DIALOGUE_GRAPH_ID_MISSING";
        public const string SchemaVersionInvalid = "DIALOGUE_SCHEMA_VERSION_INVALID";
        public const string ContentVersionInvalid = "DIALOGUE_CONTENT_VERSION_INVALID";
        public const string EntryNodeIdMissing = "DIALOGUE_ENTRY_NODE_ID_MISSING";
        public const string EntryNodeNotFound = "DIALOGUE_ENTRY_NODE_NOT_FOUND";
        public const string NodeLimitExceeded = "DIALOGUE_NODE_LIMIT_EXCEEDED";
        public const string ConnectionLimitExceeded = "DIALOGUE_CONNECTION_LIMIT_EXCEEDED";
        public const string NodeMissing = "DIALOGUE_NODE_MISSING";
        public const string NodeIdMissing = "DIALOGUE_NODE_ID_MISSING";
        public const string DuplicateNodeId = "DIALOGUE_DUPLICATE_NODE_ID";
        public const string NodeTypeIdMissing = "DIALOGUE_NODE_TYPE_ID_MISSING";
        public const string EdgeTargetIdMissing = "DIALOGUE_EDGE_TARGET_ID_MISSING";
        public const string EdgeTargetNotFound = "DIALOGUE_EDGE_TARGET_NOT_FOUND";
        public const string NodeUnreachable = "DIALOGUE_NODE_UNREACHABLE";
    }

    public sealed class CompilationDiagnostic
    {
        public CompilationDiagnosticSeverity Severity { get; }
        public string Code { get; }
        public string Message { get; }
        public GraphId GraphId { get; }
        public NodeId NodeId { get; }

        internal CompilationDiagnostic(
            CompilationDiagnosticSeverity severity,
            string code,
            string message,
            GraphId graphId,
            NodeId nodeId)
        {
            Severity = severity;
            Code = code;
            Message = message;
            GraphId = graphId;
            NodeId = nodeId;
        }
    }

    public sealed class GraphCompilationResult
    {
        private readonly ReadOnlyCollection<CompilationDiagnostic> _diagnostics;

        public bool Succeeded => Graph != null;
        public CompiledDialogueGraph Graph { get; }
        public IReadOnlyList<CompilationDiagnostic> Diagnostics => _diagnostics;

        internal GraphCompilationResult(CompiledDialogueGraph graph, IEnumerable<CompilationDiagnostic> diagnostics)
        {
            Graph = graph;
            _diagnostics = Array.AsReadOnly(diagnostics == null
                ? new CompilationDiagnostic[0]
                : new List<CompilationDiagnostic>(diagnostics).ToArray());
        }
    }
}