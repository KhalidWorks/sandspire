# PR-016AC — Editor

<!-- Controller spec SHA-256: 31fb5dcf7e9b53f5cf82f56d888accc9b6db04f94778ccf5e52dde65c296f028 -->

- Phase p0. Gate `phase.foundation`.
- Plan row — احفظ GUIDs واكتب C# المولد والملفات المصاحبة بثبات وتحقق من صفر فرق بعد تشغيلين واربط فحص الانحراف وحدّث `generated_baseline.json`. بعد PR-016AB
- Writer Sol 6.2. Estimates are 140 code lines and 65 test lines.

## Scope

Follow GDD §§4.1–4.2, 4.5, 14.2, 14.4, 14.6 and 14.9, Architecture §§1, 3, 5–6, 9 and 10.1, CONTRACTS §§1 and 3, ADR-0001, ADR-0007 and ADR-test-assembly-references. Complete the PR-016AB Editor write path and preserve its validated Balance input, ordinal ID ordering, generated Content assembly routing and typed runtime accessors. Keep existing script and folder GUIDs and metadata bytes. Let Unity import a new script and create its companion when absent, then retain that identity on subsequent generation. Emit stable UTF-8/LF bytes, leave identical files untouched, stage changed C# alongside the destination and clean up temporary files on failure. Validate input before publishing. Keep timestamps, machine paths and random values out of committed outputs.

Reuse `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs` (`Generate`, `GenerateAt`, `RenderBalance`, `WriteCatalog`), `FoundationGenerator.cs` (`ProjectRoot` and `Generate` for an authorized asmdef refresh) and `Assets/_Sandspire/Runtime/Content/ContentLoader.cs` (`ContentLoader.Load<T>` through `RenderBalance`). Pin generated C# and companion fingerprints with `tools/ci/check_generated.py` (`candidates`, `check_baseline`) and `tools/plan/read_plan.py` (`digest`), using the existing invocation in `tools/ci/run_all.py`. Use controller scratch regeneration to detect stale checked-in outputs even when their baseline fingerprints match.

Use Unity built-ins `Application.dataPath` via `ProjectRoot`, `MenuItem`, batch `-executeMethod`, `AssetDatabase.Refresh` and `AssetDatabase.AssetPathToGUID` for import and identity verification. Use Unity's .NET BCL `Path.Combine`, `File.ReadAllBytes`, `File.WriteAllBytes`, `File.Replace`, `File.Move`, `File.Delete`, `Encoding.UTF8` and `Enumerable.SequenceEqual` for staged writes and byte comparisons. Use UTF NUnit `Test` and `Assert.That`. For baseline maintenance and fixture checks use CPython 3.12 `json.load`, `json.dump`, `pathlib.Path`, `tempfile.TemporaryDirectory` and `unittest`. Reuse the existing CLI and Content parsing and validation boundaries. Use explicit Sandspire contract checks on stdlib-decoded data where needed.

Exclude balance, schema and version changes, runtime parsing or discovery, scenes, prefabs, save changes and migrations, package or toolchain changes, cloud CI and workflows. PR-016B owns the behavior manifest and PR-017A owns the versioned content manifest.

## Dependencies

- PR-016AB supplies the catalog entry point, generated C# and metadata, baseline entries and typed accessors.
- PR-006E through PR-006EC supply the active test-reference policy and assembly generation through PR-016AB. Any new direct test edge relies on this policy and requires controller coordination.

## Allowed paths

- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs`
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs.meta`
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs`
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`
- `tools/ci/generated_baseline.json`
- `tools/ci/test_fast_checks.py`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Repeatable publication | `GenerateAt_IsByteStableAndPreservesMetadata` compares two runs and checks that metadata and unchanged output survive | EditMode XML and controller zero-diff logs after each scratch run | Generated catalog and script meta |
| Rejected input | `Generate_RejectsInvalidInputBeforeWrite` continues to verify that prior output survives invalid input | EditMode XML | Content loader and catalog publication contract |
| Drift detection | `test_catalog_baseline_rejects_source_and_meta_drift` covers changed, missing and unregistered catalog files and companions | Local Fast Checks and controller candidate baseline verification | Catalog C#, script meta and generated inventory |
| Assembly policy | Direct test edges match the approved list and production boundaries pass | Fast Checks assembly graph and Unity Compile | Editor test asmdef |
| Appearance and feel | pending human playtest | pending human playtest | Downstream training appearance and movement feel when Composition applies the catalog |

## Tests

- Extend `ContentCatalogGeneratorTests.cs` with `GenerateAt_IsByteStableAndPreservesMetadata`. Use a scratch root and self-contained valid Balance input. Exercise initial C# creation, changed-input replacement and the identical-input repeat. Use fixture-owned metadata with a fixed GUID and compare its complete bytes, assert stable C# bytes and that an identical run does not rewrite the file, and assert no temporary output remains. Preserve `Generate_RejectsInvalidInputBeforeWrite` and all other inherited cases.
- Add `test_catalog_baseline_rejects_source_and_meta_drift` to `tools/ci/test_fast_checks.py`. Use a fixture-owned baseline and files, verify a matching pair passes, then independently verify modification, deletion and unregistered inventory for each member fail with the affected path. Preserve existing cases. Implement every named test with exact spelling per LESSONS item 15. Keep cases enabled and independent of live policy or config.
- The writer runs `python tools/ci/check_generated.py`, `python tools/ci/check_asmdef_deps.py`, `python tools/ci/test_fast_checks.py` and `python tools/ci/run_all.py` locally. Expect exit zero, `generated: PASS`, an authorized assembly graph, a passing selected suite and `ALL: PASS`. Derive expected check counts from the runner's `checks` list and explicit additional invocations. If an authorized scope revision changes the runner checks, update both aggregate tests and run `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally, expecting exit zero for both.
- The controller owns GATE and Unity acceptance. In an isolated clean candidate checkout, run `"$UNITY_EDITOR" -batchmode -quit -projectPath "$SCRATCH" -executeMethod Sandspire.Editor.Generators.ContentCatalogGenerator.Generate -logFile "$GEN_LOG"` twice with identical inputs and separate logs. After each run, expect `git diff --exit-code HEAD` and empty `git status --short --untracked-files=all`. Verify the C# and companion bytes, the imported GUID against the committed meta, and the preserved GUID against the base revision. Run `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect the named EditMode cases and inherited suite to pass with zero skips and no new warnings.
- Apply Architecture §10.1 to silent publication and drift failures. Preserve the inherited movement and feel value coverage. Require human visual acceptance when downstream Composition applies the catalog, with a real Android training playtest for appearance and feel and screenshot or video for visible changes. Android build evidence is inapplicable to this Editor-only slice.
- The writer runs `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect clean whitespace and only authorized files plus the rendered spec. Report changed files, generated inventory and fingerprints, actual commands, test counts, results, durations, added and deleted lines and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

## Limits

Use Unity 6000.6.10f1, its built-in Editor APIs and .NET BCL, C# 9 with block-scoped namespaces, built-in `com.unity.test-framework` 1.8.0 and its pinned `com.unity.ext.nunit` 2.1.0, and Python 3.12 stdlib. The inherited strict loader uses its existing authorized Content reference. Use approved APIs or permitted built-ins for generic CLI handling, serialization, structural validation, parsing and safe file I/O. For existing schema checks honor the hashed requirements and existing dependency setup. If an importable library is unavailable, use the permitted standard library plus explicit contract checks where sufficient. If a capability under the consuming runtime and pinned contract remains unmet, stop before implementation and report the standalone NEEDS_LIBRARY line.

Reuse the `Sandspire.Tests.Editor` direct grants to Editor and Foundation (PR-006EAAA, 35 each) and to Content and Contracts (PR-016AB, 35 each) as needed. Anticipate zero new edges. Record any newly discovered internal test edge and numeric quota in `TestAssemblyReferenceAllowlist.cs` (`Entries`) after coordinating assembly, target, consuming row PR-016AC, quota and inventory with the controller. Reserve at most one changed policy line per approved edge within the file budget. Keep external references in `FoundationLayout.cs` (`ExternalReferences`). Regenerate the test asmdef and refresh its hash if its authorized internal membership changes. Preserve its existing meta and GUID. Keep production ceilings, cycle checks, unknown-reference rejection and the production-to-test ban.

Inventory the existing catalog C# and script companion as regenerated outputs and the test asmdef as conditional. Expect zero additions or deletions of generated files. Preserve existing metadata bytes and GUIDs. Refresh affected hashes from actual generated bytes and retain unrelated baseline entries. If the controller authorizes an inventory change, list each addition, modification and deletion with its companion and add, update or remove the corresponding baseline entries in the same delivery. No migrations.

Architecture §1 caps Editor tools and pure logic at 350 lines per file, generated C# at 600 and C# tests at 400. Functions are capped at 40 lines and four parameters. Apply the §1 type, field, constructor, public method and interface limits, nesting depth 3 and cyclomatic and cognitive limits of 10 and 15. Count added plus deleted lines and use zero for binary or mode-only changes. The overall cap is 800 changed lines including code, tests and the verified controller-rendered task spec. The controller calculates the spec contribution and GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. If delivery exceeds the cap, report needs slicing.

- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs` | +45 -15 | budget 60
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | +0 -0 | budget 4
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs` | +0 -0 | budget 50
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs.meta` | +0 -0 | budget 0
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs` | +38 -0 | budget 40
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` | +0 -0 | budget 10
- `tools/ci/generated_baseline.json` | +0 -0 | budget 16
- `tools/ci/test_fast_checks.py` | +22 -0 | budget 25

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the generator and test changes together with any regenerated C#, companion metadata, authorized assembly policy and asmdef change, and matching baseline entries to their PR-016AB state. Re-run `python tools/ci/check_generated.py`, `python tools/ci/check_asmdef_deps.py` and `python tools/ci/run_all.py`. Expect exit zero, restored baseline and assembly graph, and `ALL: PASS`.
