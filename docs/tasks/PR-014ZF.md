# PR-014ZF — QA / Editor

<!-- Controller spec SHA-256: cf0c49c6ac6045fedea598f4f148db8fd17978116aa9624fe98b623b040ae5dd -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 test lines.

## Scope

Implement a read-only `DeviceScenarioCoverageAudit` in `Sandspire.Editor` to detect missing QA coverage in supplied session summaries. GDD §15.4 sets four minimum counts per physical device for this audit: 10 tower transitions, 30 completed menu open-and-close cycles, 5 language switches and 10 resumes after unexpected closure. Use the physical-device distinction in GDD §§14.8 and 15.4 and the Editor boundary and verification rules in Architecture §§3 and 9–10.1.

Accept typed summaries in memory for a single QA run or candidate build, each with a stable caller-supplied device ID, a physical-device or emulator classification and four nonnegative integer counts. The caller supplies each session once. Sum counts across physical sessions for the same exact device ID using ordinal comparison. Ignore emulator summaries even when their IDs match physical devices. For each physical device represented in the input, emit one finding per scenario below its minimum, with device ID, scenario, observed total, required minimum and missing count (minimum minus observed). Totals at or above the minimum produce no finding. Order findings by ordinal device ID and the scenario order above. Empty and emulator-only inputs produce no findings and establish no physical coverage.

Use the Unity Editor .NET BCL `IReadOnlyList<T>`, `SortedDictionary<TKey,TValue>` with `StringComparer.Ordinal`, `TryGetValue` and `List<T>`. Use UTF's `NUnit.Framework.TestAttribute`, `Assert.That` and constraints. Reuse `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor`), `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`), `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Use Unity built-in script import, Editor compilation and EditMode execution.

Exclude the rest of the GDD §15.4 matrix, performance measurement, absent-device discovery, device data collection, authentication of evidence, CLI, serialization, source parsing, file I/O, gameplay, UI, scenes, save changes, migrations, generated outputs, packages, cloud CI and workflows. The audit contract is local to Editor QA. The simulation, state ownership, content and event contracts in `docs/CONTRACTS.md` remain outside scope.

## Dependencies

- The PR-014ZF plan row lists no prerequisite PRs. Its base revision provides the two Editor assemblies, their approved direct edge and the pinned UTF wiring.

## Allowed paths

- `Assets/_Sandspire/Editor/DeviceScenarioCoverageAudit.cs`
- `Assets/_Sandspire/Editor/DeviceScenarioCoverageAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DeviceScenarioCoverageAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/DeviceScenarioCoverageAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Exact counts | `ExactCountsAcrossPhysicalSessions_ReturnNoShortfalls` meets all four minima through multiple sessions on one device. | `DeviceScenarioCoverageAuditTests.cs` EditMode XML | GDD §15.4 count contract |
| Shortfall reporting | `BelowMinimumCounts_ReportExactShortfalls` checks every finding field and device and scenario order, including a zero count and an above-minimum control. | `DeviceScenarioCoverageAuditTests.cs` EditMode XML | QA audit output contract |
| Emulator isolation | `EmulatorCounts_CannotFillPhysicalDeviceShortfall` checks that matching emulator IDs contribute zero and emulator-only input produces no findings. | `DeviceScenarioCoverageAuditTests.cs` EditMode XML | QA evidence eligibility contract |
| Device isolation | `OtherDeviceCounts_CannotFillPhysicalDeviceShortfall` checks that a second physical device's surplus never covers the first and case-distinct IDs remain separate. | `DeviceScenarioCoverageAuditTests.cs` EditMode XML | Per-device QA coverage contract |
| Editor import | Both scripts compile in the existing Editor assemblies and have two-line metadata with distinct fresh GUIDs. | GATE Compile and candidate metadata inspection | Two Editor scripts and their Unity metadata |

## Tests

- Implement `ExactCountsAcrossPhysicalSessions_ReturnNoShortfalls`, `BelowMinimumCounts_ReportExactShortfalls`, `EmulatorCounts_CannotFillPhysicalDeviceShortfall` and `OtherDeviceCounts_CannotFillPhysicalDeviceShortfall` with these exact names per LESSONS item 15. Use self-contained EditMode fixtures and assert exact findings to catch silent coverage errors under Architecture §10.1. The scope adds no gameplay behavior to exercise.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the configured checks list. If an authorized scope revision changes the runner's checks, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally and expect both to pass.
- The controller owns GATE verification of the pinned spec and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. On the authorized runner, use `pwsh -File tools/build/build.ps1 -Mode Tests -UnityPath <editor> -ProjectPath <candidate> -OutputDir <external-output> -Sha <candidate-sha>`. Expect the candidate to compile and the EditMode suite to pass with all named tests discovered and zero skips in fresh XML.
- Require human visual acceptance with a screenshot or video for appearance or feel changes. Visual acceptance and Android build or playtest evidence are inapplicable to this in-memory audit.
- Report files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/DeviceScenarioCoverageAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/DeviceScenarioCoverageAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DeviceScenarioCoverageAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DeviceScenarioCoverageAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) with its .NET BCL and Editor built-ins, and the locked built-in `com.unity.test-framework@1.8.0` and `com.unity.ext.nunit@2.1.0` through the existing Tests.Editor wiring in `Packages/packages-lock.json` and its asmdef. Use the approved APIs for generic operations. Each new companion has precisely two lines, `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. There are zero migrations and generated output changes in this reservation.

Under `docs/ADR/ADR-test-assembly-references.md`, internal test assembly references and their quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`. External references belong in `FoundationLayout.cs`. Reuse `Sandspire.Tests.Editor` → `Sandspire.Editor`, attributed to PR-006EAAA with a 35-line quota. PR-014ZF budgets zero new edges and zero reference-policy edits. If a new edge is discovered, coordinate the source, target, consuming row, dependency and quota with the controller before editing outside the reservation. An authorized revision must include the policy change, regenerated outputs and companions, preserved existing GUIDs and refreshed fingerprints in the same PR.

Architecture §1 caps Editor code at 350 lines per file and C# tests at 400. Use at most 40 lines and four parameters per function, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered `docs/tasks/PR-014ZF.md`. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report “needs slicing” if the overall cap would be exceeded.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two new scripts with their companions. For full delivery rollback, the controller restores the base spec inventory. Rerun `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. Controller GATE reruns EditMode and expects the base suite to pass with the reverted fixture absent.
