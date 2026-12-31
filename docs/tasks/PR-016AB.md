# PR-016AB — Editor

<!-- Controller spec SHA-256: dfa4daa559944c4631e3574d178b91df82b97dc347c1ea713af5e968b7e4c16e -->

- Phase p0. Gate `phase.foundation`.
- Plan row — مولد كتالوج يقرأ عبر محمل Content ويرتب حسب المعرف ويصدر فهرس التشغيل وإعداداته كـC# نقي. سجّل نواتجه الملتزمة في `generated_baseline.json`. بعد PR-016AA وPR-015B Generate the typed movement, walk defaults and training feel options from the validated Balance source. Expose pure typed accessors for Composition. Keep file reads in Editor, register committed outputs and test rejection and equivalence to loaded values.
- Writer Sol 6.2. Plan estimates are 250 code lines and 105 test lines.

## Scope

Follow GDD §§4.1–4.2, 4.5, 4.9, 14.2, 14.4, 14.6 and 14.9, Architecture §§1, 3–6, 9 and 10.1, CONTRACTS §§1 and 3, ADR-0001, ADR-0005, ADR-0007 and ADR-test-assembly-references. Generate `Generated/RuntimeContentCatalog.g.cs` from validated sources. Load the committed `Assets/_Sandspire/Content/Data/Balance/movement.json` through the Content boundary. Read and validate all inputs before publishing output. Fail with source, field and diagnostic on invalid or unsupported input, or a clear source path on I/O failure. Preserve existing output on input rejection.

Emit ordinally ordered ID registrations for the runtime `ContentCatalog<T>` index. Reject invalid or duplicate IDs. Balance has no authored ID. The initial production input has no ID-bearing definitions, so emit an empty ID index and exercise the nonempty emission path with valid synthetic definitions. Keep the emission seam available to later definition emitters. Emit typed, engine-free accessors for the complete `BalanceSettings` value and its movement and training feel values for Composition. Preserve the balance version, all mapped values and units, walk speed, acceleration, deceleration, band and hold defaults, and every feel option and selected default in authored order. Only content IDs use ordinal sort. Generated code compiles into `Sandspire.Content` via the existing `Generated/Sandspire.Content.asmref`.

Reuse `Assets/_Sandspire/Runtime/Content/ContentLoader.cs` (`ContentLoader.Load<T>`), `ContentJsonReader.cs` (`Read`, indirectly), `BalanceDto.cs` (`Map`, indirectly), `BalanceSettings.cs` and `TrainingFeelSettings.cs` (typed constructors), and `ContentCatalog.cs` (`ContentCatalog<T>` and `TryGet`) in that same directory. Use `ContentLoadRequest` and `ContentLoadResult<T>.TryGetValue` in the same-named Contracts files and `ContentId.Value` and `IsValid` in `Assets/_Sandspire/Runtime/Foundation/ContentId.cs`. Reuse `Assets/_Sandspire/Editor/Generators/FoundationGenerator.cs` (`ProjectRoot` and `Generate` for the test asmdef) and `FoundationLayout.cs` (`TestAssembly` and `ExternalReferences`).

Use Unity's .NET BCL `Enumerable.OrderBy` with `StringComparer.Ordinal`, `StringBuilder`, invariant round-trip numeric formatting, `Path.Combine`, `File.ReadAllText`, `File.WriteAllText`, `File.Move` and `File.Replace` for a same-directory staged write to a fixed output path. Use Unity built-ins `Application.dataPath` through the existing root, `MenuItem` and `-executeMethod` for entry, `AssetDatabase.Refresh` and MonoImporter for import and new script metadata, and `CompilationPipeline.GetAssemblyNameFromScriptPath` for controller verification. Use UTF's NUnit `Test`, `TestCase` and `Assert.That`. Delegate JSON parsing and structural and semantic validation to the existing Content loader and PR-015A/PR-015B checks. For baseline maintenance reuse `tools/ci/check_generated.py` (`candidates`, `check_baseline`), `tools/plan/read_plan.py` (`digest`) and CPython 3.12 `json.load`, `json.dump` and `pathlib.Path`. The only new text emission is Sandspire's C# output contract.

Exclude data or schema edits, new content families, runtime file reads, runtime reflection or discovery, changes to gameplay, tuning or Composition wiring, scenes, prefabs, saves and migrations, new generic CLI parsing, serializers, source parsers or validators, tool and package changes, cloud CI and workflows. PR-016AC owns formal regeneration drift integration and write stability coverage, PR-016B owns behavior manifests, and PR-017A owns the versioned content manifest.

## Dependencies

- PR-016AA supplies `ContentCatalog<T>` and generated assembly routing.
- PR-015B supplies semantic ID validation and inherits PR-015A schema routing.
- PR-017B supplies the validated, versioned Balance source and walk defaults.
- PR-025E supplies the required typed training feel section and default selections.
- The above inherit PR-014C for the strict loader and PR-006E through PR-006EC for active test-reference generation and policy.

## Allowed paths

- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs`
- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs.meta`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs`
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs.meta`
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs`
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs.meta`
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`
- `tools/ci/generated_baseline.json`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Typed value equivalence | `Generate_EmitsLoadedBalanceValues` checks movement, walk and feel values, all default indices and the rest of the emitted Balance settings against the typed loader result | Editor EditMode XML and controller comparison of compiled accessors to the loaded candidate source | Balance and Composition access contracts, generated C# |
| Input rejection | `Generate_RejectsInvalidInputBeforeWrite` checks diagnostics and preserves prior output on rejection | Editor EditMode XML | Content loader to Editor generation contract |
| ID index | `Generate_OrdersIdsAndRejectsDuplicates` checks ordinal order for nonempty fixture input, rejects invalid or duplicate IDs and exercises the index lookup boundary | Editor EditMode XML | Runtime catalog identity and lookup contracts |
| Assembly boundary | The generated source compiles into engine-free Content and the Editor test graph resolves exactly the granted edges | GATE Compile and Fast Checks, Unity assembly-name log | Content asmref and Editor test asmdef |
| Generated inventory | Candidate C# matches the Editor render. Both new files and the regenerated test asmdef match their baseline entries and existing GUIDs are preserved | Controller scratch generation, metadata comparison and generated baseline gate | Generated C#, companion meta, test asmdef and baseline |
| Appearance and feel | pending human playtest | pending human playtest | Training-room appearance and movement, walk and feel during downstream Composition acceptance |

## Tests

- In `ContentCatalogGeneratorTests.cs`, implement these exact names per LESSONS item 15. Keep cases enabled and preserve existing test discovery.
  - `Generate_EmitsLoadedBalanceValues` uses self-contained fixture data with distinct walk values and non-first feel defaults. Compare emitted values to the loader result, including units and authored option order. Exercise movement-critical values such as dash charges and recharge, walk motion and hold thresholds, both charge modes and normal and killing hit-stop. Include a non-default culture case for invariant emission.
  - `Generate_RejectsInvalidInputBeforeWrite` uses independent fixtures for malformed JSON, unsupported version and invalid or missing feel defaults. Assert source and useful diagnostic and that pre-existing output bytes survive each case.
  - `Generate_OrdersIdsAndRejectsDuplicates` uses independent shuffled definitions. Assert identical ordinally ordered registrations after permuting inputs, correct lookup and a missing-ID result, plus rejection of invalid and duplicate IDs.
- The writer runs `python tools/ci/check_generated.py`, `python tools/ci/check_asmdef_deps.py`, `python tools/ci/check_content_schemas.py`, `python tools/ci/check_content_index.py` and `python tools/ci/run_all.py`. Expect exit zero with matching baseline and assembly graph, valid content and `ALL: PASS`. Use the pinned dependencies under their existing authorized setup and, where required, PR-005NJ's staged absolute `package/Runtime/Newtonsoft.Json.dll` via `SANDSPIRE_NEWTONSOFT_REFERENCE`. Derive check counts from the runner's `checks` list and its explicit extra invocations. If a separately authorized revision changes the runner's checks, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally and expect exit zero.
- The controller owns GATE and Unity acceptance. In isolated scratch use `"$UNITY_EDITOR" -batchmode -quit -projectPath "$SCRATCH" -executeMethod Sandspire.Editor.Generators.ContentCatalogGenerator.Generate -logFile "$GEN_LOG"`. Expect success, matching generated C# and preserved imported GUIDs. Verify the compiled accessors against freshly loaded candidate Balance values without fixed assertions on live values. Run `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect the three named methods and inherited suite to pass with zero skips or new warnings. Keep scratch material outside delivery and use the controller-authorized Unity environment.
- Architecture §10.1 reserves automation for silent failures and essential gameplay cases. Require human visual acceptance of appearance and feel when Composition first applies these settings in training. Verify appearance and dash, grounded walk and feel controls on a real Android phone and capture a screenshot or video for visible changes. This Editor-only delivery has no runnable appearance or feel change and needs no Android build.
- Run `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect clean whitespace and the authorized inventory plus the rendered spec. Report actual commands, results, counts and durations, files and change sizes, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

## Limits

Use Unity 6000.6.10f1, C# 9 with block-scoped namespaces, Unity's .NET BCL and existing built-in APIs, `com.unity.test-framework` 1.8.0 and `com.unity.ext.nunit` 2.1.0 as pinned in `Packages/packages-lock.json`. The inherited loader keeps `com.unity.nuget.newtonsoft-json` 3.2.2 (Json.NET 13.0.2) behind the existing Content reference. The existing schema gate uses `jsonschema` 4.26.0 from hashed `requirements.txt`. If an approved importable library is unavailable at the base for generic work, use the permitted BCL or standard library and explicit contract checks where sufficient. If a required capability under the consuming runtime and pinned contract cannot be met within scope, stop before editing and emit a standalone `NEEDS_LIBRARY: <name or name@version> <unmet capability and consuming runtime>` line.

In `TestAssemblyReferenceAllowlist.cs` (`Entries`), add `Sandspire.Tests.Editor → Sandspire.Content` for the compiled accessors and `Sandspire.Tests.Editor → Sandspire.Contracts` for independent loader requests and results. Record PR-016AB as consumer and baseline row for each, with a one-line quota per edge. Reuse the existing Tests.Editor → Editor and Foundation grants (PR-006EAAA, 35 each) with zero changes. Put newly discovered direct internal test edges and their numeric quotas in the same allowlist after coordinating source, target, consumer, quota and exact inventory with the controller. Keep external references in `FoundationLayout.cs` (`ExternalReferences`). Regenerate the test asmdef from policy and refresh the baseline in the same delivery. Preserve its existing companion and GUID.

The generated inventory adds one C# file and one companion and modifies one test asmdef. It removes zero outputs. Register both additions and refresh the asmdef fingerprint in `tools/ci/generated_baseline.json`. Preserve the existing asmref, folder metadata and untouched fingerprints. Inventory any authorized additions, modifications and deletions with companions and regenerate those outputs and fingerprints together. No migrations.

Architecture §1 caps pure C# and Editor tools at 350 lines per file, generated C# at 600 and C# tests at 400. Functions have a 40-line and four-parameter cap. Apply one public and up to three nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs or records), five constructor dependencies, ten public methods, nesting depth three, cyclomatic and cognitive complexity at most 10 and 15, and at most three implemented interfaces.

Count additions plus deletions, with zero lines for binary or mode-only changes. The overall cap is 800 changed lines including code, tests, generated files, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report needs slicing if the authorized caps cannot accommodate the work.

- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs` | +185 -0 | budget 190
- `Assets/_Sandspire/Editor/Generators/ContentCatalogGenerator.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | +2 -0 | budget 2
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Generated/RuntimeContentCatalog.g.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/ContentCatalogGeneratorTests.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` | +2 -0 | budget 2
- `tools/ci/generated_baseline.json` | +3 -1 | budget 4

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Remove the generator, generated catalog and tests with their new companions. Restore the allowlist, generated test asmdef and baseline from the pre-PR revision together, preserving existing GUIDs. Coordinate the rollback with the controller if a downstream consumer already binds to the generated accessors. Rerun `python tools/ci/check_generated.py`, `python tools/ci/check_asmdef_deps.py`, `python tools/ci/run_all.py` and `git diff --check HEAD`. Expect matching baseline and assembly graph, `ALL: PASS` and clean whitespace.
