# Package foundation

## Current milestone

This package is the Milestone 1 package and assembly foundation only. It establishes a Unity Package Manager manifest, Unity 6 minimum editor declaration, documentation, runtime/editor/presentation assembly boundaries, optional integration assembly definitions, and import smoke tests. It does not yet contain a dialogue graph model, compiler, runner, UI implementation, or Fluid Dialogue migration adapter.

The upstream audit and reproducible baseline remain incomplete. The package's Unity version declaration is therefore a minimum target, not evidence that the upstream project or this product has been validated against every Unity 6 release. The import-test project and CI currently use Unity `6000.7.0f1`; the declared `6000.0` minimum has not yet been tested.

## Dependency direction

```text
Runtime
  ^
  +-- Editor (Editor-only)
  +-- UI Toolkit presentation
  +-- Input System integration (optional)
  +-- Entities integration (optional)
  +-- Localization integration (optional)
  +-- Addressables integration (optional)
  +-- Timeline integration (optional)
```

Runtime has no package or assembly references beyond Unity's engine assemblies. Optional integrations use Unity assembly-definition version defines and constraints so they are excluded when their dependency package is absent. Installing the core package does not install Input System, Entities, Localization, Addressables, or Timeline.

## Package verification

The repository-level `Tests/PackageImportProject` is a minimal Unity project that installs this package by local path and marks it testable. Its edit-mode tests verify that Runtime and UI Toolkit presentation assemblies can be loaded. The repository workflow also validates manifest and assembly-definition boundaries before invoking the Unity Test Framework.