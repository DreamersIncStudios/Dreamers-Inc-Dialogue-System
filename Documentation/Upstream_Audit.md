# Upstream Audit: Fluid Dialogue

## 1. Metadata
- **Upstream Repository URL:** https://github.com/ashblue/fluid-dialogue
- **Exact Commit SHA:** 6b48530bb195996f15bb2702bd0765aa6f676d7c
- **License:** MIT
- **Unity Editor Version:** Not explicitly defined in repo, but targets Unity 2019.1 (per package.json).

## 2. Package Manifests and Assemblies

### Assembly Definitions (.asmdef)
- `com.fluid.dialogue.asmdef` (Runtime)
- `com.fluid.dialogue.Editor.asmdef` (Editor)
- `com.fluid.dialogue.Editor.Tests.asmdef` (Editor Tests)

## 3. Serialized Types Inventory

### Graph Assets
- `DialogueGraph` (ScriptableObject, `IGraphData`)
  - `root` (`NodeRootData`)
  - `_nodes` (`List<NodeDataBase>`)

### Node Types (Authored)
- `NodeDataBase` (ScriptableObject, `INodeData`)
  - `_uniqueId` (string)
  - `rect` (Rect)
  - `nodeTitle` (string)
  - `children` (`List<NodeDataBase>`)
  - `conditions` (`List<ConditionDataBase>`)
  - `enterActions` (`List<ActionDataBase>`)
  - `exitActions` (`List<ActionDataBase>`)
- `NodeRootData` (inherits `NodeDataBase`)
- `NodeNestedDataBase<T>` (ScriptableObject, `IGetRuntime<T>`)
  - `_title` (string)
  - `_uniqueId` (string)
- `ActionDataBase` (inherits `NodeNestedDataBase<IAction>`)
- `ConditionDataBase` (inherits `NodeNestedDataBase<ICondition>`)
- `ChoiceData` (ScriptableObject, `IConnectionChildCollection`)
  - `text` (string)
  - `children` (`List<NodeDataBase>`)
  - `_uniqueId` (string)

### Variable and Database Types (Implicitly inferred)
- `IDatabaseInstance` (Used by `DialogueController`)

## 4. Public Runtime APIs

### `IDialogueController` (Interface)
- `IDatabaseInstance LocalDatabase { get; }`
- `void PlayChild(IGraphData graph)`

### `DialogueController` (Class)
- `IDatabaseInstance LocalDatabase { get; }`
- `IDialogueEvents Events { get; }`
- `IDialoguePlayback ActiveDialogue { get; }`
- `IGraphData RootGraph { get; }`
- `IReadOnlyList<string> ParentHierarchy { get; }`
- `void Play(IDialoguePlayback playback)`
- `void Play(IGraphData graph)`
- `void Play(IGraphData graph, IReadOnlyList<string> parentHierarchy, string nodeId)`
- `void PlayChild(IDialoguePlayback playback)`
- `void PlayChild(IGraphData graph)`
- `void Next()`
- `void Tick()`
- `void SelectChoice(int index)`
- `void Stop()`
- `bool CanPlay(IGraphData graph, List<string> parentHierarchy, string nodeId)`

## 5. Lifecycle and Events
- **DialogueEvents** contains:
  - `Speak`
  - `SpeakWithAudio`
  - `Choice`
  - `NodeEnter`
  - `Begin`
  - `End`

## 6. Notes on Implementation
- The system uses a `DialoguePlayback` runtime that is separate from the `DialogueGraph` (authoring data).
- Nested graphs are handled via a `ParentHierarchy` of IDs.
- Actions and conditions are instantiated via `GetRuntime` which returns a runtime implementation.
- `DialogueController` manages a stack of `IDialoguePlayback`.
