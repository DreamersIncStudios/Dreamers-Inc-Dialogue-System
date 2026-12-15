# Dreamers Dialogue

Dreamers Dialogue is a Unity Package Manager package for a managed dialogue system. Milestones 2–4 provide authored graph data, deterministic compilation, and a presentation-neutral asynchronous execution runtime. UI Toolkit presentation, Fluid migration, and gameplay integrations remain future work.

## Requirements

- Unity 6, with `6000.0` as the declared minimum editor version.
- No optional Unity packages are required by the core package.

The minimum editor version is a package target, not a claim that the full product has passed compatibility testing. The import-test project currently uses Unity `6000.7.0f1`; compatibility with the declared minimum remains unverified. See the repository's `Project_Context.md` and `Documentation/Upstream_Audit.md` for baseline status.

## Install from disk

In Unity, open **Window > Package Manager**, choose **+ > Add package from disk...**, and select this package's `package.json`. For local development, the package is also available as an embedded package from the repository's `Packages` directory.

## Assembly boundaries

- `Dreamers.Dialogue.Runtime` contains the engine-only core boundary.
- `Dreamers.Dialogue.Editor` is restricted to the Unity Editor.
- `Dreamers.Dialogue.Presentation.UIToolkit` depends on Runtime.
- Input System, Entities, Localization, Addressables, and Timeline assemblies are enabled only when their corresponding Unity package is installed. None is a dependency of the core package.

## Compile an authored graph

Create a `DialogueGraphAsset` from **Assets > Create > Dreamers > Dialogue > Dialogue Graph**, assign its graph and entry-node IDs, then add nodes with stable IDs, type IDs, opaque JSON content, and ordered outgoing node IDs. Compilation adapts the asset without changing it:

```csharp
var compiler = new DialogueGraphCompiler();
var adapter = new DialogueGraphAssetAdapter();
var result = compiler.Compile(graphAsset, adapter);

if (result.Succeeded)
{
    CompiledDialogueGraph compiledGraph = result.Graph;
}
else
{
    foreach (var diagnostic in result.Diagnostics)
    {
        Debug.LogError(diagnostic.Message);
    }
}
```

Compilation sorts nodes by ID, preserves outgoing edge order and opaque content, and resolves connections to node indices. The default limits are 100,000 nodes and 1,000,000 connections; these can be adjusted with `DialogueGraphCompilerOptions`.

## Runtime execution and presentation

Provide an `IDialoguePresentation` implementation and start a compiled graph with `DialogueRunner`. The returned `Awaitable<DialogueResult>` completes with `Completed`, `Cancelled`, or `Failed`; failures include structured diagnostics. Starting another conversation on the same runner cancels and replaces its active session.

```csharp
var runner = new DialogueRunner(
    presentation,
    actions: actionRegistry,
    conditions: conditionRegistry,
    graphResolver: graphResolver);
DialogueResult result = await runner.StartAsync(compiledGraph, cancellationToken);
```

`PresentLineAsync` should complete when the line is continued, and `PresentChoicesAsync` returns the selected index. Both receive the session cancellation token. `Clear` is called when a conversation completes, is cancelled, fails, or is replaced. Presentation DTOs contain only IDs, text, and content references; they do not depend on UI Toolkit or scene objects. Async actions receive the same context and cancellation token. Implementations should observe cancellation; generation values let adapters reject callbacks arriving after replacement.

Built-in node type IDs and payload/connection rules are:

| Type ID | Payload | Outgoing connections |
| --- | --- | --- |
| `entry` | Empty or `{}` | Exactly one entry connection |
| `line` | `{"speakerId":"guide","text":"Hello","portraitReference":"portrait-id","voiceReference":"voice-id"}`; speaker and content references are optional | Zero or one; zero ends the current graph |
| `choice` | `{"choices":[{"id":"accept","text":"Accept"},{"id":"decline","text":"Decline"}]}` | At least one; choices map to outgoing connections in authored order and counts must match |
| `branch` | `{"conditionId":"quest.ready","payloadJson":"{}"}` | Exactly two; edge 0 is true and edge 1 is false |
| `action` | `{"actionId":"inventory.grant","payloadJson":"item-key"}` | Zero or one; zero ends the current graph |
| `terminal` | Empty or `{}` | None |
| `nested-graph` | `{"graphId":"graph-id"}` | Zero or one continuation; the nested graph must be registered with `IDialogueGraphResolver` |

Line, choice, action, and condition payloads are validated before use. Actions and conditions are created by their registries and can be extended without adding runtime assembly dependencies. The runner limits nested depth and total node executions to protect against recursive graphs and flow cycles.

See [`Documentation~/Architecture.md`](Documentation~/Architecture.md) for the model and validation details. The isolated package import and edit-mode test project is at the repository root in `Tests/PackageImportProject`. The Unity CI job requires the repository's `UNITY_LICENSE` GitHub Actions secret.