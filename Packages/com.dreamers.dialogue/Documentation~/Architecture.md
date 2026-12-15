# Architecture

## Current milestone

Milestones 2–4 implement the authored graph model, deterministic compilation, runtime session/state machine, and asynchronous presentation contracts. UI Toolkit presentation, gameplay integrations, and Fluid migration remain future work.

## Assembly boundaries

- `Dreamers.Dialogue.Runtime` is the core runtime assembly and has no package-assembly references.
- `Dreamers.Dialogue.Editor` is restricted to the Unity Editor and references Runtime.
- `Dreamers.Dialogue.Presentation.UIToolkit` is included in this package, references Runtime, and adds no external package dependency.
- Input System, Entities, Localization, Addressables, and Timeline each have a separate assembly. Each optional assembly references Runtime and its matching Unity assembly, and is gated by a version define so it is omitted when that dependency is unavailable.
- Runtime and presentation assembly-loading smoke tests are Editor-only and pass in the isolated import project. Entities integration and performance test assembly definitions are present and gated on their corresponding packages, but no test implementations have been added to them yet.

## Authored graph and compilation

- `GraphId`, `NodeId`, and `NodeTypeId` are distinct ordinal string identities. Compilation validates them but never generates, normalizes, or writes them back.
- `DialogueGraphAsset` stores graph identity, positive schema/content versions, an entry-node ID, and a list of nodes. Each node stores its identity, type identity, opaque JSON content, and ordered outgoing node IDs.
- `DialogueGraphAssetAdapter` copies the native asset into the package-neutral `AuthoredDialogueGraph` model. `IAuthoredGraphAdapter<TGraph>` is the boundary for future legacy sources; core Runtime has no Fluid dependency.
- `DialogueGraphCompiler` sorts nodes by stable ID, resolves entry and edge references to indices, preserves authored edge order and content strings, and creates the ID-to-index lookup. Compiled graph/node objects expose read-only data.
- Missing or duplicate IDs, invalid version metadata, absent entries, null nodes, dangling references, and configured size-limit violations are errors. Cycles are allowed; nodes not reachable from the entry point produce warnings.
- Default compile limits are 100,000 nodes and 1,000,000 connections. `DialogueGraphCompilerOptions` permits explicitly chosen lower or higher limits.
- Content JSON is retained opaquely by compilation. The runtime validates payloads only for registered built-in node types and does not discard unknown compiled content.

## Runtime execution

- `DialogueRunner` owns one active `DialogueSession`. Replacing a running session cancels it before starting the new one; `Stop` cancels the active token and reports a `DialogueStopReason`.
- A session owns its current compiled graph and node index, state machine, cancellation source, generation, node-execution count, and nested graph stack. Async continuations check cancellation and the runner's current session generation before advancing.
- `DialogueStateMachine` centralizes legal state changes. Invalid transitions are converted into failed results with diagnostics; terminal states cannot transition again.
- Node executors are registered by stable type ID. Built-ins support `entry`, `line`, `choice`, `branch`, `action`, `terminal`, and `nested-graph`. Unknown types fail explicitly.
- Entry nodes require one outgoing edge. Lines and actions allow zero or one; zero completes the current graph. Choices require one or more options with a one-to-one ordered edge mapping. Branches require two edges, with true on edge 0 and false on edge 1. Terminal nodes have no outgoing edges.
- Line payloads contain optional `speakerId`, `portraitReference`, and `voiceReference`, plus required non-whitespace `text`. Choice payloads contain ordered choices with unique stable IDs and non-whitespace text. Branch payloads contain `conditionId` and optional opaque `payloadJson`; action payloads contain `actionId` and optional `payloadJson`. Node content is JSON parsed through Unity `JsonUtility`.
- `DialogueActionRegistry` creates asynchronous actions by stable ID; `DialogueConditionRegistry` creates synchronous deterministic conditions. Unknown registrations, malformed required fields, invalid choice selections, and illegal edge selections produce structured diagnostics.
- Nested calls resolve a compiled graph by `GraphId`, preserve the caller frame, and return to the call node's sole continuation edge after the child graph completes. A missing resolver/graph or excessive nesting fails safely.

## Presentation and async contracts

- `IDialoguePresentation` accepts presentation-neutral line and choice DTOs. Line presentation completes when the user continues; choice presentation returns the selected index from the supplied ordered set. The runtime validates that index before following the matching edge.
- Presentation requests and async actions receive the session cancellation token. Adapters should observe it to finish pending work promptly; the runtime additionally rejects completion from replaced or cancelled generations before updating the session.
- The presentation port receives a synchronous `Clear` notification with a completion, cancellation, failure, or replacement reason. DTOs carry the session generation so adapters can filter any callbacks they own.
- The default runner limits nesting to 32 graph calls and one hundred thousand node executions per session. Both limits are configurable; the execution limit also stops graph cycles that would otherwise run forever.
- Runtime tests use a fake presenter and cover line/action/choice/branch/terminal flow, nested return, missing registrations, invalid choice responses, cancellation of pending presentation/action, stale replacement callbacks, and illegal state transitions.

## Compatibility and validation

The package declares Unity `6000.0` as its minimum. The isolated import project and CI use Unity `6000.7.0f1`; compatibility with the declared minimum has not yet been verified. The package import project is `Tests/PackageImportProject` at the repository root; its EditMode tests cover compilation and the package runtime contracts, but not UI presentation or Fluid migration.

The full product architecture and migration requirements are tracked in the repository's `Project_Context.md` and `Documentation/Upstream_Audit.md`. Milestone 0's upstream audit remains incomplete, so this package foundation does not claim that migration is ready or complete.
