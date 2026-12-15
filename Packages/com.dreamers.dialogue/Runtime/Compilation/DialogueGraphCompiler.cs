using System;
using System.Collections.Generic;
using System.Linq;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Compilation
{
    public sealed class DialogueGraphCompiler
    {
        private readonly DialogueGraphCompilerOptions _options;

        public DialogueGraphCompiler()
            : this(new DialogueGraphCompilerOptions(
                DialogueGraphCompilerOptions.DefaultMaximumNodeCount,
                DialogueGraphCompilerOptions.DefaultMaximumConnectionCount))
        {
        }

        public DialogueGraphCompiler(DialogueGraphCompilerOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public GraphCompilationResult Compile(AuthoredDialogueGraph graph)
        {
            if (graph == null)
            {
                return Failure(
                    CompilationDiagnosticCodes.GraphInputMissing,
                    "The authored graph input is null.",
                    default,
                    default);
            }

            var diagnostics = new List<CompilationDiagnostic>();
            if (!graph.GraphId.IsValid)
            {
                AddError(diagnostics, CompilationDiagnosticCodes.GraphIdMissing, "The graph ID is missing or whitespace.", graph.GraphId, default);
            }

            if (graph.SchemaVersion < 1)
            {
                AddError(diagnostics, CompilationDiagnosticCodes.SchemaVersionInvalid, "The schema version must be greater than zero.", graph.GraphId, default);
            }

            if (graph.ContentVersion < 1)
            {
                AddError(diagnostics, CompilationDiagnosticCodes.ContentVersionInvalid, "The content version must be greater than zero.", graph.GraphId, default);
            }

            if (!graph.EntryNodeId.IsValid)
            {
                AddError(diagnostics, CompilationDiagnosticCodes.EntryNodeIdMissing, "The entry node ID is missing or whitespace.", graph.GraphId, default);
            }

            if (graph.Nodes.Count > _options.MaximumNodeCount)
            {
                AddError(diagnostics, CompilationDiagnosticCodes.NodeLimitExceeded,
                    $"The graph contains {graph.Nodes.Count} nodes; the configured maximum is {_options.MaximumNodeCount}.", graph.GraphId, default);
            }

            var uniqueNodesById = new Dictionary<NodeId, AuthoredNode>();
            var nonNullNodes = new List<AuthoredNode>(graph.Nodes.Count);
            long connectionCount = 0;
            var connectionLimitReported = false;

            foreach (var node in graph.Nodes)
            {
                if (node == null)
                {
                    AddError(diagnostics, CompilationDiagnosticCodes.NodeMissing, "The graph contains a null node.", graph.GraphId, default);
                    continue;
                }

                nonNullNodes.Add(node);
                if (!node.NodeId.IsValid)
                {
                    AddError(diagnostics, CompilationDiagnosticCodes.NodeIdMissing, "The node ID is missing or whitespace.", graph.GraphId, node.NodeId);
                }
                else if (uniqueNodesById.ContainsKey(node.NodeId))
                {
                    AddError(diagnostics, CompilationDiagnosticCodes.DuplicateNodeId,
                        $"Node ID '{node.NodeId}' is used more than once.", graph.GraphId, node.NodeId);
                }
                else
                {
                    uniqueNodesById.Add(node.NodeId, node);
                }

                if (!node.NodeTypeId.IsValid)
                {
                    AddError(diagnostics, CompilationDiagnosticCodes.NodeTypeIdMissing,
                        "The node type ID is missing or whitespace.", graph.GraphId, node.NodeId);
                }

                connectionCount += node.OutgoingNodeIds.Count;
                if (!connectionLimitReported && connectionCount > _options.MaximumConnectionCount)
                {
                    AddError(diagnostics, CompilationDiagnosticCodes.ConnectionLimitExceeded,
                        $"The graph contains more than {_options.MaximumConnectionCount} connections.", graph.GraphId, node.NodeId);
                    connectionLimitReported = true;
                }
            }

            if (graph.EntryNodeId.IsValid && !uniqueNodesById.ContainsKey(graph.EntryNodeId))
            {
                AddError(diagnostics, CompilationDiagnosticCodes.EntryNodeNotFound,
                    $"Entry node '{graph.EntryNodeId}' does not exist.", graph.GraphId, graph.EntryNodeId);
            }

            foreach (var node in nonNullNodes)
            {
                foreach (var targetNodeId in node.OutgoingNodeIds)
                {
                    if (!targetNodeId.IsValid)
                    {
                        AddError(diagnostics, CompilationDiagnosticCodes.EdgeTargetIdMissing,
                            "An outgoing connection has a missing or whitespace target ID.", graph.GraphId, node.NodeId);
                    }
                    else if (!uniqueNodesById.ContainsKey(targetNodeId))
                    {
                        AddError(diagnostics, CompilationDiagnosticCodes.EdgeTargetNotFound,
                            $"Connection target '{targetNodeId}' does not exist.", graph.GraphId, node.NodeId);
                    }
                }
            }

            if (diagnostics.Any(diagnostic => diagnostic.Severity == CompilationDiagnosticSeverity.Error))
            {
                return new GraphCompilationResult(null, diagnostics);
            }

            var orderedNodes = uniqueNodesById.Values
                .OrderBy(node => node.NodeId.Value, StringComparer.Ordinal)
                .ToArray();
            var nodeIndicesById = new Dictionary<NodeId, int>(orderedNodes.Length);
            for (var index = 0; index < orderedNodes.Length; index++)
            {
                nodeIndicesById.Add(orderedNodes[index].NodeId, index);
            }

            var compiledNodes = new CompiledNode[orderedNodes.Length];
            for (var index = 0; index < orderedNodes.Length; index++)
            {
                var authoredNode = orderedNodes[index];
                var outgoingIndices = new int[authoredNode.OutgoingNodeIds.Count];
                for (var edgeIndex = 0; edgeIndex < authoredNode.OutgoingNodeIds.Count; edgeIndex++)
                {
                    outgoingIndices[edgeIndex] = nodeIndicesById[authoredNode.OutgoingNodeIds[edgeIndex]];
                }

                compiledNodes[index] = new CompiledNode(
                    authoredNode.NodeId,
                    authoredNode.NodeTypeId,
                    authoredNode.ContentJson,
                    outgoingIndices);
            }

            var entryNodeIndex = nodeIndicesById[graph.EntryNodeId];
            AddUnreachableNodeWarnings(graph.GraphId, entryNodeIndex, compiledNodes, diagnostics);

            var compiledGraph = new CompiledDialogueGraph(
                graph.GraphId,
                graph.SchemaVersion,
                graph.ContentVersion,
                entryNodeIndex,
                compiledNodes,
                nodeIndicesById);
            return new GraphCompilationResult(compiledGraph, diagnostics);
        }

        public GraphCompilationResult Compile<TGraph>(TGraph source, IAuthoredGraphAdapter<TGraph> adapter)
            where TGraph : class
        {
            if (adapter == null)
            {
                return Failure(
                    CompilationDiagnosticCodes.AdapterMissing,
                    "An authored graph adapter is required.",
                    default,
                    default);
            }

            return Compile(adapter.Adapt(source));
        }

        private static void AddUnreachableNodeWarnings(
            GraphId graphId,
            int entryNodeIndex,
            IReadOnlyList<CompiledNode> nodes,
            ICollection<CompilationDiagnostic> diagnostics)
        {
            var reachable = new bool[nodes.Count];
            var pending = new Queue<int>();
            reachable[entryNodeIndex] = true;
            pending.Enqueue(entryNodeIndex);

            while (pending.Count > 0)
            {
                var nodeIndex = pending.Dequeue();
                foreach (var targetIndex in nodes[nodeIndex].OutgoingNodeIndices)
                {
                    if (reachable[targetIndex])
                    {
                        continue;
                    }

                    reachable[targetIndex] = true;
                    pending.Enqueue(targetIndex);
                }
            }

            for (var index = 0; index < nodes.Count; index++)
            {
                if (!reachable[index])
                {
                    diagnostics.Add(new CompilationDiagnostic(
                        CompilationDiagnosticSeverity.Warning,
                        CompilationDiagnosticCodes.NodeUnreachable,
                        $"Node '{nodes[index].NodeId}' cannot be reached from the entry node.",
                        graphId,
                        nodes[index].NodeId));
                }
            }
        }

        private static GraphCompilationResult Failure(string code, string message, GraphId graphId, NodeId nodeId)
        {
            var diagnostic = new CompilationDiagnostic(CompilationDiagnosticSeverity.Error, code, message, graphId, nodeId);
            return new GraphCompilationResult(null, new[] { diagnostic });
        }

        private static void AddError(
            ICollection<CompilationDiagnostic> diagnostics,
            string code,
            string message,
            GraphId graphId,
            NodeId nodeId)
        {
            diagnostics.Add(new CompilationDiagnostic(CompilationDiagnosticSeverity.Error, code, message, graphId, nodeId));
        }
    }
}