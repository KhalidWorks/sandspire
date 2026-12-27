# PR-013AD — Infrastructure

<!-- Controller spec SHA-256: eff97416d7d20906fc337857352910f7e9474d9faa5ab8c8a53ed9b629973f8b -->

## Scope

Plan row PR-013AD, phase `p0`, gate `phase.foundation`, writer Sol 6.2. Estimate 100 implementation and 45 test changed lines.

> مولّد المعرفات الفريدة وساعة UTC عند حدود التطبيق مع اختبار الحقن وتمرير نتائج التوليد كمدخلات مسجلة. بعد PR-013AA

- Apply GDD §§4.7, 14.2, 14.4, 14.6 and 14.9, Architecture §§3–4, 9 and 10.1, and CONTRACTS §§1–2 under ADR-0001. Implement the application-boundary sources in Infrastructure, outside the determinism scan. Reuse `IIdGenerator.NewId()` from `Runtime/Contracts/IIdGenerator.cs` and `IUtcClock.UtcNow` from `Runtime/Contracts/IUtcClock.cs` under `Assets/_Sandspire/`.
- Implement `GuidIdGenerator` with the Unity .NET BCL's `System.Guid.NewGuid().ToString("N")` for opaque IDs and `SystemUtcClock` with `System.DateTimeOffset.UtcNow` for zero-offset UTC. Confine each live read to its adapter. IDs identify records and never determine simulation outcomes. UTC is ledger timestamp data only.
- Add `ApplicationInputCapture` in Infrastructure/Platform with constructor injection of those two interfaces. Capture a run identity once at the run boundary and return it with the unchanged supplied `RunStartRequest` as explicit values. Separately capture a transaction identity and UTC once for a new ledger record and return both as explicit values. Reuse `Runtime/Contracts/RunStartRequest.cs` (`RunStartRequest.Seed`) and the constructors in `Runtime/Foundation/RunId.cs` and `Runtime/Foundation/TransactionId.cs`. A caller records and passes the returned values unchanged. Replay, restore and retry consume the recorded values without recapturing them. Verify that handoff with an injected fixture. Production lifecycle wiring and durable recording belong to their consuming tasks.
- Use the locked UTF's `NUnit.Framework.TestAttribute` and `Assert.That`. Unity built-ins are permitted within the assembly rules, with the existing Editor CLI and asset import for Unity metadata. The runtime adapters need no UnityEngine API. Reuse `TestAssemblyReferenceAllowlist.cs` (`Entries`), `FoundationLayout.cs` (`TestAssembly`, `ExternalReferences`), and `tools/ci/regenerate_test_asmdefs.py` (`main`). Use existing tooling and its approved standard-library APIs for CLI parsing, serialization, source parsing, structural checks and safe file I/O. This work adds no generic tooling.
- Exclude Composition wiring, room lifecycle in PR-013AC, ledger transaction and retry policy, mission-day selection in PR-080, replay and save implementation, schema or format migrations, content IDs, gameplay and balance changes, scenes, prefabs, presentation, packages, project settings, cloud CI and workflows.

## Dependencies

- PR-013AA supplies the boundary interfaces and recorded seed request.
- PR-006E policy and its operational PR-006EC generator are prerequisites for the new test edge under the accepted `docs/ADR/ADR-test-assembly-references.md`. Coordinate the prerequisite and path/quota reservation with the controller under Architecture §9.

## Allowed paths

- `Assets/_Sandspire/Runtime/Infrastructure/Platform/GuidIdGenerator.cs`
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/GuidIdGenerator.cs.meta`
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/SystemUtcClock.cs`
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/SystemUtcClock.cs.meta`
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/ApplicationInputCapture.cs`
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/ApplicationInputCapture.cs.meta`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef`
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef.meta`
- `Assets/_Sandspire/Tests/Core/ApplicationInputCaptureTests.cs`
- `Assets/_Sandspire/Tests/Core/ApplicationInputCaptureTests.cs.meta`
- `tools/ci/generated_baseline.json`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Live identity | `GuidIdGenerator_ReturnsDistinctOpaqueIds` checks that successive tokens are nonblank and distinct. | ApplicationInputCaptureTests.cs and EditMode XML | Opaque identity contract |
| Live UTC | `SystemUtcClock_ReturnsUtc` checks zero offset without a wall-clock wait. | ApplicationInputCaptureTests.cs and EditMode XML | Ledger timestamp contract |
| Recorded handoff | `Capture_PassesInjectedValuesAsRecordedInputs` checks exact token and UTC values, unchanged seed, one read per capture and no provider call when recorded values are consumed again. | ApplicationInputCaptureTests.cs and EditMode XML | Run identity and ledger input contracts |
| Determinism boundary | Live ID and clock reads are confined to the two Infrastructure adapters. | GATE static checks and candidate source diff | CONTRACTS §§1–2 |
| Generated test graph | The authorized Core edge reproduces with stable companion bytes and GUIDs. | GATE graph, pinned generation proof and EditMode compilation | Internal edge policy, Core asmdef and fingerprint manifest |
| Appearance and feel at integrated Gate 0 | pending human playtest | pending human playtest | Integrated run flow |

## Tests

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

- Implement `GuidIdGenerator_ReturnsDistinctOpaqueIds`, `SystemUtcClock_ReturnsUtc` and `Capture_PassesInjectedValuesAsRecordedInputs` in `Assets/_Sandspire/Tests/Core/ApplicationInputCaptureTests.cs`. Use self-contained fakes with fixed values and observable call counts. Exercise the run and ledger capture paths, and pass their results through a fixture consumer using only the captured values on repeated consumption. Use Architecture §10.1 to cover silent ID, timestamp and determinism failures. Gameplay rules fall outside this slice. Preserve existing tests. Apply Lessons item 15 and retain the exact names and casing without renaming, merging or splitting.
- Writer runs `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check` in the sandbox. Expect exit zero, a valid graph, matching fingerprints, `ALL: PASS` and a clean whitespace check. Derive expected check counts from the runner's checks list and aggregate stages. If runner checks change in a separately authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- Controller owns GATE and the PR-006EC generation proof bound to PR-013AD, its pinned base, configured owner and reviewed renderer SHA-256. In two fresh isolated scratch renders run `python3 -I -B tools/ci/regenerate_test_asmdefs.py /tmp/test-results --base-manifest /tmp/pinned-generated-baseline.json`. Expect exit zero and byte equality across both renders and the candidate. Compare generated asmdefs and companions to the base as specified in Limits.
- Controller owns Unity acceptance. Run `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE/editmode.xml" -logFile "$EVIDENCE/editmode.log"` under the pinned Editor. Expect successful compilation, discovery and passing results for every named case, zero skips and zero new warnings.
- Require human visual acceptance for appearance and feel on the integrated Gate 0 build when run wiring is available. Record the device and APK identity and capture a screenshot or video for visual changes. This Infrastructure slice has no standalone scene or Android build deliverable.
- Report files, actual commands and results, test counts and durations, added and deleted lines, generated inventory and outstanding issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

Use C# 9 block-scoped namespaces with Unity 6000.6.10f1 (40e81493c67d) and the built-in UTF `com.unity.test-framework` 1.8.0 and `com.unity.ext.nunit` 2.1.0 through the existing locked test references. The permitted .NET BCL and Unity built-ins are subject to CONTRACTS §1 and the assembly boundaries. Keep package and dependency paths pinned. Reuse existing generators and checks. Where an approved importable library is unavailable for a generic need, use the standard library plus explicit contract checks. If the consuming runtime and pinned contract cannot be supported within these allowances, stop before editing and report `NEEDS_LIBRARY: <name or name@version> <unmet capability and consuming runtime>` on a standalone line.

In `TestAssemblyReferenceAllowlist.cs`, add `Sandspire.Tests.Core` → `Sandspire.Infrastructure` with consuming row and baseline provenance PR-013AD and the shared Core quota of 35. The existing Core edges to Contracts and Foundation cover direct test usage of those assemblies. Record every newly discovered necessary internal test edge and its source assembly's shared quota in the same allowlist. Coordinate any additional output paths or quota changes with the controller before editing. External references stay in `FoundationLayout.cs`.

Regenerate the Core test asmdef from policy and refresh its digest in the same change. Expected generated inventory is one modified asmdef, zero added or deleted outputs, zero changed generated companions and one modified digest. The Core asmdef companion is included in scope at zero changed lines for byte and GUID verification. Preserve all existing GUIDs and fingerprint entries outside the changed output. Create fresh Unity metadata for new C# sources. No migrations, new folders or binary changes.

Architecture §1 caps C# logic and Editor tooling at 350 lines per file, Unity adapters and MonoBehaviours at 250, Composition at 300, C# tests at 400, generated C# at 600 and contract documents at 300. Functions are capped at 40 lines, with at most four parameters and depth three. Apply the cyclomatic/cognitive limits of 10/15, one public and up to three nonpublic top-level types per file, 12 fields per type or 20 for logic-free DTOs and records, five constructor dependencies, ten public methods and three implemented interfaces.

Budgets count added plus deleted lines. The 100 implementation and 45 test estimates include generated files and metadata. The 1000-changed-line PR cap includes code, tests and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the required delivery exceeds the cap.

- `Assets/_Sandspire/Runtime/Infrastructure/Platform/GuidIdGenerator.cs` | +12 -0 | budget 20
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/GuidIdGenerator.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/SystemUtcClock.cs` | +12 -0 | budget 20
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/SystemUtcClock.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/ApplicationInputCapture.cs` | +32 -0 | budget 42
- `Assets/_Sandspire/Runtime/Infrastructure/Platform/ApplicationInputCapture.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | +1 -0 | budget 5
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef` | +1 -0 | budget 5
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef.meta` | +0 -0 | budget 0
- `Assets/_Sandspire/Tests/Core/ApplicationInputCaptureTests.cs` | +43 -0 | budget 43
- `Assets/_Sandspire/Tests/Core/ApplicationInputCaptureTests.cs.meta` | +2 -0 | budget 2
- `tools/ci/generated_baseline.json` | +1 -1 | budget 2

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Remove the three added runtime sources and test fixture with their companions. Restore the allowlist, generated Core asmdef and fingerprint manifest together to the pinned base. Verify the restored output and companion bytes and GUIDs. Rerun `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py`. The controller verifies restored EditMode acceptance and the base test inventory.
