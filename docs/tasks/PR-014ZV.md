# PR-014ZV — UI / Missions

<!-- Controller spec SHA-256: 4c24591754cb9e2e047530ab65a31ec091236a54328e1d1483fa67d39eb7b87b -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `MissionResetSchedule` in `Sandspire.UI` for the reset instants shown on mission screens under GDD §10.4. Take a caller-supplied `DateTimeOffset` and return two zero-offset `DateTimeOffset` values. Normalize the input to UTC before choosing dates and weekdays. The daily result is the first 00:00 UTC strictly after the input and the weekly result is the first Monday 00:00 UTC strictly after it. Exact rollover starts the search for the following occurrence. Equivalent input instants yield identical UTC results.

Follow `docs/CONTRACTS.md` §§1–2 for time and ownership. Keep the calculation pure and read-only with no system or Unity clock, `IUtcClock` integration, ledger writes or effect on simulation. Defer mission-day selection to PR-080 per Contracts §2. Exclude mission selection, progress, rewards, persistence, migrations, countdown presentation, localization, screen wiring, scenes, generated outputs, packages, cloud CI and workflows.

Use the pinned Unity .NET BCL `DateTimeOffset.ToUniversalTime`, `DateTimeOffset.Date`, `DayOfWeek`, `TimeSpan.Zero` and `DateTimeOffset.AddDays` for UTC conversion and calendar arithmetic. Use the existing UTF `NUnit.Framework` APIs `[Test]`, `Assert.That` and `Is` for assertions. A thin `MissionResetSchedulePreview` in `Sandspire.Editor` delegates to the runtime calculator and passes through the result using BCL types. Follow the existing `RoomRecordGapPreview.Evaluate` pattern in `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs`. Reuse `Sandspire.Tests.Editor` from `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. The existing Unity Editor and engine references suffice. The typed path requires no Unity API calls, CLI parsing, serialization, structural or source parsing, or file I/O.

## Dependencies

- The plan row lists no explicit PR predecessors. Reuse the test reference infrastructure from PR-006EC and the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge under PR-006EAAA with baseline PR-006EAA. The existing `Sandspire.Editor` → `Sandspire.UI` production reference completes the call path.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/MissionResetSchedule.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/MissionResetSchedule.cs.meta`
- `Assets/_Sandspire/Editor/MissionResetSchedulePreview.cs`
- `Assets/_Sandspire/Editor/MissionResetSchedulePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/MissionResetSchedulePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/MissionResetSchedulePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Exact rollover | `ExactRollover_ReturnsFollowingOccurrences` supplies Monday at 00:00 UTC and asserts Tuesday and the following Monday at 00:00 UTC. Both results are strictly future. | MissionResetSchedulePreviewTests.cs EditMode results | Daily and weekly reset contract |
| Sunday to Monday | `SundayBeforeMidnight_ReturnsMondayForBothResets` supplies Sunday one tick before Monday UTC and asserts both results are that Monday at 00:00 UTC. | MissionResetSchedulePreviewTests.cs EditMode results | Daily and weekly reset contract |
| Offset equivalence | `EquivalentOffsets_ReturnIdenticalUtcResets` represents the same instant at zero, positive and negative offsets across a local date boundary. Assert both expected instants and zero output offsets. | MissionResetSchedulePreviewTests.cs EditMode results | UTC input and output contract |
| Preview delegation | Tests call the Editor preview, which forwards the supplied instant to the runtime calculator and exposes both results without a second calculation. | MissionResetSchedulePreview.cs and GATE Compile and EditMode | UI and Editor assembly boundary |
| Unity import | All three scripts compile in their existing assemblies and each has a standard two-line companion with a distinct fresh GUID. | GATE Compile and metadata inspection | Three C# script assets and companions |

## Tests

- Implement `ExactRollover_ReturnsFollowingOccurrences`, `SundayBeforeMidnight_ReturnsMondayForBothResets` and `EquivalentOffsets_ReturnIdenticalUtcResets` under those exact names per Lessons item 15. Use fixed, self-contained inputs through the Editor preview. Assert exact UTC instants, strictly future results and zero offsets. Use no skips, environment gates or wall-clock waits. Per Architecture §10.1, automate silent timing failures and essential reset boundaries.
- The writer runs applicable sandbox checks including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit code zero and `ALL: PASS`. Derive expected check counts from the runner's checks list. If the runner's checks ever change in an authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally. This reservation excludes runner edits.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful Unity import and compilation, zero new warnings, and discovery and passage of every named test and the inherited EditMode suite on the exact candidate SHA.
- Require human visual acceptance with screenshot or video for appearance and feel changes. This slice delivers typed timestamps and a code-only preview, so visual acceptance, human playtest and Android build evidence are inapplicable.
- Report files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/MissionResetSchedule.cs` | +86 -0 | budget 86
- `Assets/_Sandspire/Runtime/UI/Screens/MissionResetSchedule.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/MissionResetSchedulePreview.cs` | +30 -0 | budget 30
- `Assets/_Sandspire/Editor/MissionResetSchedulePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/MissionResetSchedulePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/MissionResetSchedulePreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) and its .NET BCL, built-in `com.unity.test-framework@1.8.0` and built-in `com.unity.ext.nunit@2.1.0` through the existing references. Each companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. No migrations or generated outputs are due.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZV consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota. Keep the preview signature in BCL types so the tests need no direct UI edge. If discovery requires a new internal edge, report its source, target, consuming row, prerequisite and quota to the controller before editing. A controller reservation revision must cover the allowlist, PR-006E dependency, regenerated outputs and fingerprints together under the approved policy.

Architecture §1 caps pure C# logic and Editor tools at 350 lines per file, Unity adapters at 250 and C# tests at 400. Keep functions to 40 lines and four parameters, with one public and up to three nonpublic top-level types per file, at most 12 fields per class or 20 in logic-free DTOs, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert all three scripts and their companions together. Rerun `git diff --check` and `python tools/ci/run_all.py`. The controller reruns `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized environment. Expect clean whitespace, all configured checks passing and the inherited EditMode suite passing with the reverted fixture absent.
