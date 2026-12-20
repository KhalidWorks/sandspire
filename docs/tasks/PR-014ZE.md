# PR-014ZE — Haptics / Editor

<!-- Controller spec SHA-256: 884267403d15ebd2580edcf2e06a9e459ffaf292feb1b97fa4cfbbf251630e1f -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `CombatHapticSpacingAudit` in `Sandspire.Editor` to check the GDD §12.8 minimum of 50 ms between consecutive emitted combat haptic effects. Accept typed in-memory captures with caller-supplied capture identities and nonnegative elapsed timestamps in emission order. Each timestamp marks the start of one emitted effect after any coalescing, including an authored multi-pulse effect. Equal timestamps are valid inputs and produce a zero-gap finding. Reject descending timestamps as malformed. Empty and single-effect captures produce no findings.

Compare each adjacent pair within its capture, including pairs immediately following a violation. Return one finding per gap strictly below 50 ms, in capture and pair order, with the capture identity, both timestamps and the gap. Each capture has its own time origin.

Follow GDD §14.2, Architecture §§3, 9 and 10.1, ADR-0001 and the presentation event ownership in `docs/CONTRACTS.md` §4. The caller supplies the observations. Live instrumentation, request or pulse auditing, priority and coalescing decisions, `IHapticsService` and device adapters, runtime timing or tuning, UI, scenes, gameplay assets, save formats, migrations, cloud CI and workflows are outside this slot.

Use the Editor runtime’s .NET BCL `TimeSpan` and `TimeSpan.FromMilliseconds` for precise duration comparisons, `IReadOnlyList<T>` and `List<T>` for ordered data, and `ArgumentException` for malformed ordering. Use UTF’s `NUnit.Framework` APIs `[Test]`, `Assert.That`, NUnit constraints and `Assert.Throws<T>`. Reuse `Sandspire.Tests.Editor` from `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, the existing Editor edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and the existing UTF grants in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`).

## Dependencies

- The PR-014ZE plan row declares no predecessor PRs. The base revision supplies the Editor and Tests.Editor assemblies, their existing direct test edge and the pinned UTF wiring.

## Allowed paths

- `Assets/_Sandspire/Editor/CombatHapticSpacingAudit.cs`
- `Assets/_Sandspire/Editor/CombatHapticSpacingAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/CombatHapticSpacingAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/CombatHapticSpacingAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Short consecutive gaps | `SubThresholdGaps_ReportEveryConsecutivePair` verifies 49 ms and zero gaps, adjacent findings after a violation, and their identities, timestamps, lengths and order. | CombatHapticSpacingAuditTests.cs EditMode XML | Spacing and finding contract |
| Exact threshold | `FiftyMillisecondGap_ReportsNoFinding` verifies exactly 50 ms passes. | CombatHapticSpacingAuditTests.cs EditMode XML | Inclusive cooldown boundary |
| Independent captures | `SeparateCaptures_CompareOnlyWithinEachCapture` verifies an apparent short cross-capture gap is ignored and a short gap inside the later capture is reported under its own identity. Include empty and single-effect captures. | CombatHapticSpacingAuditTests.cs EditMode XML | Capture isolation |
| Authored multi-pulse effects | `MultiPulseEffect_UsesOneEmissionTimestamp` supplies a single start for an authored multi-pulse effect in a fixture and verifies spacing against the next effect using that start. | CombatHapticSpacingAuditTests.cs EditMode XML | Effect-level input contract |
| Malformed ordering | `DescendingTimestamp_IsRejected` verifies a descending pair fails explicitly. | CombatHapticSpacingAuditTests.cs EditMode XML | Capture ordering contract |
| Editor boundary and metadata | Both scripts compile in their existing Editor assemblies and each companion has two standard lines and a distinct fresh GUID. | GATE Compile and metadata inspection | Two Editor scripts and their metadata |
| Appearance and feel when a runtime change uses the audit | pending human playtest | pending human playtest | GDD §12.8 combat haptic feel |

## Tests

- Implement `SubThresholdGaps_ReportEveryConsecutivePair`, `FiftyMillisecondGap_ReportsNoFinding`, `SeparateCaptures_CompareOnlyWithinEachCapture`, `MultiPulseEffect_UsesOneEmissionTimestamp` and `DescendingTimestamp_IsRejected` under those exact names per Lessons item 15. Use self-contained timestamps without clocks, waits or skips. These cases cover silent timing errors and the essential combat spacing rule per Architecture §10.1.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect a clean whitespace check, exit 0 and `ALL: PASS`. Derive expected check counts from the runner’s checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation and a passing EditMode suite with every named audit test discovered and passing in fresh XML tied to the candidate SHA.
- Require human visual acceptance with a screenshot or video for appearance changes and hands-on device acceptance for feel changes. Those checks apply to downstream runtime changes. This in-memory audit needs no Android build or visual artifact.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/CombatHapticSpacingAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/CombatHapticSpacingAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/CombatHapticSpacingAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/CombatHapticSpacingAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json` through the existing test references. Unity Editor and engine built-ins are available through the existing assemblies. The audit uses C# and the .NET BCL. CLI parsing, serialization, generic schema validation, source parsing and file I/O are outside the typed API. Use approved APIs for generic work. Package and lock changes are outside the reservation.

Each script requires a two-line companion with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations and generated output changes.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZE reuses `Sandspire.Tests.Editor` → `Sandspire.Editor` with a zero-line policy change quota. For a newly discovered internal edge, give the controller the consumer, target, consuming row, PR-006E dependency and proposed quota for a revised reservation covering the allowlist, regenerated outputs and updated fingerprints before any out-of-slot edit.

Architecture §1 caps Editor tools at 350 lines per file and C# tests at 400. Use at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. If the total exceeds 800, stop for slicing.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
