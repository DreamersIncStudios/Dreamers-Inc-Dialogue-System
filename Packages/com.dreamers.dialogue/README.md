# Dreamers Dialogue

Dreamers Dialogue is a Unity Package Manager foundation for a managed dialogue system. This milestone establishes package metadata, assembly boundaries, documentation, and import smoke tests; graph authoring, compilation, execution, presentation behavior, and migration are not implemented yet.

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

See [`Documentation~/Architecture.md`](Documentation~/Architecture.md) for current scope and integration details. The isolated package import and edit-mode test project is at the repository root in `Tests/PackageImportProject`. The Unity CI job requires the repository's `UNITY_LICENSE` GitHub Actions secret.