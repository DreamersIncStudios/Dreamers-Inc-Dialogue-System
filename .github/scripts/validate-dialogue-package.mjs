import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const scriptDirectory = path.dirname(fileURLToPath(import.meta.url));
const repositoryRoot = path.resolve(scriptDirectory, '../..');
const packageRoot = path.join(repositoryRoot, 'Packages', 'com.dreamers.dialogue');

async function readJson(filePath) {
  return JSON.parse(await readFile(filePath, 'utf8'));
}

const packageManifest = await readJson(path.join(packageRoot, 'package.json'));
assert.equal(packageManifest.name, 'com.dreamers.dialogue');
assert.equal(packageManifest.unity, '6000.0');
assert.deepEqual(packageManifest.dependencies ?? {}, {}, 'Core package must not require optional packages');

const coreAssemblies = [
  {
    file: 'Runtime/Dreamers.Dialogue.Runtime.asmdef',
    name: 'Dreamers.Dialogue.Runtime',
    references: []
  },
  {
    file: 'Editor/Dreamers.Dialogue.Editor.asmdef',
    name: 'Dreamers.Dialogue.Editor',
    references: ['Dreamers.Dialogue.Runtime']
  },
  {
    file: 'Presentation/UIToolkit/Dreamers.Dialogue.Presentation.UIToolkit.asmdef',
    name: 'Dreamers.Dialogue.Presentation.UIToolkit',
    references: ['Dreamers.Dialogue.Runtime']
  }
];

for (const assembly of coreAssemblies) {
  const definition = await readJson(path.join(packageRoot, assembly.file));
  assert.equal(definition.name, assembly.name, `${assembly.file} assembly name`);
  assert.deepEqual(definition.references, assembly.references, `${assembly.file} references`);
}

const optionalIntegrations = [
  ['Integrations/InputSystem/Dreamers.Dialogue.InputSystem.asmdef', 'Dreamers.Dialogue.InputSystem', 'com.unity.inputsystem', 'Unity.InputSystem', 'DREAMERS_DIALOGUE_INPUT_SYSTEM'],
  ['Integrations/Entities/Dreamers.Dialogue.Entities.asmdef', 'Dreamers.Dialogue.Entities', 'com.unity.entities', 'Unity.Entities', 'DREAMERS_DIALOGUE_ENTITIES'],
  ['Integrations/Localization/Dreamers.Dialogue.Localization.asmdef', 'Dreamers.Dialogue.Localization', 'com.unity.localization', 'Unity.Localization', 'DREAMERS_DIALOGUE_LOCALIZATION'],
  ['Integrations/Addressables/Dreamers.Dialogue.Addressables.asmdef', 'Dreamers.Dialogue.Addressables', 'com.unity.addressables', 'Unity.Addressables', 'DREAMERS_DIALOGUE_ADDRESSABLES'],
  ['Integrations/Timeline/Dreamers.Dialogue.Timeline.asmdef', 'Dreamers.Dialogue.Timeline', 'com.unity.timeline', 'Unity.Timeline', 'DREAMERS_DIALOGUE_TIMELINE']
];

for (const [file, name, dependency, externalAssembly, defineSymbol] of optionalIntegrations) {
  const definition = await readJson(path.join(packageRoot, file));
  assert.equal(definition.name, name, `${file} assembly name`);
  assert.ok(definition.references.includes('Dreamers.Dialogue.Runtime'), `${file} must depend on Runtime`);
  assert.ok(definition.references.includes(externalAssembly), `${file} must reference ${externalAssembly}`);
  const versionDefine = definition.versionDefines.find(candidate => candidate.name === dependency);
  assert.ok(versionDefine, `${file} must define a symbol from ${dependency}`);
  assert.equal(versionDefine.define, defineSymbol, `${file} dependency symbol`);
  assert.ok(definition.defineConstraints.includes(defineSymbol), `${file} must be excluded when ${dependency} is absent`);
}

const testAssemblies = [
  {
    file: 'Tests/Runtime/Dreamers.Dialogue.Tests.asmdef',
    name: 'Dreamers.Dialogue.Tests',
    references: ['Dreamers.Dialogue.Runtime']
  },
  {
    file: 'Tests/Presentation/Dreamers.Dialogue.Presentation.Tests.asmdef',
    name: 'Dreamers.Dialogue.Presentation.Tests',
    references: ['Dreamers.Dialogue.Runtime', 'Dreamers.Dialogue.Presentation.UIToolkit']
  },
  {
    file: 'Tests/Integration/Dreamers.Dialogue.Entities.Tests.asmdef',
    name: 'Dreamers.Dialogue.Entities.Tests',
    references: ['Dreamers.Dialogue.Runtime', 'Dreamers.Dialogue.Entities', 'Unity.Entities'],
    dependency: 'com.unity.entities',
    defineSymbol: 'DREAMERS_DIALOGUE_ENTITIES'
  },
  {
    file: 'Tests/Performance/Dreamers.Dialogue.PerformanceTests.asmdef',
    name: 'Dreamers.Dialogue.PerformanceTests',
    references: ['Dreamers.Dialogue.Runtime', 'Unity.PerformanceTesting'],
    dependency: 'com.unity.test-framework.performance',
    defineSymbol: 'DREAMERS_DIALOGUE_PERFORMANCE_TESTS'
  }
];

for (const { file, name, references, dependency, defineSymbol } of testAssemblies) {
  const definition = await readJson(path.join(packageRoot, file));
  assert.equal(definition.name, name, `${file} assembly name`);
  assert.deepEqual(definition.references, references, `${file} references`);
  assert.deepEqual(definition.includePlatforms, ['Editor'], `${file} must only run in the Editor`);
  assert.equal(definition.autoReferenced, false, `${file} must not be auto-referenced`);
  assert.ok(definition.defineConstraints.includes('UNITY_INCLUDE_TESTS'), `${file} must be test-only`);
  assert.ok(definition.optionalUnityReferences.includes('TestAssemblies'), `${file} must reference Unity Test Framework`);
  if (dependency) {
    const versionDefine = definition.versionDefines.find(candidate => candidate.name === dependency);
    assert.ok(versionDefine, `${file} must define a symbol from ${dependency}`);
    assert.equal(versionDefine.define, defineSymbol, `${file} dependency symbol`);
    assert.ok(definition.defineConstraints.includes(defineSymbol), `${file} must be excluded when ${dependency} is absent`);
  }
}

const testProjectRoot = path.join(repositoryRoot, 'Tests', 'PackageImportProject');
const testProjectManifestPath = path.join(testProjectRoot, 'Packages', 'manifest.json');
const testProjectManifest = await readJson(testProjectManifestPath);
const localPackageDependency = testProjectManifest.dependencies['com.dreamers.dialogue'];
assert.ok(localPackageDependency.startsWith('file:'), 'Import project must use the local package');
assert.equal(
  path.resolve(path.dirname(testProjectManifestPath), localPackageDependency.slice('file:'.length)),
  packageRoot,
  'Import project local path must resolve to this package'
);
assert.ok(testProjectManifest.testables.includes('com.dreamers.dialogue'), 'Import project must enable package tests');
assert.equal(testProjectManifest.dependencies['com.unity.test-framework'], '1.9.0', 'Import project must pin Unity Test Framework');

const projectVersionText = await readFile(path.join(testProjectRoot, 'ProjectSettings', 'ProjectVersion.txt'), 'utf8');
const projectVersion = projectVersionText.match(/^m_EditorVersion:\s*(\S+)/m)?.[1];
assert.ok(projectVersion, 'Import project must declare an editor version');
const workflow = await readFile(path.join(repositoryRoot, '.github', 'workflows', 'package-validation.yml'), 'utf8');
assert.ok(workflow.includes(`unityVersion: ${projectVersion}`), 'CI editor version must match the import project');

console.log('Dreamers Dialogue package metadata and assembly boundaries are valid.');