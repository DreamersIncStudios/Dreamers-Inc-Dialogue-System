# Dreamers Dialogue System

## Project Context & Implementation Specification

**Document status:** Architecture baseline / implementation
specification\
**Version:** 1.0\
**Date:** 2026-12-14\
**Target engine:** Unity 6 (6000.0 LTS baseline; validate against the
exact project editor version)\
**Primary package:** `com.dreamers.dialogue`\
**Source foundation:** `ashblue/fluid-dialogue`\
**Primary goals:** modern managed dialogue runtime, native UI Toolkit
presentation, extensible gameplay integration, optional Unity Entities
bridge.

------------------------------------------------------------------------

# 1. Executive summary

Dreamers Dialogue System is a reusable, data-driven dialogue framework
for Unity 6. It uses Fluid Dialogue as a conceptual and asset-authoring
foundation while modernizing runtime execution, presentation,
integration, validation, and packaging.

The system must preserve the strengths of a visual graph workflow while
removing unnecessary coupling between graph assets, runtime execution,
game-specific logic, and UI.

The central architectural rule is:

> Dialogue authoring, dialogue execution, gameplay integration, and
> presentation are separate layers connected through explicit contracts.

The core runtime is managed C#. It is not an ECS simulation. Dialogue is
sequential, stateful, driven by player input and asynchronous
operations, and commonly interacts with managed Unity objects. DOTS is
supported through an optional bridge that translates typed dialogue
commands and queries into ECS operations at safe system boundaries.

The primary presentation implementation is UI Toolkit. The core runtime
has no dependency on UI Toolkit, uGUI, `Canvas`, or `EventSystem`.

## 1.1 Product goals

1.  Run on Unity 6 with supported, explicit package dependencies.
2.  Keep graph authoring visual and designer-friendly.
3.  Compile authored graphs into deterministic, indexed runtime data.
4.  Execute nodes using an explicit state machine and event-driven async
    actions.
5.  Provide a production-ready UI Toolkit conversation view.
6.  Support keyboard, mouse, and controller navigation through the Input
    System.
7.  Integrate with ECS/gameplay systems through typed commands and query
    interfaces.
8.  Support localization, voice, save/resume, nested dialogue, and
    interruption as optional capabilities.
9.  Provide migration tooling for existing Fluid Dialogue assets.
10. Be testable without loading a scene or requiring a specific game.

## 1.2 Non-goals

-   Replacing Unity's general-purpose visual scripting or quest
    framework.
-   Making Entities/DOTS mandatory.
-   Requiring Burst or Jobs for dialogue interpretation.
-   Requiring Localization, Addressables, Timeline, FMOD, or a specific
    input device.
-   Requiring uGUI or an EventSystem for UI Toolkit presentation.
-   Embedding Project Rebirth-specific quest, inventory, combat, or
    character logic in the reusable package.
-   Rebuilding the existing graph editor before runtime compatibility
    and migration are understood.

## 1.3 Design principles

-   **Managed runtime, optional ECS bridge.**
-   **Authored assets remain the source of truth.**
-   **Compile once, execute many times.**
-   **Stable IDs, never serialized object addresses or array positions
    as identity.**
-   **Explicit ownership and cancellation of asynchronous work.**
-   **Event-driven UI updates; no per-frame polling for static dialogue
    state.**
-   **No reflection in the hot execution path.**
-   **No LINQ or avoidable temporary allocations in runtime traversal.**
-   **Optional integrations are isolated in separate assemblies.**
-   **Compatibility and migration are explicit, versioned features.**

------------------------------------------------------------------------

# 2. Repository baseline and audit assumptions

Source repository: <https://github.com/ashblue/fluid-dialogue>

Fluid Dialogue is the upstream source foundation. The intended reuse
includes the visual graph-authoring concepts, node/connection model,
conditions, actions, variables, and existing dialogue asset concepts
where practical.

The previous repository review identified a ScriptableObject graph
workflow, a controller-oriented runtime, custom action/condition
extension points, variable databases, persistence/resume concepts, and a
presentation model that can be connected to a consumer-provided UI.

**Important audit boundary:** this specification is an architecture and
implementation target, not a verified line-by-line inventory of every
upstream source file. Before implementation, record the exact upstream
commit, inspect all package manifests and assembly definitions, map
serialized types, and run the existing test suite. Do not assume every
class or lifecycle method described in older documentation still exists
unchanged in the checked-out revision.

## 2.1 Required source audit

Create `Documentation/Upstream_Audit.md` before changing source. Record:

-   Upstream repository URL and exact commit SHA.
-   License and attribution requirements.
-   Unity editor version used by upstream.
-   All `package.json` manifests and package dependencies.
-   All `.asmdef` files and assembly references.
-   Public runtime classes and serialized fields.
-   Graph, node, edge, action, condition, variable, and database types.
-   Runtime lifecycle and event ordering.
-   Serialization format and stable identifiers.
-   Existing save/resume behavior.
-   Editor-only code and editor dependencies.
-   Reflection, `SendMessage`, LINQ, coroutines, Update polling, and
    allocations.
-   Existing tests and known defects.
-   Existing graph assets used as migration fixtures.

Do not rename or delete serialized types until their asset impact is
known.

## 2.2 Preserve versus replace

  -----------------------------------------------------------------------
  Area                                Direction
  ----------------------------------- -----------------------------------
  Visual graph authoring              Preserve initially; adapt only as
                                      required

  ScriptableObject authoring data     Preserve as authoring source

  Runtime graph traversal             Replace with compiled
                                      representation

  Controller lifecycle                Replace incrementally with
                                      runner/session/state machine

  Actions and conditions              Preserve migration adapters;
                                      introduce typed contracts

  Variables                           Migrate to typed scoped store

  Presentation callbacks              Adapt to presentation-neutral
                                      events/requests

  UI                                  Add native UI Toolkit package

  ECS                                 Add optional integration package

  Save/resume                         Preserve semantics; version and
                                      harden format

  Editor tooling                      Retain initially; add
                                      validation/compiler diagnostics
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 3. Supported Unity and package baseline

## 3.1 Version policy

-   Target Unity 6, minimum editor version to be selected after testing
    against the actual project baseline.
-   Use the Unity 6 `Awaitable` API only when the selected minimum Unity
    6 version supports the required APIs.
-   Do not use APIs marked experimental without documenting the risk.
-   Pin package versions in the package manifest and lock file for
    reproducible CI.
-   Do not automatically float to the newest package versions.

## 3.2 Package dependency policy

The core package should have the smallest possible dependency set.

  ---------------------------------------------------------------------------------
  Package                           Required by             Policy
  --------------------------------- ----------------------- -----------------------
  `com.unity.modules` / Unity       Core                    Use only required
  built-ins                                                 built-in modules

  UI Toolkit                        UI Toolkit presentation Built into Unity; no
  (`UnityEngine.UIElements`)                                uGUI dependency

  `com.unity.inputsystem`           Input adapter           Optional
                                                            presentation/input
                                                            integration

  `com.unity.entities`              ECS integration         Optional integration
                                                            only

  `com.unity.localization`          Localization adapter    Optional

  `com.unity.addressables`          Async content/voice     Optional
                                    adapter                 

  `com.unity.timeline`              Timeline adapter        Optional

  `com.unity.test-framework`        Tests                   Development dependency

  `com.unity.performance-testing`   Performance tests       Development dependency,
                                                            if used

  Fluid upstream packages           Migration/editor        Retain only where
                                    compatibility           source audit proves
                                                            necessary
  ---------------------------------------------------------------------------------

Do not add every optional package to the root package manifest. Optional
integrations should be separate packages or optional assembly
definitions with documented package dependencies.

------------------------------------------------------------------------

# 4. Repository and package structure

Recommended Unity Package Manager layout:

``` text
Packages/
  com.dreamers.dialogue/
    package.json
    CHANGELOG.md
    LICENSE.md
    Third Party Notices.md

    Runtime/
      Core/
      Graph/
      Compilation/
      Execution/
      Variables/
      Commands/
      Events/
      Persistence/
      Localization/
      Audio/
      Properties/

    Presentation/
      UIToolkit/
        Runtime/
        UXML/
        USS/
        Resources/

    Integrations/
      InputSystem/
      Entities/
      Localization/
      Addressables/
      Timeline/

    Editor/
      Graph/
      Inspectors/
      Compilation/
      Validation/
      Migration/
      Diagnostics/

    Tests/
      Runtime/
      Compilation/
      Persistence/
      Presentation/
      Integration/
      Performance/

    Samples~/
      BasicConversation/
      BranchingConversation/
      ProjectRebirthAdapterExample/

    Documentation~/
      Architecture.md
      Migration.md
      Extending.md
      Performance.md
```

If independent distribution is preferred, split the optional
integrations into separate UPM packages after the first stable release.
Initially, one repository with separate asmdefs and optional package
references is easier to maintain.

## 4.1 Assembly definitions

Use the following assembly names. These are proposed exact names;
implement them consistently.

  -----------------------------------------------------------------------------------------------------------------------------------------------
  Assembly name                                Assembly definition path                                                   References
  -------------------------------------------- -------------------------------------------------------------------------- -----------------------
  `Dreamers.Dialogue.Runtime`                  `Runtime/Dreamers.Dialogue.Runtime.asmdef`                                 Unity engine only

  `Dreamers.Dialogue.Presentation.UIToolkit`   `Presentation/UIToolkit/Dreamers.Dialogue.Presentation.UIToolkit.asmdef`   Runtime

  `Dreamers.Dialogue.InputSystem`              `Integrations/InputSystem/Dreamers.Dialogue.InputSystem.asmdef`            Runtime, UI Toolkit
                                                                                                                          presentation, Input
                                                                                                                          System

  `Dreamers.Dialogue.Entities`                 `Integrations/Entities/Dreamers.Dialogue.Entities.asmdef`                  Runtime, Entities

  `Dreamers.Dialogue.Localization`             `Integrations/Localization/Dreamers.Dialogue.Localization.asmdef`          Runtime, Localization

  `Dreamers.Dialogue.Addressables`             `Integrations/Addressables/Dreamers.Dialogue.Addressables.asmdef`          Runtime, Addressables

  `Dreamers.Dialogue.Timeline`                 `Integrations/Timeline/Dreamers.Dialogue.Timeline.asmdef`                  Runtime, Timeline

  `Dreamers.Dialogue.Editor`                   `Editor/Dreamers.Dialogue.Editor.asmdef`                                   Runtime; Editor-only

  `Dreamers.Dialogue.Tests`                    `Tests/Runtime/Dreamers.Dialogue.Tests.asmdef`                             Runtime; Test Framework

  `Dreamers.Dialogue.Presentation.Tests`       `Tests/Presentation/Dreamers.Dialogue.Presentation.Tests.asmdef`           Runtime, UI Toolkit
                                                                                                                          presentation; Test
                                                                                                                          Framework

  `Dreamers.Dialogue.Entities.Tests`           `Tests/Integration/Dreamers.Dialogue.Entities.Tests.asmdef`                Runtime, Entities; Test
                                                                                                                          Framework

  `Dreamers.Dialogue.PerformanceTests`         `Tests/Performance/Dreamers.Dialogue.PerformanceTests.asmdef`              Runtime; Performance
                                                                                                                          Testing
  -----------------------------------------------------------------------------------------------------------------------------------------------

### Runtime asmdef JSON

`Runtime/Dreamers.Dialogue.Runtime.asmdef`:

``` json
{
  "name": "Dreamers.Dialogue.Runtime",
  "rootNamespace": "Dreamers.Dialogue",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

### UI Toolkit asmdef JSON

`Presentation/UIToolkit/Dreamers.Dialogue.Presentation.UIToolkit.asmdef`:

``` json
{
  "name": "Dreamers.Dialogue.Presentation.UIToolkit",
  "rootNamespace": "Dreamers.Dialogue.Presentation.UIToolkit",
  "references": [
    "Dreamers.Dialogue.Runtime"
  ],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

### Input System asmdef JSON

`Integrations/InputSystem/Dreamers.Dialogue.InputSystem.asmdef`:

``` json
{
  "name": "Dreamers.Dialogue.InputSystem",
  "rootNamespace": "Dreamers.Dialogue.InputSystem",
  "references": [
    "Dreamers.Dialogue.Runtime",
    "Dreamers.Dialogue.Presentation.UIToolkit",
    "Unity.InputSystem"
  ],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

### Entities asmdef JSON

`Integrations/Entities/Dreamers.Dialogue.Entities.asmdef`:

``` json
{
  "name": "Dreamers.Dialogue.Entities",
  "rootNamespace": "Dreamers.Dialogue.Entities",
  "references": [
    "Dreamers.Dialogue.Runtime",
    "Unity.Entities"
  ],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

### Editor asmdef JSON

`Editor/Dreamers.Dialogue.Editor.asmdef`:

``` json
{
  "name": "Dreamers.Dialogue.Editor",
  "rootNamespace": "Dreamers.Dialogue.Editor",
  "references": [
    "Dreamers.Dialogue.Runtime"
  ],
  "includePlatforms": [
    "Editor"
  ],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

**Assembly reference note:** Unity package and assembly names can vary
by installed package version. Confirm the exact assembly names in the
installed package before committing. In particular, confirm the Input
System, Entities, Localization, Addressables, Timeline, and test
assembly names. The core runtime must compile when all optional packages
are absent.

## 4.2 Namespace conventions

``` text
Dreamers.Dialogue
Dreamers.Dialogue.Graph
Dreamers.Dialogue.Compilation
Dreamers.Dialogue.Execution
Dreamers.Dialogue.Variables
Dreamers.Dialogue.Commands
Dreamers.Dialogue.Events
Dreamers.Dialogue.Persistence
Dreamers.Dialogue.Presentation.UIToolkit
Dreamers.Dialogue.InputSystem
Dreamers.Dialogue.Entities
Dreamers.Dialogue.Localization
Dreamers.Dialogue.Addressables
Dreamers.Dialogue.Timeline
Dreamers.Dialogue.Editor
```

Avoid ambiguous namespaces such as `Core`, `Utils`, or `Manager`.

------------------------------------------------------------------------

# 5. Layered architecture

``` mermaid
flowchart TD
    A[Graph Authoring Assets] --> B[Graph Compiler]
    B --> C[Compiled Dialogue Graph]
    C --> D[Dialogue Runner]
    D --> E[Dialogue Session / State Machine]
    E --> F[Execution Services]
    F --> G[Presentation Port]
    G --> H[UI Toolkit Presenter]
    H --> I[UXML / USS View]
    H --> J[Input System Adapter]
    F --> K[Dialogue Command Port]
    K --> L[Game Integration Adapter]
    L --> M[ECS Command Queue / Gameplay APIs]
    M --> N[ECS Systems]
    N --> O[Gameplay State]
    O --> P[Query Adapter]
    P --> F
```

## 5.1 Dependency direction

-   Runtime may define interfaces for presentation, command dispatch,
    query access, localization, and persistence.
-   Presentation depends on Runtime.
-   Input System integration depends on Runtime and the relevant
    presentation/input abstractions.
-   Entities integration depends on Runtime and Entities.
-   Editor depends on Runtime and UnityEditor APIs.
-   Runtime must never reference Editor, UI Toolkit presentation, Input
    System, Entities, or a game assembly.
-   Game-specific assemblies implement runtime interfaces or register
    adapters.

## 5.2 Runtime ownership

A `DialogueRunner` owns one active `DialogueSession` unless configured
to support multiple concurrent sessions. The initial release should
support one active session per runner. Multiple independent runners can
exist for separate UI/world contexts.

A session owns:

-   Current compiled graph reference.
-   Current node index and stable node ID.
-   Session and conversation variable scopes.
-   Execution state.
-   Cancellation source.
-   Pending asynchronous operation.
-   Execution stack for nested graphs, if enabled.
-   A monotonic session generation/token to reject stale callbacks.

The runner owns service registrations and starts/stops sessions. The
presentation owns its visual tree and subscriptions. The ECS bridge owns
its command queue and ECS-side processing.

------------------------------------------------------------------------

# 6. Core domain model and class responsibilities

## 6.1 Authored graph model

These types represent designer-authored content and should not be
mutated during runtime.

  -----------------------------------------------------------------------
  Type                                Responsibility
  ----------------------------------- -----------------------------------
  `DialogueGraphAsset`                ScriptableObject root for a
                                      conversation

  `DialogueNodeAsset`                 Authored node identity, type, and
                                      payload

  `DialogueConnectionAsset`           Authored directed edge

  `DialogueNodeId`                    Stable serializable node identifier

  `DialogueGraphId`                   Stable graph identifier

  `DialogueNodeType`                  Stable node type identifier

  `DialogueGraphMetadata`             Schema version, title, tags,
                                      authoring metadata

  `DialoguePayloadAsset`              Serialized node-specific content

  `DialogueGraphValidator`            Editor/build-time structural
                                      validation
  -----------------------------------------------------------------------

Do not use an array index as a durable node ID. Indices may change when
a graph is edited or recompiled.

## 6.2 Compiled graph model

Compiled structures are immutable after creation.

``` csharp
public readonly struct CompiledDialogueNode
{
    public readonly int NodeId;
    public readonly DialogueNodeType Type;
    public readonly int PayloadIndex;
    public readonly int FirstConnection;
    public readonly ushort ConnectionCount;

    public CompiledDialogueNode(
        int nodeId,
        DialogueNodeType type,
        int payloadIndex,
        int firstConnection,
        ushort connectionCount)
    {
        NodeId = nodeId;
        Type = type;
        PayloadIndex = payloadIndex;
        FirstConnection = firstConnection;
        ConnectionCount = connectionCount;
    }
}
```

Recommended supporting types:

-   `CompiledDialogueGraph`
-   `CompiledDialogueConnection`
-   `CompiledDialoguePayloadTable`
-   `CompiledDialogueGraphIndex`
-   `DialogueCompilationResult`
-   `DialogueCompilationDiagnostic`
-   `DialogueGraphCompiler`

Use arrays for immutable node and connection data. Use a dictionary from
stable node ID to compiled index for fast entry/resume lookup. Build the
dictionary once during compilation, not during traversal.

Do not put arbitrary managed action instances into serialized compiled
graph assets. Store stable action type IDs and payload indices; resolve
action factories/registrations through a runtime registry.

## 6.3 Runtime classes

  -----------------------------------------------------------------------
  Class/interface                     Responsibility
  ----------------------------------- -----------------------------------
  `DialogueRunner`                    Public entry point; starts, stops,
                                      resumes sessions

  `DialogueSession`                   Owns one conversation's mutable
                                      runtime state

  `DialogueContext`                   Exposes session, variables,
                                      services, and cancellation

  `DialogueStateMachine`              Enforces legal execution
                                      transitions

  `DialogueExecutionEngine`           Drives node/action/condition
                                      progression

  `DialogueNodeExecutorRegistry`      Maps node type to executor

  `IDialogueNodeExecutor`             Executes one compiled node

  `DialogueActionRegistry`            Maps stable action IDs to factories

  `IDialogueAction`                   Async action contract

  `IDialogueCondition`                Synchronous condition contract

  `IDialogueConditionEvaluator`       Evaluates condition groups

  `DialogueServiceRegistry`           Resolves registered ports/adapters

  `DialogueResult`                    Completed, cancelled, or failed
                                      outcome

  `DialogueDiagnostic`                Structured error/warning details
  -----------------------------------------------------------------------

## 6.4 Public runner API

The API should be small and stable.

``` csharp
public interface IDialogueRunner
{
    bool IsRunning { get; }
    DialogueSession CurrentSession { get; }

    Awaitable<DialogueResult> StartAsync(
        CompiledDialogueGraph graph,
        DialogueStartOptions options,
        CancellationToken cancellationToken = default);

    void Stop(DialogueStopReason reason = DialogueStopReason.Requested);

    Awaitable<DialogueResult> ResumeAsync(
        CompiledDialogueGraph graph,
        DialogueSaveData saveData,
        CancellationToken cancellationToken = default);
}
```

The concrete `DialogueRunner` can expose convenience methods,
diagnostics, and events. Do not make UI code depend on concrete
implementation details when an interface suffices.

`StartAsync` semantics must be documented: it completes when the
conversation ends, is cancelled, or fails. Presentation updates are
emitted during execution. The returned Awaitable must not be awaited
more than once. If multiple observers need completion, expose a normal
event or a separate Task-based observation API where justified; do not
share/re-await one pooled Awaitable.

## 6.5 Session state

``` csharp
public enum DialogueExecutionState : byte
{
    Idle,
    EnteringNode,
    ExecutingActions,
    PresentingLine,
    WaitingForPlayer,
    EvaluatingConditions,
    Advancing,
    Completed,
    Cancelled,
    Failed
}
```

Legal transitions should be centralized in `DialogueStateMachine`.
Invalid transitions should produce a diagnostic in development builds
and fail safely in production.

Session generation increments when a session starts, stops, or is
replaced. Every async continuation that can publish results must verify
that its generation is still current.

------------------------------------------------------------------------

# 7. Runtime execution contracts

## 7.1 Action contract

Use Unity 6 `Awaitable` for operations that need asynchronous
completion.

``` csharp
public interface IDialogueAction
{
    Awaitable ExecuteAsync(
        DialogueContext context,
        CancellationToken cancellationToken);
}
```

Action implementations should be stateless where possible. Per-execution
mutable data belongs in the context or a per-invocation state object.
The action registry should create or retrieve actions according to an
explicit lifetime policy.

Action types:

-   `Immediate`: synchronous work wrapped in the async contract only if
    needed.
-   `Awaitable`: waits for external work.
-   `Presentation`: sends a request to the presentation port and may
    await acknowledgement.
-   `Command`: dispatches a gameplay command and may await its result.
-   `Flow`: changes graph progression through defined execution results.

Avoid implementing an `Update()` method on every action. If an action
truly needs frame-by-frame sampling (for example, waiting on a cinematic
director state), isolate that behavior in a specialized adapter and
await a completion signal where possible.

### Example action

``` csharp
public sealed class SetDialogueVariableAction : IDialogueAction
{
    private readonly SetVariablePayload _payload;

    public SetDialogueVariableAction(SetVariablePayload payload)
    {
        _payload = payload;
    }

    public Awaitable ExecuteAsync(
        DialogueContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        context.Variables.Set(
            _payload.VariableId,
            _payload.Value);

        return Awaitable.Completed;
    }
}
```

Verify the exact Unity 6 `Awaitable.Completed` API in the target editor.
If unavailable in the selected minimum version, use the supported
completed-awaitable pattern for that version.

## 7.2 Condition contract

Conditions should be synchronous and deterministic for a given context
snapshot.

``` csharp
public interface IDialogueCondition
{
    bool Evaluate(DialogueContext context);
}
```

For data that requires an asynchronous ECS query or remote operation, do
not hide async work inside `Evaluate`. Resolve the data through an
explicit async query action before branching, or add a separate
asynchronous condition contract with explicit semantics. The default
condition evaluator remains synchronous.

## 7.3 Node executor contract

``` csharp
public interface IDialogueNodeExecutor
{
    DialogueNodeType NodeType { get; }

    Awaitable<NodeExecutionResult> ExecuteAsync(
        CompiledDialogueNode node,
        DialogueContext context,
        CancellationToken cancellationToken);
}
```

`NodeExecutionResult` should be a readonly value type with a result kind
and optional next-node ID/presentation payload reference. Do not use
exceptions for normal branching.

## 7.4 Presentation port

The runtime sends presentation-neutral messages.

``` csharp
public interface IDialoguePresentation
{
    Awaitable PresentLineAsync(
        DialogueLinePresentation line,
        CancellationToken cancellationToken);

    Awaitable<int> PresentChoicesAsync(
        DialogueChoiceSet choices,
        CancellationToken cancellationToken);

    void Clear(DialoguePresentationClearReason reason);
}
```

A line presentation includes stable speaker ID, localized text key or
resolved text, portrait/content references, voice reference, and
metadata. It must not contain a `VisualElement`, `Texture2D` UI object,
or `UIDocument` reference.

A choice response returns a stable choice ID or choice index tied to the
supplied choice set version. Validate the returned choice against the
active set before advancing.

## 7.5 Input port

``` csharp
public interface IDialogueInput
{
    Awaitable WaitForContinueAsync(CancellationToken cancellationToken);

    Awaitable WaitForCancelAsync(CancellationToken cancellationToken);

    void SetInputEnabled(bool enabled);
}
```

The UI Toolkit presenter may directly complete the presentation
operation when a continue button is activated. Keep input ownership
explicit so a UI button does not race with an independent gameplay input
listener.

## 7.6 Command and query ports

``` csharp
public interface IDialogueCommandDispatcher
{
    Awaitable<DialogueCommandResult> DispatchAsync(
        DialogueCommand command,
        CancellationToken cancellationToken);
}

public interface IDialogueGameQueries
{
    bool TryGetBoolean(GameQueryId id, out bool value);
    bool TryGetInteger(GameQueryId id, out int value);
    bool TryGetFloat(GameQueryId id, out float value);
}
```

Use typed query contracts for high-value game data such as quests,
inventory, relationship state, and world state. The generic query
interface is for simple, explicitly registered game facts, not an
untyped backdoor into arbitrary gameplay systems.

------------------------------------------------------------------------

# 8. Runtime sequence diagrams

## 8.1 Start and display a conversation

``` mermaid
sequenceDiagram
    actor Game as Game / Interaction System
    participant Runner as DialogueRunner
    participant Compiler as Compiled Graph
    participant Session as DialogueSession
    participant Engine as ExecutionEngine
    participant Presenter as IDialoguePresentation
    participant View as UI Toolkit View

    Game->>Runner: StartAsync(graph, options)
    Runner->>Compiler: Validate compiled graph
    Runner->>Session: Create session
    Runner->>Engine: Execute entry node
    Engine->>Presenter: PresentLineAsync(line)
    Presenter->>View: Update speaker and text
    View-->>Presenter: Continue activated
    Presenter-->>Engine: Presentation completed
    Engine->>Engine: Execute actions and conditions
    Engine->>Engine: Resolve next node
    Engine->>Presenter: Present next line
```

## 8.2 Choice selection

``` mermaid
sequenceDiagram
    participant Engine as ExecutionEngine
    participant Presenter as UI Toolkit Presenter
    participant View as Choice View
    actor Player

    Engine->>Presenter: PresentChoicesAsync(choiceSet)
    Presenter->>View: Bind choice models
    View->>View: Focus initial valid choice
    Player->>View: Navigate / Submit
    View->>Presenter: Selected stable choice ID
    Presenter->>Engine: Complete choice awaitable
    Engine->>Engine: Validate choice ID
    Engine->>Engine: Resolve selected edge
```

## 8.3 ECS command dispatch

``` mermaid
sequenceDiagram
    participant Engine as Dialogue Runtime
    participant Dispatcher as ECS Command Dispatcher
    participant Queue as Managed Command Queue
    participant System as ECS System
    participant Result as Result Bridge

    Engine->>Dispatcher: DispatchAsync(GiveItem)
    Dispatcher->>Queue: Enqueue request + correlation ID
    System->>Queue: Drain at defined system boundary
    System->>System: Apply ECS changes
    System->>Result: Publish correlated result
    Result->>Dispatcher: Complete pending request
    Dispatcher-->>Engine: DialogueCommandResult
```

## 8.4 Stop and cancellation

``` mermaid
sequenceDiagram
    participant Game
    participant Runner
    participant Session
    participant Action
    participant Presenter

    Game->>Runner: Stop()
    Runner->>Session: Cancel session token
    Session->>Action: CancellationToken signalled
    Session->>Presenter: Clear(Stopped)
    Action-->>Session: Cancellation observed
    Session->>Session: Mark Cancelled
    Session-->>Runner: Complete result
```

------------------------------------------------------------------------

# 9. Variables and state scopes

## 9.1 Scope definitions

  -----------------------------------------------------------------------
  Scope                   Lifetime                Example
  ----------------------- ----------------------- -----------------------
  Session                 One active execution    Temporary choice flags

  Conversation            One conversation,       Conversation clue
                          including nested        discovered
                          segments                

  Global dialogue         Across conversations    Dialogue-specific
                          for this save slot      global flag

  Game query              Owned by game systems   Quest state, player
                                                  class, inventory
  -----------------------------------------------------------------------

Game query data is not copied into dialogue storage unless a deliberate
snapshot is required.

## 9.2 Variable API

``` csharp
public interface IDialogueVariableStore
{
    bool TryGet<T>(DialogueVariableId id, out T value);
    void Set<T>(DialogueVariableId id, T value);
    bool Contains(DialogueVariableId id);
    bool Remove(DialogueVariableId id);
}
```

Avoid boxing in frequently accessed typed values. The implementation may
use typed dictionaries or a tagged value representation. Benchmark both
with representative graphs before finalizing.

Variable definitions include a stable ID, name, declared type, default
value, scope, and optional designer description.

Type mismatches must return a structured diagnostic or a `false` result;
they must not silently coerce arbitrary values.

------------------------------------------------------------------------

# 10. UI Toolkit presentation specification

## 10.1 Responsibilities

The UI Toolkit assembly owns:

-   `UIDocument` integration.
-   UXML/USS loading and validation.
-   View construction and teardown.
-   Binding view models to elements.
-   Choice list rendering and focus management.
-   Dialogue history rendering.
-   Typewriter presentation.
-   Continue/cancel controls.
-   UI accessibility labels and focus behavior.
-   UI-specific animation and transition state.

It does not own graph progression, condition evaluation, gameplay
commands, quest state, or persistence.

## 10.2 Class layout

  -----------------------------------------------------------------------
  Class                               Responsibility
  ----------------------------------- -----------------------------------
  `DialogueView`                      MonoBehaviour composition root for
                                      one UIDocument

  `DialoguePresenter`                 Implements `IDialoguePresentation`;
                                      maps runtime requests to views

  `DialogueViewModel`                 Observable presentation state

  `DialogueConversationView`          Speaker, line, continue prompt

  `DialogueChoiceView`                Choice collection and selection

  `DialogueHistoryView`               Scrollable prior lines

  `DialogueSpeakerElement`            Speaker name and portrait

  `DialogueTextElement`               Text and typewriter effect

  `DialogueChoiceElement`             Reusable choice row/button

  `DialoguePromptElement`             Continue/skip prompt

  `DialogueControllerFooter`          Contextual input glyph display

  `DialogueInputGlyphProvider`        Optional glyph resolver contract
  -----------------------------------------------------------------------

Use `VisualElement` subclasses for reusable elements. Do not subclass
`Button` solely to add a factory unless the exact UI Toolkit UXML
factory API for the target Unity version is implemented correctly. A
wrapper element containing a Button is often simpler and avoids generic
factory incompatibilities.

## 10.3 UXML hierarchy

Recommended `DialogueView.uxml`:

``` xml
<ui:UXML xmlns:ui="UnityEngine.UIElements">
    <ui:VisualElement name="dialogue-root" class="dialogue-root">
        <ui:VisualElement name="dialogue-panel" class="dialogue-panel">
            <ui:VisualElement name="speaker-region" class="speaker-region">
                <ui:VisualElement name="speaker-portrait" class="speaker-portrait" />
                <ui:VisualElement class="speaker-info">
                    <ui:Label name="speaker-name" class="speaker-name" />
                    <ui:Label name="speaker-subtitle" class="speaker-subtitle" />
                </ui:VisualElement>
            </ui:VisualElement>

            <ui:VisualElement name="line-region" class="line-region">
                <ui:Label name="dialogue-text" class="dialogue-text" />
                <ui:Button name="continue-button" class="continue-button">
                    Continue
                </ui:Button>
            </ui:VisualElement>

            <ui:VisualElement name="choice-region" class="choice-region">
                <ui:ScrollView name="choice-scroll" class="choice-scroll">
                    <ui:VisualElement name="choice-list" class="choice-list" />
                </ui:ScrollView>
            </ui:VisualElement>

            <ui:VisualElement name="history-region" class="history-region">
                <ui:ScrollView name="history-scroll" />
            </ui:VisualElement>

            <ui:VisualElement name="controller-footer" class="controller-footer">
                <ui:VisualElement name="continue-glyph" class="input-glyph" />
                <ui:Label name="continue-hint" class="input-hint" />
                <ui:VisualElement name="cancel-glyph" class="input-glyph" />
                <ui:Label name="cancel-hint" class="input-hint" />
            </ui:VisualElement>
        </ui:VisualElement>
    </ui:VisualElement>
</ui:UXML>
```

This is a baseline hierarchy. Split it into smaller UXML files when the
view implementation is stable. Do not create a separate `UIDocument` for
every subview.

## 10.4 USS architecture

Recommended files:

``` text
USS/
  dialogue-tokens.uss
  dialogue-layout.uss
  dialogue-typography.uss
  dialogue-speaker.uss
  dialogue-choices.uss
  dialogue-history.uss
  dialogue-controller.uss
  dialogue-accessibility.uss
```

Use class names rather than deeply nested selectors. Prefer USS custom
properties only where supported by the chosen Unity version; otherwise
use shared theme assets or generated style configuration.

Example `dialogue-layout.uss`:

``` css
.dialogue-root {
    flex-grow: 1;
    justify-content: flex-end;
    align-items: center;
    padding-left: 4%;
    padding-right: 4%;
    padding-bottom: 4%;
}

.dialogue-panel {
    width: 100%;
    max-width: 1200px;
    padding: 20px;
    flex-direction: column;
    background-color: rgba(12, 16, 30, 0.94);
    border-top-width: 2px;
    border-top-color: rgb(91, 183, 225);
}

.speaker-region {
    flex-direction: row;
    align-items: center;
    margin-bottom: 12px;
}

.speaker-portrait {
    width: 88px;
    height: 88px;
    margin-right: 16px;
}

.speaker-info {
    flex-grow: 1;
    justify-content: center;
}

.speaker-name {
    -unity-font-style: bold;
    font-size: 22px;
    color: rgb(235, 241, 255);
}

.speaker-subtitle {
    font-size: 13px;
    color: rgb(155, 177, 207);
}

.dialogue-text {
    white-space: normal;
    font-size: 20px;
    color: rgb(230, 237, 249);
    margin-bottom: 14px;
}

.choice-region {
    display: none;
    margin-top: 8px;
}

.choice-region.is-visible {
    display: flex;
}

.choice-list {
    flex-direction: column;
}

.dialogue-choice {
    min-height: 48px;
    margin-top: 4px;
    margin-bottom: 4px;
    padding: 10px 14px;
    color: rgb(230, 237, 249);
    background-color: rgba(42, 57, 82, 0.9);
    border-left-width: 2px;
    border-left-color: rgba(91, 183, 225, 0.8);
}

.dialogue-choice:focus {
    background-color: rgb(54, 79, 111);
    border-left-width: 4px;
    border-left-color: rgb(91, 211, 230);
}

.controller-footer {
    flex-direction: row;
    align-items: center;
    justify-content: flex-end;
    margin-top: 12px;
}

.input-glyph {
    width: 24px;
    height: 24px;
    margin-left: 12px;
    margin-right: 6px;
}
```

Validate USS properties against Unity's supported UI Toolkit USS subset.
Do not assume browser CSS features are available. In particular, do not
use CSS Grid, arbitrary web selectors, browser layout APIs, or
unsupported properties.

## 10.5 View model update policy

The view model should publish changes only when values actually change.

Use a small explicit observable implementation or Unity's supported
runtime binding interfaces. Do not assume a view model needs to
implement every binding interface. For a modest dialogue UI, direct
presenter-to-view updates can be simpler and faster than a complex
binding layer.

Suggested model:

``` csharp
public sealed class DialogueViewModel
{
    public string SpeakerName { get; private set; }
    public string SpeakerSubtitle { get; private set; }
    public string DialogueText { get; private set; }
    public bool IsChoiceVisible { get; private set; }
    public bool IsContinueVisible { get; private set; }

    public event Action Changed;

    public void SetLine(DialogueLinePresentation line);
    public void SetChoices(DialogueChoiceSet choices);
    public void SetContinueVisible(bool visible);
    public void Clear();
}
```

If implementing `INotifyBindablePropertyChanged` or
`IDataSourceViewHashProvider`, verify the exact Unity 6 interface
signatures in the installed editor. Keep that code isolated to the UI
Toolkit assembly.

## 10.6 Choice list lifecycle

-   Create choice row elements once where practical.
-   Rebind text and stable choice ID when a new choice set arrives.
-   Remove or hide excess rows when choice count shrinks.
-   Keep a stable selected choice ID when refreshing the same set.
-   Focus the first enabled choice when opening a new set.
-   Ignore submit if there is no valid selected choice.
-   Return stable choice IDs rather than relying on visual element
    indices.
-   Do not recreate the entire dialogue panel for each line.

Use `ListView` only if profiling shows virtualization benefits for the
expected choice/history sizes. Most dialogue choice sets are small; a
reusable `VisualElement` container may be simpler.

## 10.7 Typewriter effect

The typewriter effect is presentation-only. The runtime considers a line
presented when the presenter reports the configured completion
semantics.

Support:

-   Reveal all text immediately.
-   Reveal characters over time.
-   First input completes the reveal.
-   Subsequent input advances.
-   Skip voice independently from text reveal.
-   Cancellation when line changes or dialogue closes.

Avoid allocating a new substring every character. Prefer a text reveal
mechanism supported by the chosen Unity version, or update a reusable
character buffer at a controlled cadence. Profile text updates because
UI text regeneration can be more expensive than the C# loop itself.

## 10.8 Input System integration

The input integration owns a dedicated action map, for example:

``` text
Dialogue
  Navigate        Value / Vector2
  Submit          Button
  Cancel          Button
  Continue        Button
  Skip            Button
  History         Button
```

Requirements:

-   Enable the dialogue map only while the dialogue interaction mode is
    active.
-   Disable or route conflicting gameplay actions through the game's
    input-mode service.
-   Support keyboard, mouse, and gamepad.
-   Update button glyphs on control-scheme changes.
-   Preserve UI focus through presentation refreshes.
-   Use UI Toolkit's supported Input System backend for the target Unity
    version.
-   Do not introduce a legacy EventSystem solely to make UI Toolkit
    navigation work.

The glyph provider is an interface. Project Rebirth can implement it
using its existing controller glyph/Sprite Library infrastructure.

------------------------------------------------------------------------

# 11. ECS integration contract

## 11.1 Boundary rules

The ECS assembly is optional and is the only assembly allowed to
reference `Unity.Entities`.

The dialogue runtime must not:

-   Store `Entity` in general-purpose serialized dialogue assets.
-   Store `EntityManager`, `World`, `SystemHandle`, or ECS system
    references in ScriptableObjects.
-   Access `EntityManager` from arbitrary async continuations.
-   Run UI Toolkit code inside ECS systems or jobs.
-   Schedule Burst jobs to interpret dialogue graph nodes.
-   Assume the default World is the correct World.

The integration must be World-aware and must define which World/session
owns each command.

## 11.2 Command model

A dialogue command is an immutable managed request with:

-   Command ID/type.
-   Correlation ID.
-   Session ID.
-   Payload.
-   Optional timeout.
-   Cancellation state.

Example domain commands:

-   `StartQuestCommand`
-   `CompleteQuestCommand`
-   `GiveItemCommand`
-   `RemoveItemCommand`
-   `SetWorldFlagCommand`
-   `TriggerGameplayEventCommand`
-   `RequestCinematicCommand`

Do not serialize arbitrary delegates as commands.

## 11.3 ECS bridge interfaces

Runtime-facing interfaces live in `Dreamers.Dialogue.Runtime`:

``` csharp
public interface IDialogueCommandDispatcher
{
    Awaitable<DialogueCommandResult> DispatchAsync(
        DialogueCommand command,
        CancellationToken cancellationToken);
}

public interface IDialogueGameQueries
{
    bool IsQuestComplete(int questId);
    bool HasItem(int itemId, int amount);
    bool TryGetRelationship(int characterId, out int value);
}
```

Game-specific query interfaces may be more strongly typed. The reusable
runtime should not hardcode Project Rebirth quest or inventory IDs.

The Entities assembly implements adapters:

``` csharp
public interface IDialogueEcsCommandQueue
{
    bool TryEnqueue(DialogueEcsCommand command);
}

public interface IDialogueEcsResultSource
{
    event Action<DialogueEcsCommandResult> ResultReceived;
}
```

The queue can be a managed concurrent-safe queue if producers may be on
multiple threads, or a main-thread queue if all producers are guaranteed
to be on the main thread. Choose one policy and enforce it. Do not add
concurrent collections without a threading requirement.

## 11.4 ECS data

Use unmanaged components for ECS-owned command/result transport where
practical.

Illustrative command envelope:

``` csharp
public struct DialogueCommandRequest : IComponentData
{
    public ulong CorrelationId;
    public ulong SessionId;
    public int CommandType;
    public int PayloadIndex;
}
```

A dynamic buffer can hold command payload data when the payload is
blittable and bounded by a documented format. For complex managed
payloads, keep the managed request in a bridge-owned lookup keyed by
correlation ID and put only the correlation ID/type into ECS.

Illustrative result:

``` csharp
public struct DialogueCommandResultComponent : IComponentData
{
    public ulong CorrelationId;
    public byte Status;
    public int ResultCode;
}
```

The exact component/buffer layout must be validated against the Entities
version installed by the consuming project. Do not place `string`,
managed interfaces, `VisualElement`, or arbitrary managed objects in
`IComponentData`.

## 11.5 Processing boundary

A dedicated system processes queued requests at a defined update point:

``` text
Dialogue request enqueued on main thread
       |
       v
DialogueCommandIngestionSystem
       |
       v
Game-specific command processing system
       |
       v
DialogueCommandResultSystem
       |
       v
Managed bridge polls/drains results at safe boundary
       |
       v
Awaitable completion source resolved on Unity main thread
```

Prefer a project-specific system group or an explicitly documented
ordering relative to the gameplay systems being modified. Do not assume
`SimulationSystemGroup` ordering is sufficient for every command.

Async continuations that touch Unity objects must resume on the Unity
main thread. If a completion source can be completed from a worker
thread, marshal completion to the main thread before invoking Unity APIs
or presenter callbacks.

## 11.6 Query consistency

Dialogue conditions should read a known snapshot or use a query adapter
that executes on the main thread at a safe point.

For example, a `HasItemCondition` should query an
`IInventoryDialogueQuery` adapter. That adapter reads the authoritative
inventory representation. It must not duplicate inventory state in
dialogue variables.

If a query needs a structural ECS operation or asynchronous result,
resolve it before condition evaluation and cache the result for the
branch decision.

## 11.7 Multiplayer

-   Dialogue sessions are local presentation/session state unless
    explicitly designed as synchronized gameplay.
-   A local UI interaction must not pause a shared simulation.
-   Commands that affect authoritative multiplayer state must be
    validated by the server/authority layer.
-   Session IDs and correlation IDs must be unique within the bridge's
    lifetime.
-   Do not treat a client-selected dialogue option as trusted
    authorization for a gameplay reward.
-   The bridge must handle world teardown and pending command
    cancellation.

------------------------------------------------------------------------

# 12. Persistence, graph versioning, and localization

## 12.1 Save data

``` csharp
[Serializable]
public sealed class DialogueSaveData
{
    public int SchemaVersion;
    public string GraphGuid;
    public int GraphVersion;
    public int CurrentNodeId;
    public string SessionId;
    public List<DialogueVariableSaveEntry> Variables;
    public List<DialogueExecutionFrameSaveData> ExecutionStack;
}
```

This is illustrative. Use a stable serializer and explicit version
migrations. Do not serialize live cancellation tokens, delegates,
Awaitables, UI references, or runtime service instances.

Persist only at safe checkpoints, such as after a node has completed and
before the next node begins. If mid-action save is required, each
resumable action must explicitly define how to capture and restore its
state.

## 12.2 Graph versioning

Every graph has:

-   Stable graph GUID.
-   Schema version.
-   Content version.
-   Stable node IDs.
-   Optional migration map from removed node IDs to replacement node
    IDs.

On resume:

1.  Resolve graph by GUID.
2.  Compare schema/content version.
3.  Apply registered migrations.
4.  Resolve current node ID.
5.  Validate variable schema.
6.  Rebuild execution stack.
7.  Resume only if all required state is valid.

If a node no longer exists, return a structured resume error and let the
game choose fallback behavior. Do not silently jump to the graph start.

## 12.3 Localization

Core dialogue data stores localization keys or authored fallback text.
The Localization integration resolves keys.

Requirements:

-   No hard dependency from core runtime on `com.unity.localization`.
-   Resolve localized strings before presentation.
-   Support asynchronous table loading.
-   Cancel stale loads when a session changes.
-   Keep speaker IDs separate from localized speaker display names.
-   Keep voice asset references separate from text keys.
-   Provide editor validation for missing keys.

## 12.4 Addressables and voice

The Addressables adapter may load portraits, voice clips, and cinematic
assets asynchronously. It must release handles when no longer owned by
the session/presenter.

Voice playback is abstracted behind an audio port. FMOD or another audio
middleware adapter belongs in a separate integration package, not the
core runtime.

------------------------------------------------------------------------

# 13. Error handling and diagnostics

Use structured error codes. Examples:

-   `GraphNotCompiled`
-   `GraphInvalid`
-   `NodeNotFound`
-   `UnknownNodeType`
-   `UnknownActionType`
-   `ConditionEvaluationFailed`
-   `PresentationUnavailable`
-   `InvalidChoiceResponse`
-   `CommandDispatchFailed`
-   `CommandTimedOut`
-   `ResumeVersionMismatch`
-   `LocalizationKeyMissing`
-   `SessionCancelled`

Rules:

-   Expected cancellation is not an error.
-   Invalid authored graph content should be caught by editor/build
    validation.
-   Runtime errors must include graph ID, node ID, session ID, and
    action/condition type where available.
-   Do not swallow exceptions in action execution.
-   Convert unexpected exceptions into a failed `DialogueResult` after
    logging diagnostics.
-   Avoid logging every successful node transition in production.
-   Provide a development trace mode with a bounded buffer.

------------------------------------------------------------------------

# 14. Fluid Dialogue migration strategy

## 14.1 Migration goals

-   Preserve existing authored conversations where possible.
-   Do not modify source assets destructively.
-   Keep the upstream license and attribution.
-   Make migration repeatable and reportable.
-   Support a compatibility period where old assets can still be opened.
-   Never silently drop unknown node types, action payloads, conditions,
    or variable values.

## 14.2 Migration stages

### Stage A: Freeze and inventory

1.  Pin the upstream commit.
2.  Copy the upstream project/package into a dedicated branch.
3.  Capture a clean baseline build and tests.
4.  Inventory every graph asset and node/action/condition type.
5.  Export a machine-readable migration report.
6.  Duplicate representative graph assets into migration fixtures.

### Stage B: Introduce stable IDs and schema metadata

1.  Add graph GUID/schema version metadata if missing.
2.  Add stable node IDs if missing.
3.  Generate IDs deterministically once for existing assets and
    serialize them.
4.  Detect duplicate IDs.
5.  Preserve old serialized fields during the compatibility window.

Do not regenerate IDs on every import or compilation.

### Stage C: Build an adapter layer

Create adapters that read legacy Fluid Dialogue assets and produce the
new authored model or compiled representation.

Recommended classes:

-   `FluidDialogueGraphAdapter`
-   `FluidDialogueNodeAdapterRegistry`
-   `FluidDialogueActionAdapterRegistry`
-   `FluidDialogueConditionAdapterRegistry`
-   `FluidDialogueVariableAdapter`
-   `FluidDialogueSaveDataAdapter`

Adapters must be editor-only if they reference legacy editor APIs.
Runtime compatibility adapters may remain only if old serialized content
must be loaded in player builds.

### Stage D: Convert and validate

For each asset:

1.  Read the legacy graph.
2.  Map graph metadata.
3.  Map node types and stable IDs.
4.  Map connections.
5.  Map action/condition types and payloads.
6.  Map variable definitions and defaults.
7.  Map nested graph references.
8.  Compile the new graph.
9.  Compare node/edge counts and semantic checks.
10. Write a conversion report.
11. Save the new asset as a separate asset.
12. Preserve the original asset until acceptance tests pass.

### Stage E: Compatibility and deprecation

-   Mark legacy APIs obsolete only after the adapter is available.
-   Provide clear migration diagnostics.
-   Do not remove legacy serialized fields until all project assets have
    migrated and a backup is confirmed.
-   Keep a rollback path for at least one release cycle.

## 14.3 Migration mapping template

  ---------------------------------------------------------------------------
  Fluid Dialogue concept  Dreamers Dialogue target    Migration rule
  ----------------------- --------------------------- -----------------------
  Dialogue graph          `DialogueGraphAsset`        Preserve GUID or assign
                                                      once

  Dialogue node           `DialogueNodeAsset`         Preserve stable
                                                      identity

  Node connection         `DialogueConnectionAsset`   Preserve source/target
                                                      order

  Dialogue line           Line payload                Preserve text/speaker
                                                      metadata

  Choice hub              Choice node payload         Preserve choice order
                                                      and conditions

  Custom action           Registered action ID +      Require explicit
                          payload                     adapter

  Custom condition        Registered condition ID +   Require explicit
                          payload                     adapter

  Local/global database   Scoped variable store       Convert types and scope

  Resume state            `DialogueSaveData`          Versioned conversion

  Nested graph            Execution frame             Preserve hierarchy and
                                                      return path
  ---------------------------------------------------------------------------

## 14.4 Unknown extension handling

If a custom action or condition has no adapter:

-   Mark the asset as failed migration.
-   Include the missing CLR type and asset path in the report.
-   Preserve the source asset.
-   Do not substitute a no-op action.
-   Allow a developer to register an adapter and rerun migration.

## 14.5 Migration acceptance criteria

-   All known node types have an explicit mapping.
-   All custom actions and conditions are mapped or reported as
    blockers.
-   No connection is silently lost.
-   All variable values preserve type and scope.
-   Nested graphs resume at the equivalent point.
-   Converted graphs compile.
-   Golden-path test conversations produce equivalent choices and state
    changes.
-   Original assets remain intact until migration sign-off.

------------------------------------------------------------------------

# 15. Editor tooling and graph validation

Keep the current graph editor during the first runtime migration. Add a
compiler/validator service that can be invoked from:

-   Graph inspector.
-   Graph editor toolbar.
-   Asset postprocessor or explicit validation command.
-   Build preprocessor.
-   Automated tests.

Validation checks:

1.  Missing entry node.
2.  Duplicate graph/node IDs.
3.  Dangling connections.
4.  Invalid node payload.
5.  Unknown node type.
6.  Unknown action/condition registration.
7.  Unreachable nodes.
8.  Unintended terminal nodes.
9.  Invalid choice edge count.
10. Invalid condition references.
11. Variable missing/type mismatch.
12. Missing localization key.
13. Missing portrait/voice reference.
14. Nested graph cycle policy.
15. Unsupported save/resume point.
16. Graph too large or beyond configured limits.

Warnings and errors must be distinct. Some intentional loops are valid;
the validator should support explicit loop annotations or graph policy
rather than treating every cycle as invalid.

------------------------------------------------------------------------

# 16. Implementation plan and dependency order

Implementation should be tracked as milestones. Do not start the UI
Toolkit polish before the runtime presentation contract is stable.

## Milestone 0 --- Repository audit and baseline

Tasks:

-   [ ] Clone/pin Fluid Dialogue source commit.
-   [ ] Record license and notices.
-   [ ] Inventory manifests and asmdefs.
-   [ ] Map serialized graph/node/action/condition types.
-   [ ] Record existing public APIs.
-   [ ] Build upstream project in the selected Unity 6 editor.
-   [ ] Run existing tests.
-   [ ] Create representative graph fixtures.
-   [ ] Profile baseline execution and allocations.
-   [ ] Publish `Upstream_Audit.md`.

Exit criteria: reproducible baseline and complete serialized-type
inventory.

## Milestone 1 --- Package and assembly foundation

Tasks:

-   [ ] Create UPM package structure.
-   [ ] Add package manifest and documentation.
-   [ ] Create core runtime asmdef.
-   [ ] Create editor asmdef.
-   [ ] Create test asmdefs.
-   [ ] Isolate optional integration asmdefs.
-   [ ] Confirm core compiles with optional packages absent.
-   [ ] Add CI compile/test job.

Exit criteria: clean package import, no circular references, optional
dependencies isolated.

## Milestone 2 --- Graph identity and compilation

Tasks:

-   [ ] Define graph/node/type IDs.
-   [ ] Add schema/content version metadata.
-   [ ] Implement authored graph model adapters.
-   [ ] Implement compiler.
-   [ ] Implement compiled node/connection arrays.
-   [ ] Implement stable ID lookup.
-   [ ] Implement compilation diagnostics.
-   [ ] Add graph validation tests.
-   [ ] Add deterministic compilation tests.

Exit criteria: same authored graph compiles deterministically and all
node/edge references resolve.

## Milestone 3 --- Runtime session and state machine

Tasks:

-   [ ] Implement `DialogueRunner`.
-   [ ] Implement `DialogueSession`.
-   [ ] Implement `DialogueContext`.
-   [ ] Implement `DialogueStateMachine`.
-   [ ] Implement node executor registry.
-   [ ] Implement action and condition registries.
-   [ ] Implement cancellation and session generation.
-   [ ] Implement result/diagnostic types.
-   [ ] Port entry, line, choice, branch, action, and terminal nodes.
-   [ ] Add nested graph execution if required by existing content.
-   [ ] Add runtime unit tests.

Exit criteria: complete conversation executes without UI or scene
dependencies.

## Milestone 4 --- Presentation and async contracts

Tasks:

-   [ ] Define `IDialoguePresentation`.
-   [ ] Define line and choice DTOs.
-   [ ] Define continue/cancel behavior.
-   [ ] Implement fake/test presenter.
-   [ ] Implement async action lifecycle.
-   [ ] Add cancellation tests for pending presentation/action.
-   [ ] Add stale-session callback protection.

Exit criteria: runtime can execute a complete conversation against a
fake presenter.

## Milestone 5 --- UI Toolkit presentation

Tasks:

-   [ ] Create UI Toolkit asmdef.
-   [ ] Create `DialogueView` composition root.
-   [ ] Create UXML hierarchy.
-   [ ] Create modular USS files.
-   [ ] Implement speaker and line presentation.
-   [ ] Implement choice rendering and focus.
-   [ ] Implement reusable choice elements.
-   [ ] Implement typewriter effect.
-   [ ] Implement history view.
-   [ ] Implement continue/cancel controls.
-   [ ] Add accessibility/focus tests.
-   [ ] Add UI Toolkit Play Mode tests.

Exit criteria: a complete branching conversation can be played entirely
through UI Toolkit.

## Milestone 6 --- Input System adapter

Tasks:

-   [ ] Define dialogue input action map.
-   [ ] Implement keyboard/mouse/gamepad handling.
-   [ ] Implement UI Toolkit input backend configuration.
-   [ ] Implement control-scheme detection.
-   [ ] Implement glyph provider interface.
-   [ ] Integrate Project Rebirth glyph provider.
-   [ ] Test gameplay/dialogue action-map switching.
-   [ ] Test focus restoration.

Exit criteria: all dialogue interactions work with keyboard and
controller, with no accidental gameplay input leakage.

## Milestone 7 --- Variables, commands, and ECS bridge

Tasks:

-   [ ] Implement typed variable definitions/store.
-   [ ] Implement scope semantics.
-   [ ] Implement command DTOs and result types.
-   [ ] Implement query interfaces.
-   [ ] Implement ECS command queue.
-   [ ] Implement ECS ingestion/result systems.
-   [ ] Define system ordering.
-   [ ] Implement World teardown handling.
-   [ ] Implement correlation IDs and timeouts.
-   [ ] Add ECS integration tests.
-   [ ] Add sample quest/inventory adapters.

Exit criteria: dialogue can query gameplay state and dispatch an
authoritative gameplay command without direct ECS references in core.

## Milestone 8 --- Persistence, localization, and content loading

Tasks:

-   [ ] Implement save schema.
-   [ ] Implement graph version validation.
-   [ ] Implement node ID resume.
-   [ ] Implement variable serialization.
-   [ ] Implement nested execution stack persistence.
-   [ ] Implement migration hooks.
-   [ ] Add Localization adapter.
-   [ ] Add Addressables adapter.
-   [ ] Add voice/audio port.
-   [ ] Test scene unload and content handle release.

Exit criteria: a conversation can save at a safe checkpoint, reload, and
resume deterministically.

## Milestone 9 --- Fluid Dialogue migration

Tasks:

-   [ ] Implement legacy graph reader.
-   [ ] Implement node adapter registry.
-   [ ] Implement action/condition adapters.
-   [ ] Implement variable conversion.
-   [ ] Implement nested graph conversion.
-   [ ] Implement migration report.
-   [ ] Implement batch migration tool.
-   [ ] Convert sample and project graphs.
-   [ ] Compare old/new golden-path execution.
-   [ ] Add rollback documentation.

Exit criteria: all required production graphs migrate or have documented
blockers with preserved originals.

## Milestone 10 --- Optimization and release

Tasks:

-   [ ] Profile graph compilation.
-   [ ] Profile branch evaluation.
-   [ ] Profile choice refresh.
-   [ ] Profile text reveal.
-   [ ] Profile memory over repeated sessions.
-   [ ] Remove avoidable allocations.
-   [ ] Validate package dependencies.
-   [ ] Validate clean project import.
-   [ ] Add samples and API documentation.
-   [ ] Publish changelog and migration guide.

Exit criteria: acceptance criteria and performance budgets pass on
target hardware.

------------------------------------------------------------------------

# 17. Testing strategy

## 17.1 Unit tests

Core tests should not require a scene or UI.

Test:

-   Graph compilation and deterministic output.
-   Stable node ID lookup.
-   Invalid graph diagnostics.
-   Entry node resolution.
-   Branch condition evaluation.
-   Choice validation.
-   Action order.
-   State transition legality.
-   Cancellation propagation.
-   Session replacement.
-   Nested graph return.
-   Variable scopes and type mismatch.
-   Save/load round trip.
-   Graph version migration.

## 17.2 Integration tests

Test:

-   Runtime with fake presentation.
-   Runtime with UI Toolkit presenter.
-   Input System map switching.
-   Controller focus/navigation.
-   ECS command enqueue/result completion.
-   ECS World destruction with pending commands.
-   Localization load cancellation.
-   Addressables release.
-   Scene unload while dialogue is active.

## 17.3 Golden-path tests

Create canonical conversations:

1.  Single line then end.
2.  Multiple lines with continue.
3.  Two-choice branch.
4.  Condition-gated choice.
5.  Action before line.
6.  Action after choice.
7.  Nested conversation.
8.  Cancel during line presentation.
9.  Cancel during asynchronous action.
10. Save/resume at node boundary.
11. Unknown action type.
12. Missing localization key.

Each golden-path test asserts emitted presentation messages, selected
edges, commands dispatched, variable state, and final result.

------------------------------------------------------------------------

# 18. Performance budgets and profiling

The following are initial targets, not claims about current performance.
Establish baseline measurements on target hardware and adjust budgets
using evidence.

## 18.1 Runtime targets

  -----------------------------------------------------------------------
  Metric                              Initial target
  ----------------------------------- -----------------------------------
  Idle runtime work                   No per-frame dialogue polling when
                                      awaiting input

  Idle managed allocations            0 B/frame attributable to dialogue
                                      runtime

  Graph traversal                     No LINQ or repeated linear node
                                      searches

  Node lookup                         O(1) average via prebuilt stable-ID
                                      index

  Condition evaluation                No allocations in built-in
                                      conditions

  Choice refresh                      Reuse existing visual elements
                                      where practical

  Session teardown                    All pending operations cancelled
                                      and references released

  Core package                        No uGUI, Input System, Entities,
                                      Localization, or Addressables
                                      dependency

  Async lifecycle                     No unobserved exceptions or
                                      orphaned operations
  -----------------------------------------------------------------------

A one-time allocation when starting a session or creating a presentation
view may be acceptable. Measure steady-state separately from
initialization.

## 18.2 Benchmark graphs

Use deterministic generated fixtures:

  Fixture          Nodes   Connections Purpose
  -------------- ------- ------------- ---------------------------------
  Small               50            70 Typical short conversation
  Medium             500           750 Quest conversation
  Large            5,000         7,500 Stress/validation
  Branch-heavy     1,000         3,000 Condition and choice evaluation
  Deep             1,000           999 Long sequential route

Measure:

-   Compilation time.
-   Compiled graph memory.
-   Node ID lookup time.
-   Average node transition time.
-   Branch evaluation time.
-   Choice generation time.
-   Save serialization time.
-   Resume time.
-   Managed allocations per session.
-   Peak memory with many repeated sessions.

Do not set a universal millisecond target until the target CPU and Unity
version are fixed. Record median, 95th percentile, and worst-case
results.

## 18.3 Profiling procedure

1.  Build a standalone development player.
2.  Warm up the runtime and caches.
3.  Run each benchmark multiple times.
4.  Record CPU Profiler markers around compile, node execution,
    condition evaluation, presentation update, and command dispatch.
5.  Use Memory Profiler snapshots before and after repeated start/stop
    loops.
6.  Use UI Toolkit Debugger and Frame Debugger for layout, repaint, and
    draw-call inspection.
7.  Compare Mono and IL2CPP where relevant.
8.  Record Unity version, platform, CPU, build configuration, and
    package versions with every result.

Suggested profiler markers:

``` csharp
using Unity.Profiling;

static readonly ProfilerMarker CompileMarker =
    new("Dreamers.Dialogue.Compile");

static readonly ProfilerMarker ExecuteNodeMarker =
    new("Dreamers.Dialogue.ExecuteNode");

static readonly ProfilerMarker EvaluateConditionsMarker =
    new("Dreamers.Dialogue.EvaluateConditions");
```

If using `Unity.Profiling` in runtime, confirm the required
module/reference is available in the selected Unity version. Keep
markers around meaningful scopes rather than every trivial method.

## 18.4 Performance acceptance

-   No dialogue runtime `Update` loop performs work while waiting for
    input.
-   No repeated graph search occurs during normal node advancement.
-   Built-in condition evaluation allocates no managed memory in steady
    state.
-   No unbounded event subscriptions or retained view references after
    close.
-   Repeated start/stop cycles return memory to a stable plateau.
-   Choice updates do not rebuild the entire root visual tree.
-   No per-character substring allocation in the typewriter
    implementation.
-   Performance regression tests compare against a checked-in baseline
    with tolerances.

------------------------------------------------------------------------

# 19. Definition of done / release acceptance

A release candidate is acceptable when all of the following are true.

## Runtime

-   [ ] A compiled graph executes without a scene or UI dependency.
-   [ ] State transitions are validated.
-   [ ] Built-in actions and conditions are registered without runtime
    reflection.
-   [ ] Cancellation works for every async wait point.
-   [ ] Stale async continuations cannot update a replacement session.
-   [ ] Errors include graph/node/session context.

## UI Toolkit

-   [ ] No uGUI Canvas is required.
-   [ ] Dialogue, choices, history, and prompts render through UI
    Toolkit.
-   [ ] Keyboard, mouse, and controller navigation work.
-   [ ] Choice focus remains valid after updates.
-   [ ] Glyphs update when control scheme changes.
-   [ ] UI subscriptions and async work are cleaned up on
    disable/destroy.

## ECS

-   [ ] Core runtime builds without Entities installed.
-   [ ] ECS bridge can target an explicitly selected World.
-   [ ] Commands are processed at a documented system boundary.
-   [ ] Results correlate to the originating request.
-   [ ] World teardown resolves or cancels pending requests.
-   [ ] No managed UI objects or arbitrary references enter ECS
    components.

## Migration

-   [ ] Upstream source commit and license are recorded.
-   [ ] Original assets are preserved.
-   [ ] All known node types have mappings or explicit blockers.
-   [ ] Unknown extensions are never silently discarded.
-   [ ] Converted graphs compile and pass golden-path tests.
-   [ ] Save/resume behavior is verified.

## Packaging

-   [ ] Core package imports into a clean Unity 6 project.
-   [ ] Optional integrations can be excluded.
-   [ ] Assembly references are acyclic.
-   [ ] Samples compile.
-   [ ] Documentation includes extension and migration examples.
-   [ ] Package manifest dependencies match actual assembly references.

------------------------------------------------------------------------

# 20. Risks and mitigation

  -----------------------------------------------------------------------
  Risk                                Mitigation
  ----------------------------------- -----------------------------------
  Existing assets rely on             Audit and fixture tests before
  undocumented serialized behavior    changing types

  Legacy custom actions cannot be     Explicit adapter registry and
  mapped automatically                blocker report

  Unity Awaitable lifecycle misuse    Single-await rule, cancellation
                                      tests, session ownership

  UI Toolkit API differences across   Pin tested editor baseline and
  Unity 6 releases                    isolate binding APIs

  ECS bridge completion on wrong      Main-thread completion boundary and
  thread                              thread assertions

  Graph version mismatch on saved     Stable IDs, schema versioning,
  games                               migration registry

  Excessive architecture before       Deliver vertical slice after
  shipping value                      runtime and UI contracts

  Optional package dependencies leak  Separate asmdefs and clean-project
  into core                           CI

  UI rebuilds create GC/layout spikes Reusable elements and
                                      profiler-backed updates

  Upstream license/attribution        Preserve license and notices in
  overlooked                          package
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 21. Recommended first vertical slice

The first playable milestone should be a small end-to-end conversation,
not a full editor rewrite.

Scenario:

1.  Player interacts with an NPC.
2.  Game starts a compiled dialogue graph.
3.  UI Toolkit displays the NPC portrait, name, and line.
4.  Player advances using keyboard or controller.
5.  Runtime presents two choices.
6.  One choice is visible only if an ECS-backed query is true.
7.  Player selects a choice.
8.  Dialogue dispatches a typed gameplay command.
9.  Runtime displays the response line.
10. Conversation completes and releases all UI/input/session resources.

The vertical slice proves the core architecture, presentation contract,
input handling, and ECS boundary together.

------------------------------------------------------------------------

# 22. Project Rebirth integration profile

This section defines an example consumer integration. These types belong
in the Project Rebirth game assemblies, not in the reusable core
package.

Potential adapters:

``` text
ProjectRebirth/
  Dialogue/
    ProjectRebirthDialogueBootstrap.cs
    ProjectRebirthDialogueQueries.cs
    ProjectRebirthDialogueCommands.cs
    ProjectRebirthDialogueGlyphProvider.cs
    ProjectRebirthDialogueInputMode.cs
    ProjectRebirthDialogueSaveAdapter.cs
```

Example query adapters:

-   `IQuestDialogueQuery`
-   `IInventoryDialogueQuery`
-   `ICharacterRelationshipQuery`
-   `IWorldStateDialogueQuery`

Example commands:

-   Start/advance quest.
-   Grant or remove item.
-   Change character relationship.
-   Trigger dialogue-related world event.
-   Request cinematic.
-   Set a narrative flag.

Dialogue must not directly modify `IComponentData` from UI callbacks.
The adapter sends a command to the gameplay layer, which validates and
applies the change.

For multiplayer, the command must be validated by the authoritative game
simulation. A dialogue choice is player input, not proof that a reward
or quest transition is authorized.

------------------------------------------------------------------------

# 23. Coding standards

-   Prefer small, focused classes with one responsibility.
-   Prefer `readonly struct` for small immutable runtime DTOs where it
    improves clarity.
-   Use stable IDs for graph, node, action, condition, choice, and
    variable identity.
-   Avoid string-based type lookup in the hot path; resolve IDs during
    compilation/registration.
-   Avoid reflection in runtime execution; editor tooling may use
    reflection for discovery if cached and validated.
-   Avoid LINQ in hot runtime paths.
-   Avoid static mutable state for active sessions.
-   Make event subscription/unsubscription symmetrical.
-   Use cancellation tokens for every externally awaited operation.
-   Document thread-affinity for every public callback.
-   Do not expose mutable internal arrays.
-   Keep UnityEngine object references out of compiled graph structures
    unless explicitly required by a content-loading adapter.
-   Add tests with every new node/action/condition type.
-   Add migration adapters before removing legacy serialization fields.

------------------------------------------------------------------------

# 24. Implementation decision log

  -----------------------------------------------------------------------
  Decision                Selected direction      Reason
  ----------------------- ----------------------- -----------------------
  Runtime architecture    Managed C#              Sequential, stateful,
                                                  async interaction
                                                  workload

  Graph execution         Compiled indexed        Predictable lookup and
                          representation          traversal

  Authoring format        ScriptableObjects       Designer workflow and
                                                  Unity serialization

  UI                      UI Toolkit              Native Unity 6 UI
                                                  presentation

  Async                   Unity Awaitable where   Unity-oriented async
                          supported               operations

  Cancellation            CancellationToken       Session and operation
                                                  lifetime

  ECS                     Optional bridge         Avoid hard coupling and
                                                  misuse of DOTS

  Commands                Typed command port      Explicit gameplay
                                                  boundary

  Conditions              Synchronous query       Deterministic branch
                          contracts               evaluation

  Persistence             Versioned stable IDs    Save compatibility

  Localization            Optional adapter        Keep core lightweight

  Addressables            Optional adapter        Avoid mandatory
                                                  asset-loading
                                                  dependency

  Editor                  Preserve initially      Reduce migration risk
  -----------------------------------------------------------------------

------------------------------------------------------------------------

# 25. Immediate next actions

Execute in this order:

1.  **Audit the checked-out Fluid Dialogue revision.** Do not begin
    destructive refactoring until serialized types, public APIs, and
    extension points are inventoried.
2.  **Create the new package and asmdefs.** Prove that the core compiles
    without optional integrations.
3.  **Implement stable graph/node IDs and the compiler.** This
    establishes the runtime data contract.
4.  **Implement session/state-machine execution against a fake
    presenter.** Prove the engine is UI-independent.
5.  **Implement the UI Toolkit presenter and a single complete
    conversation.**
6.  **Add the Input System adapter and controller glyph provider.**
7.  **Add typed gameplay commands and the optional Entities bridge.**
8.  **Add persistence and migration tooling.**
9.  **Profile and optimize using repeatable fixtures.**
10. **Migrate production graphs only after golden-path equivalence tests
    pass.**

The first code deliverable should be the upstream audit plus a compiling
package skeleton. The first functional deliverable should be the
UI-independent runtime vertical slice. The first game integration
deliverable should be the Project Rebirth ECS query/command adapter.

------------------------------------------------------------------------

# Appendix A --- Suggested package manifest

Initial package manifest; replace placeholder version/dependency values
with the versions verified in the target Unity project.

``` json
{
  "name": "com.dreamers.dialogue",
  "version": "0.1.0",
  "displayName": "Dreamers Dialogue System",
  "description": "A modular dialogue graph runtime with native UI Toolkit presentation and optional Unity Entities integration.",
  "unity": "6000.0",
  "author": {
    "name": "Dreamers Inc Studio"
  },
  "keywords": [
    "dialogue",
    "narrative",
    "ui-toolkit",
    "visual-novel",
    "entities"
  ]
}
```

Do not add `com.unity.entities`, Input System, Localization,
Addressables, or Timeline as mandatory dependencies here. Put
dependencies in the optional integration package manifests or document
the required package installation for those assemblies.

# Appendix B --- Initial folder creation checklist

``` text
[ ] Runtime/Core
[ ] Runtime/Graph
[ ] Runtime/Compilation
[ ] Runtime/Execution
[ ] Runtime/Variables
[ ] Runtime/Commands
[ ] Runtime/Events
[ ] Runtime/Persistence
[ ] Presentation/UIToolkit/Runtime
[ ] Presentation/UIToolkit/UXML
[ ] Presentation/UIToolkit/USS
[ ] Integrations/InputSystem
[ ] Integrations/Entities
[ ] Integrations/Localization
[ ] Integrations/Addressables
[ ] Integrations/Timeline
[ ] Editor/Graph
[ ] Editor/Validation
[ ] Editor/Migration
[ ] Tests/Runtime
[ ] Tests/Presentation
[ ] Tests/Integration
[ ] Tests/Performance
[ ] Samples~/BasicConversation
[ ] Documentation~
```

# Appendix C --- Required engineering artifacts

The repository should maintain these documents as implementation
evolves:

-   `Documentation/Upstream_Audit.md`
-   `Documentation/Architecture.md`
-   `Documentation/Runtime_API.md`
-   `Documentation/UI_Toolkit.md`
-   `Documentation/ECS_Integration.md`
-   `Documentation/Migration.md`
-   `Documentation/Performance.md`
-   `Documentation/Decisions/ADR-001-Managed-Runtime.md`
-   `Documentation/Decisions/ADR-002-Compiled-Graph.md`
-   `Documentation/Decisions/ADR-003-UI-Toolkit-Presentation.md`
-   `Documentation/Decisions/ADR-004-Optional-Entities-Bridge.md`

This document is the architecture baseline. Update it when
implementation evidence changes a decision, and record material changes
in the decision log rather than allowing the specification and code to
drift.
