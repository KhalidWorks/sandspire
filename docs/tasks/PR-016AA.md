# PR-016AA — Content

<!-- Controller spec SHA-256: bbf6de984acff1a5de04a45b9848b281191eb29decf6efe408b2627edd9fca42 -->

- Phase p0. Gate `phase.foundation`.
- Plan row — نماذج كتالوج تشغيل نقية للبحث بالمعرف وتوجيه C# المولد تحت `Generated` إلى Content عبر `.asmref`. سجّل `.asmref` وملفات `.meta` في `generated_baseline.json`. بعد PR-014C وPR-006EC
- Writer Sol 6.2. Plan estimates are 105 code lines and 20 test lines.

## Scope

Follow GDD §§6.6, 14.2, 14.4, 14.6 and 14.9, Architecture §§1, 3, 5, 6, 9 and 10.1, CONTRACTS §§1 and 3, ADR-0001, ADR-0005 and ADR-test-assembly-references. Keep JSON authoritative and use stable IDs. Provide an engine-free `ContentCatalog<T>` index for typed definitions. Build a private snapshot at construction from typed entries and their ID selector. Reject invalid or duplicate IDs during construction. Expose a read-only `TryGet` lookup by `ContentId` that returns false and a default result for missing or default IDs. Keep index construction outside the 120Hz step and expose no dictionary traversal or generated ordering contract.

Reuse `ContentId.Value` and `ContentId.IsValid` in `Assets/_Sandspire/Runtime/Foundation/ContentId.cs`. Use the existing ID properties on `EnemyDefinition`, `SkillDefinition`, `BossDefinition`, `RoomTemplateDefinition` and `TowerDefinition` in their same-named files under `Assets/_Sandspire/Runtime/Content/`. Keep settings without authored IDs in their existing types. Use the Unity .NET BCL's `Dictionary<string,T>.TryAdd` and `TryGetValue` with `StringComparer.Ordinal`, `IEnumerable<T>`, `Func<T, ContentId>` and standard argument exceptions. Use UTF's NUnit `Test`, `TestCase`, `Assert.That` and `Assert.Throws` for lookup and construction cases.

Register `Generated/Sandspire.Content.asmref` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` using `Files` and the existing `Reference` formatter. Reuse `FoundationGenerator.GenerateAt` in the adjacent `FoundationGenerator.cs` for deterministic output and GUID-preserving metadata. Use Unity's built-in Assembly Definition Reference importer for routing, MonoImporter for new scripts, and Editor `CompilationPipeline.GetAssemblyNameFromScriptPath` to verify a scratch probe. Reuse `tools/ci/check_generated.py` (`candidates`, `check_baseline`), `tools/plan/read_plan.py` (`digest`) and `tools/ci/run_all.py` (`checks`). For baseline maintenance and sandbox verification use CPython 3.12 `json.load`, `json.dump` and `pathlib.Path` with explicit path, reference and inventory checks. Existing gates handle structural and source checks. There is no new CLI, parser, serializer or runtime file I/O.

Exclude authored data, schema or loader changes, generated catalog C# and ordering (PR-016AB), catalog emission and drift integration (PR-016AC), behavior manifests (PR-016B), reflection-based discovery, runtime Unity APIs, scenes, saves and migrations, gameplay and tuning, package and tool upgrades, cloud CI and workflows.

## Dependencies

- PR-014C — existing typed content boundary and immutable Content models inherited from PR-014D.
- PR-006EC — active test-reference policy, generated test assembly contract and locked UTF.

## Allowed paths

- `Assets/_Sandspire/Runtime/Content/ContentCatalog.cs`
- `Assets/_Sandspire/Runtime/Content/ContentCatalog.cs.meta`
- `Assets/_Sandspire/Tests/Core/ContentCatalogTests.cs`
- `Assets/_Sandspire/Tests/Core/ContentCatalogTests.cs.meta`
- `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`
- `Assets/_Sandspire/Generated/Sandspire.Content.asmref`
- `Assets/_Sandspire/Generated/Sandspire.Content.asmref.meta`
- `tools/ci/generated_baseline.json`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Stable lookup | `TryGet_UsesExactIdAndConstructionSnapshot` proves typed retrieval, absence for missing and default IDs, and isolation from later changes to the input collection | Core EditMode XML for `ContentCatalogTests.cs` | Runtime catalog lookup contract |
| Ambiguous or invalid keys | `Constructor_RejectsInvalidOrDuplicateIds` proves both fail at construction | Core EditMode XML for `ContentCatalogTests.cs` | Runtime catalog identity contract |
| Generated assembly routing | A temporary C# probe under Generated resolves to `Sandspire.Content.dll` and compiles with the engine-free Content boundary | Controller Unity scratch compilation and assembly-name log | Generated assembly reference and Content assembly contract |
| Output provenance | Two scratch renders agree on bytes and GUIDs. The candidate matches both new output fingerprints and preserves existing companions | Controller generation comparison, `Generation_PreservesBytesAndGuids` and `python tools/ci/check_generated.py` | Generated asmref, companion meta and baseline contract |
| Test assembly policy | Core resolves Content and Foundation through existing grants. Internal edges and quotas match policy and external references retain their existing source | GATE assembly graph check and Unity Core discovery | Test assembly reference contract |

## Tests

- Implement `TryGet_UsesExactIdAndConstructionSnapshot` and `Constructor_RejectsInvalidOrDuplicateIds` with those exact names under LESSONS item 15. Use self-contained fixture entries, always enabled. Cover the matching value and false/default results after mutation of the source collection. Exercise both invalid and duplicate keys as separate cases under the constructor test. Architecture §10.1 calls for tests of these silent content failures. Essential gameplay cases belong to consuming features.
- Run `python tools/ci/check_generated.py`, `python tools/ci/check_asmdef_deps.py` and `python tools/ci/run_all.py`. Expect exit zero, matching baseline and assembly graph, and `ALL: PASS`. Where needed for the inherited Content reader, use the approved PR-005NJ staged `package/Runtime/Newtonsoft.Json.dll` via `SANDSPIRE_NEWTONSOFT_REFERENCE`. Derive check counts from the runner's `checks` list and its explicit extra invocations. For a controller-authorized scope revision that changes the checks list, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally and expect exit zero.
- Run `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect clean whitespace and the authorized inventory plus the rendered spec. Verify unique new asset GUIDs and preservation of existing GUIDs.
- The controller owns GATE and Unity acceptance. Run `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect clean compilation, both named methods discovered and passing with all inherited cases, and zero skips or new warnings. Invoke `FoundationGenerator.GenerateAt` twice in independent scratch renders from the same pinned inputs. Compare corresponding asmref and companion files across both renders and against the candidate. Run the inherited `Generation_PreservesBytesAndGuids` check through `FoundationChecks.Run` in `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` and expect repeat generation to preserve candidate bytes and GUIDs. Also verify on an isolated Unity copy that a scratch probe compiles into Content. Keep scratch files out of the candidate.
- Require human visual acceptance for any authorized appearance or feel change, with a screenshot or video for a visible change and both proof cells marked `pending human playtest` until performed. Visual, feel and Android acceptance are inapplicable to this engine-free catalog and import-routing scope.
- The writer runs applicable sandbox checks and reports files, additions and deletions, commands, actual results, counts, durations and open issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

## Limits

Use C# 9 with block-scoped namespaces and Unity's .NET BCL under Unity 6000.6.10f1. Use the existing built-in `com.unity.test-framework` 1.8.0 and `com.unity.ext.nunit` 2.1.0 from `Packages/packages-lock.json` in Core EditMode. Unity built-ins are for asset import and controller verification. Keep the inherited Content Newtonsoft reference in its existing scope. The catalog itself uses pure C#.

Reuse `TestAssemblyReferenceAllowlist.cs` (`Entries`) in `Assets/_Sandspire/Editor/Generators/` for `Sandspire.Tests.Core → Sandspire.Content` (PR-014D, quota 35) and `Sandspire.Tests.Core → Sandspire.Foundation` (PR-006EAAA, quota 35). PR-016AA consumes both with zero reference changes. Put every newly discovered direct internal test edge and its quota in that allowlist. Coordinate the source, target, consumer PR-016AA, PR-006EC dependency, numeric quota and exact paths with the controller before expanding scope. Regenerate any affected asmdefs and refresh their fingerprints in the same PR. Keep external references in `FoundationLayout.cs` (`ExternalReferences`).

Register both new generated outputs in the baseline and preserve the existing `Generated.meta` and its fingerprint. Inventory all generated additions, modifications and deletions with their companions. The planned set adds one asmref and one companion, with zero generated modifications or deletions. No migration files are required.

Architecture §1 caps C# logic and Editor tools at 350 lines per file and C# tests at 400. Functions have a 40-line and four-parameter cap. Allow one public and up to three nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs or records), five constructor dependencies, ten public methods per class, nesting depth three, cyclomatic and cognitive complexity at most 10 and 15, and at most three implemented interfaces per class.

Count additions plus deletions, with zero for binary or mode-only changes. The overall cap is 1000 changed lines across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. If the work exceeds the authorized cap, report needs slicing.

- `Assets/_Sandspire/Runtime/Content/ContentCatalog.cs` | +45 -0 | budget 70
- `Assets/_Sandspire/Runtime/Content/ContentCatalog.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Core/ContentCatalogTests.cs` | +18 -0 | budget 30
- `Assets/_Sandspire/Tests/Core/ContentCatalogTests.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` | +1 -0 | budget 5
- `Assets/_Sandspire/Generated/Sandspire.Content.asmref` | +1 -0 | budget 1
- `Assets/_Sandspire/Generated/Sandspire.Content.asmref.meta` | +2 -0 | budget 2
- `tools/ci/generated_baseline.json` | +2 -0 | budget 4

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Remove the new catalog and test scripts with their companions. Restore the generator registration and remove the new asmref, companion and both baseline entries together. Preserve pre-existing GUIDs. Coordinate with the controller if a downstream generator already consumes the catalog. Run `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check HEAD`. Expect a matching baseline, exit zero with `ALL: PASS`, and clean whitespace.
