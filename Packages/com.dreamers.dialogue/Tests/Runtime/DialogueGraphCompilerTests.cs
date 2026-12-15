using System.Linq;
using Dreamers.Dialogue.Compilation;
using Dreamers.Dialogue.Graph;
using NUnit.Framework;
using UnityEngine;

namespace Dreamers.Dialogue.Tests
{
    public sealed class DialogueGraphCompilerTests
    {
        [Test]
        public void Compile_SortsNodesAndPreservesOrderedConnectionsAndContent()
        {
            var authoredGraph = CreateGraph(
                "graph-main",
                "node-c",
                new AuthoredNode(NodeId.From("node-c"), NodeTypeId.From("dialogue"), "{\"line\":\"hello\"}", NodeId.From("node-b"), NodeId.From("node-a")),
                new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "opaque-a", NodeId.From("node-c")),
                new AuthoredNode(NodeId.From("node-b"), NodeTypeId.From("choice"), "opaque-b"));

            var result = new DialogueGraphCompiler().Compile(authoredGraph);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Graph.GraphId, Is.EqualTo(GraphId.From("graph-main")));
            Assert.That(result.Graph.SchemaVersion, Is.EqualTo(3));
            Assert.That(result.Graph.ContentVersion, Is.EqualTo(7));
            Assert.That(result.Graph.EntryNodeIndex, Is.EqualTo(2));
            Assert.That(result.Graph.Nodes.Select(node => node.NodeId.Value), Is.EqualTo(new[] { "node-a", "node-b", "node-c" }));
            Assert.That(result.Graph.Nodes[2].ContentJson, Is.EqualTo("{\"line\":\"hello\"}"));
            Assert.That(result.Graph.Nodes[2].OutgoingNodeIndices, Is.EqualTo(new[] { 1, 0 }));
            Assert.That(result.Graph.TryGetNodeIndex(NodeId.From("node-b"), out var nodeIndex), Is.True);
            Assert.That(nodeIndex, Is.EqualTo(1));
        }

        [Test]
        public void Compile_IsDeterministicWhenAuthoredNodesAreReordered()
        {
            var first = CreateGraph(
                "graph-main",
                "node-a",
                new AuthoredNode(NodeId.From("node-c"), NodeTypeId.From("line"), "payload-c", NodeId.From("node-a")),
                new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "payload-a", NodeId.From("node-b")),
                new AuthoredNode(NodeId.From("node-b"), NodeTypeId.From("line"), "payload-b"));
            var reordered = CreateGraph(
                "graph-main",
                "node-a",
                new AuthoredNode(NodeId.From("node-b"), NodeTypeId.From("line"), "payload-b"),
                new AuthoredNode(NodeId.From("node-c"), NodeTypeId.From("line"), "payload-c", NodeId.From("node-a")),
                new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "payload-a", NodeId.From("node-b")));
            var compiler = new DialogueGraphCompiler();

            var firstResult = compiler.Compile(first);
            var reorderedResult = compiler.Compile(reordered);

            Assert.That(firstResult.Succeeded, Is.True);
            Assert.That(reorderedResult.Succeeded, Is.True);
            Assert.That(reorderedResult.Graph.Nodes.Select(node => node.NodeId), Is.EqualTo(firstResult.Graph.Nodes.Select(node => node.NodeId)));
            Assert.That(reorderedResult.Graph.Nodes.Select(node => node.ContentJson), Is.EqualTo(firstResult.Graph.Nodes.Select(node => node.ContentJson)));
            Assert.That(reorderedResult.Graph.Nodes.Select(node => node.OutgoingNodeIndices.ToArray()), Is.EqualTo(firstResult.Graph.Nodes.Select(node => node.OutgoingNodeIndices.ToArray())));
            Assert.That(reorderedResult.Graph.EntryNodeIndex, Is.EqualTo(firstResult.Graph.EntryNodeIndex));
        }

        [Test]
        public void Compile_DoesNotMutateAuthoredGraph()
        {
            var authoredGraph = CreateGraph(
                "graph-main",
                "node-b",
                new AuthoredNode(NodeId.From("node-b"), NodeTypeId.From("line"), "original", NodeId.From("node-a")),
                new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "entry"));
            var originalIds = authoredGraph.Nodes.Select(node => node.NodeId).ToArray();
            var originalEdges = authoredGraph.Nodes[0].OutgoingNodeIds.ToArray();

            new DialogueGraphCompiler().Compile(authoredGraph);

            Assert.That(authoredGraph.Nodes.Select(node => node.NodeId), Is.EqualTo(originalIds));
            Assert.That(authoredGraph.Nodes[0].OutgoingNodeIds, Is.EqualTo(originalEdges));
            Assert.That(authoredGraph.Nodes[0].ContentJson, Is.EqualTo("original"));
        }

        [Test]
        public void Compile_ReportsMissingDuplicateAndDanglingIdentities()
        {
            var authoredGraph = CreateGraph(
                " ",
                "missing-entry",
                new AuthoredNode(NodeId.From("duplicate"), NodeTypeId.From("entry"), "", NodeId.From("not-found")),
                new AuthoredNode(NodeId.From("duplicate"), NodeTypeId.From("line"), "", NodeId.From(" ")),
                new AuthoredNode(NodeId.From(" "), NodeTypeId.From(" "), ""));

            var result = new DialogueGraphCompiler().Compile(authoredGraph);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Graph, Is.Null);
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.GraphIdMissing));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.EntryNodeNotFound));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.NodeIdMissing));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.DuplicateNodeId));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.NodeTypeIdMissing));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.EdgeTargetIdMissing));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.EdgeTargetNotFound));
        }

        [Test]
        public void Compile_RejectsInvalidVersionMetadataAndEntryIdentity()
        {
            var authoredGraph = new AuthoredDialogueGraph(
                GraphId.From("graph-main"),
                0,
                -1,
                default,
                new[] { new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "") });

            var result = new DialogueGraphCompiler().Compile(authoredGraph);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.SchemaVersionInvalid));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.ContentVersionInvalid));
            Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.EntryNodeIdMissing));
        }

        [Test]
        public void Compile_AllowsCyclesAndWarnsForUnreachableNodes()
        {
            var authoredGraph = CreateGraph(
                "graph-main",
                "root",
                new AuthoredNode(NodeId.From("orphan"), NodeTypeId.From("line"), ""),
                new AuthoredNode(NodeId.From("child"), NodeTypeId.From("line"), "", NodeId.From("root")),
                new AuthoredNode(NodeId.From("root"), NodeTypeId.From("entry"), "", NodeId.From("child")));

            var result = new DialogueGraphCompiler().Compile(authoredGraph);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Diagnostics.Count(diagnostic => diagnostic.Severity == CompilationDiagnosticSeverity.Warning), Is.EqualTo(1));
            Assert.That(result.Diagnostics.Single().Code, Is.EqualTo(CompilationDiagnosticCodes.NodeUnreachable));
            Assert.That(result.Diagnostics.Single().NodeId, Is.EqualTo(NodeId.From("orphan")));
        }

        [Test]
        public void Compile_RejectsConfiguredStructuralLimits()
        {
            var authoredGraph = CreateGraph(
                "graph-main",
                "node-a",
                new AuthoredNode(NodeId.From("node-a"), NodeTypeId.From("entry"), "", NodeId.From("node-b"), NodeId.From("node-b")),
                new AuthoredNode(NodeId.From("node-b"), NodeTypeId.From("line"), ""));
            var nodeLimitOptions = new DialogueGraphCompilerOptions(maximumNodeCount: 1, maximumConnectionCount: 5);

            var nodeLimitResult = new DialogueGraphCompiler(nodeLimitOptions).Compile(authoredGraph);

            Assert.That(nodeLimitResult.Succeeded, Is.False);
            Assert.That(nodeLimitResult.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.NodeLimitExceeded));

            var connectionLimitOptions = new DialogueGraphCompilerOptions(maximumNodeCount: 2, maximumConnectionCount: 1);
            var connectionLimitResult = new DialogueGraphCompiler(connectionLimitOptions).Compile(authoredGraph);

            Assert.That(connectionLimitResult.Succeeded, Is.False);
            Assert.That(connectionLimitResult.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain(CompilationDiagnosticCodes.ConnectionLimitExceeded));
        }

        [Test]
        public void AssetAdapter_PreservesAuthoredIdentityMetadataAndOpaqueContent()
        {
            var asset = ScriptableObject.CreateInstance<DialogueGraphAsset>();
            try
            {
                asset.GraphId = "asset-graph";
                asset.SchemaVersion = 2;
                asset.ContentVersion = 4;
                asset.EntryNodeId = "entry";
                asset.Nodes.Add(new DialogueNodeAsset
                {
                    Id = "entry",
                    TypeId = "future-node-type",
                    ContentJson = "{\"futurePayload\":true}",
                    OutgoingNodeIds = { "next", "entry" }
                });
                asset.Nodes.Add(new DialogueNodeAsset
                {
                    Id = "next",
                    TypeId = "future-node-type",
                    ContentJson = "untouched"
                });

                var adapted = new DialogueGraphAssetAdapter().Adapt(asset);
                var result = new DialogueGraphCompiler().Compile(adapted);

                Assert.That(result.Succeeded, Is.True);
                Assert.That(result.Graph.GraphId, Is.EqualTo(GraphId.From("asset-graph")));
                Assert.That(result.Graph.SchemaVersion, Is.EqualTo(2));
                Assert.That(result.Graph.ContentVersion, Is.EqualTo(4));
                Assert.That(result.Graph.Nodes[0].NodeTypeId, Is.EqualTo(NodeTypeId.From("future-node-type")));
                Assert.That(result.Graph.Nodes[0].ContentJson, Is.EqualTo("{\"futurePayload\":true}"));
                Assert.That(result.Graph.Nodes[0].OutgoingNodeIndices, Is.EqualTo(new[] { 1, 0 }));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        private static AuthoredDialogueGraph CreateGraph(string graphId, string entryNodeId, params AuthoredNode[] nodes)
        {
            return new AuthoredDialogueGraph(GraphId.From(graphId), 3, 7, NodeId.From(entryNodeId), nodes);
        }
    }
}