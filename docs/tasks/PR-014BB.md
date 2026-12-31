# PR-014BB — Foundation

<!-- Controller spec SHA-256: 6fe6b679a1eb871cf55cf2c38c9f0457cea4a0d05e461bca51f95bbca461e6cf -->

## Scope

PR-014BB is a Foundation task in the `foundation` slot under `phase.contracts`. Writer is Sol 6.2. Follow GDD §§14.4, 14.9 and 14.12 (ARCH-01 and ARCH-08), Architecture §§1, 3, 9 and 10.1, and the assembly dependency contract in `docs/CONTRACTS.md` and ADR-0001.

Hosted run 52826567023 passed 583 of 584 tests for PR-014B. The Foundation gate reported an ambiguous precompiled reference because `com.unity.nuget.newtonsoft-json` ships `Newtonsoft.Json.dll` in both `Runtime` and `Runtime/AOT`. Unity imports these copies for mutually exclusive targets. Apply target-aware resolution generically, with no package or DLL name special case.

- Collect DLL compatibility in `PluginReferenceTargets.cs` using Unity Editor built-ins `AssetImporter.GetAtPath`, `PluginImporter.GetCompatibleWithEditor`, `PluginImporter.GetCompatibleWithPlatform` and `BuildTarget.Android`. Query project-relative Unity asset paths with forward slashes. Use `Assets/...` for project assets and `Packages/<name>/...` for packages, using `PackageInfo.name` and `resolvedPath` to map package files. Inspect both targets regardless of the active build target.
- For each precompiled DLL name, more than one candidate active for either target is ambiguous. Zero active for either target is missing. Exactly one active for Editor and one for Android resolves to one logical reference. For files without a `PluginImporter` or metadata, retain legacy counting and validation. A candidate with missing metadata must still cause rejection. Preserve duplicate GUID rejection, exact GUID lookup, diagnostics with source, field, original reference and reason, and consumer-specific external authorization. Keep all other graph and output checks.
- Reuse `FoundationChecks.cs` symbols `LiveContext`, `AddPackage`, `AddGuid`, `ResolveField` and `CheckGraph`, plus `FoundationGraphChecks.cs` symbols `Run`, `Fixture` and `RejectReference`. Use .NET BCL `System.IO.Path`, `File` and `Directory` for path and file operations, and collections and LINQ for grouping and counting. Reuse `JsonUtility.FromJson<AssemblyDefinition>` for existing asmdef parsing and UTF's bundled NUnit assertions through the existing `FoundationGateTests` bridge. Use approved APIs and existing helpers for generic operations.
- Internal test assembly references and their quotas belong in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `FoundationLayout.cs`. This slot has a quota of zero changes to live edges. If a new internal test edge is needed, report its consumer, target, PR-014BB as consuming row and required quota to the controller for a separate plan revision before editing policy or regenerating outputs.
- Limit changes to Editor test tooling and its new Unity script metadata. Exclude runtime behavior, build and import settings, package contents and locks, asmdefs, generated outputs and fingerprints, scenes, saves, cloud CI, and workflows.

## Dependencies

- PR-006EC — plan prerequisite for the live Foundation gate and shared test-reference policy.

## Allowed paths

- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`
- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs`
- `Assets/_Sandspire/Tests/Editor/PluginReferenceTargets.cs`
- `Assets/_Sandspire/Tests/Editor/PluginReferenceTargets.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Target discovery | The live gate reads compatibility for both targets from Unity importers at project-relative DLL paths, including packages. | `PluginReferenceTargets.cs` and full Foundation bridge result in GATE Unity EditMode | Editor DLL identity contract |
| Exclusive pair | `PlatformExclusivePair_ResolvesOnce` proves two exclusive copies yield one logical precompiled reference. | `FoundationGraphChecks.cs` via GATE Unity EditMode | Precompiled reference resolution |
| Editor overlap | `SharedEditorTarget_IsAmbiguous` rejects two Editor copies even with one Android copy. | `FoundationGraphChecks.cs` via GATE Unity EditMode | Ambiguous reference diagnostic |
| Android overlap | `SharedAndroidTarget_IsAmbiguous` rejects two Android copies even with one Editor copy. | `FoundationGraphChecks.cs` via GATE Unity EditMode | Ambiguous reference diagnostic |
| Missing target | `MissingAndroidTarget_IsMissing` rejects a pair with one Editor copy and no Android copy. | `FoundationGraphChecks.cs` via GATE Unity EditMode | Missing reference diagnostic |
| Missing metadata | `MissingPluginMetadata_IsRejected` proves missing metadata still blocks an otherwise resolvable reference. | `FoundationGraphChecks.cs` via GATE Unity EditMode | DLL metadata contract |
| Legacy fallback | `UnavailablePluginImporter_PreservesLegacyResolution` accepts a unique DLL with metadata and rejects duplicate names when importer data is unavailable. | `FoundationGraphChecks.cs` via GATE Unity EditMode | Legacy reference resolution |
| Gate preservation | Existing checks and tests pass. Candidate diff preserves live policy, generated bytes and GUIDs, and limits changes to reserved paths. | GATE fast checks, full Unity EditMode and candidate diff | Assembly graph, authorization and generated output contracts |

## Tests

- In `FoundationGraphChecks.cs`, run `PlatformExclusivePair_ResolvesOnce`, `SharedEditorTarget_IsAmbiguous`, `SharedAndroidTarget_IsAmbiguous`, `MissingAndroidTarget_IsMissing`, `MissingPluginMetadata_IsRejected` and `UnavailablePluginImporter_PreservesLegacyResolution` from the existing fixture runner through the shared gate path. Use self-contained fixtures with synthetic DLL identities, explicit target facts and fixture-owned authorization. Assert source, field, original reference and diagnostic reason for rejections. Exercise missing Editor coverage in addition to missing Android. Keep existing checks and tests active without skips or environment switches. Implement the named cases with exactly the spellings above per Lessons item 15.
- The writer runs applicable sandbox checks, including `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py`. Expect exit 0 and all configured checks to pass. Derive expected counts from the checks list.
- The controller owns GATE verification. Use the authorized hosted Unity EditMode route with the pinned Editor and equivalent test arguments `-batchmode -projectPath <candidate> -runTests -testPlatform EditMode -testResults <results.xml> -logFile <editor.log>`. Expect the full discovered suite to pass with zero failures or skips, including the Foundation bridge against installed packages. Retain the exact-candidate receipt, XML and Editor log under the hosted EditMode ADR.
- Architecture §10.1 limits automated coverage here to silent reference and metadata failures. Gameplay has no cases in scope. Require human visual acceptance and a screenshot or video for changes to appearance or feel. This Editor-only slice has no visual changes or Android playtest requirement.

## Limits

- Plan estimate is 30 code and 160 test changed lines including metadata. Count additions plus deletions. The 800-changed-line PR cap includes code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance.
- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | +38 -32 | budget 70
- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs` | +60 -30 | budget 90
- `Assets/_Sandspire/Tests/Editor/PluginReferenceTargets.cs` | +28 -0 | budget 28
- `Assets/_Sandspire/Tests/Editor/PluginReferenceTargets.cs.meta` | +2 -0 | budget 2
- Architecture §1 caps C# test files at 400 lines each, including `FoundationChecks.cs` and `FoundationGraphChecks.cs`, and the Unity adapter at 250 lines. Cap each function at 40 lines and four parameters. Apply the section's limits on types, fields, constructor dependencies, public methods, nesting, interfaces and cyclomatic and cognitive complexity.
- Use the Unity Editor pinned in `ProjectSettings/ProjectVersion.txt` (6000.6.10f1), built-in UE and Editor APIs, UTF 1.8.0 with its locked bundled NUnit dependency (2.1.0), and the Unity-provided .NET BCL within the Editor test assembly. Add or upgrade no dependency. Use the standard library and explicit contract checks when an audited generic library is unavailable and those checks suffice. If the pinned runtime and approved APIs cannot meet the contract, stop before editing and report the unmet capability and consuming runtime as `NEEDS_LIBRARY: <name or name@version> <unmet capability and consuming runtime>`.
- Add the Unity-generated companion metadata for the adapter and preserve existing GUIDs. There are zero migrations and zero tracked generated baseline changes. Report actual file counts, commands, results, test totals and duration, and any remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.
- Include Android build and device smoke evidence.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore both modified Foundation test sources from the task base and remove `PluginReferenceTargets.cs` with its `.meta` as a pair. Rerun `python tools/ci/run_all.py` and have the controller verify the restored baseline via GATE Unity EditMode. Record the restored gate's actual result, including any recurrence of the duplicate-DLL failure on a base containing the affected package.
