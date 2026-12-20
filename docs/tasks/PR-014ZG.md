# PR-014ZG — QA / Editor

<!-- Controller spec SHA-256: 13c24dbf8a0935a60438d75f281933fe3f643d09143acfdc3d5e44bdaecd512f -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `ReleaseReportTestStatusAudit` as a read-only Editor audit of typed, in-memory APK report metadata under GDD §15.9. The report status is PASS, BLOCKED or INCOMPLETE. The required suites are EditMode and PlayMode, each with a supplied result of PASS, NOT RUN or FAIL, or an absent result. For a PASS report, return one finding per required suite whose result is absent, NOT RUN or FAIL. Each finding identifies the suite and the reason. Order findings EditMode then PlayMode. Return no findings when both suites passed or when the report is BLOCKED or INCOMPLETE. An empty result means this consistency rule found no issue.

The contract is limited to Editor diagnostics for the GDD §15.9 report status and test results. Other report fields, including build status and save recovery evidence, are outside the check. Exclude test execution by the audit, release decisions, rendering, APK inspection or building, runtime wiring, gameplay, scenes, saves, migrations, generated outputs, cloud CI and workflow changes. The audit adds no runtime contract to `docs/CONTRACTS.md`.

Use the Unity Editor .NET BCL's nullable value types to represent absent results and `IReadOnlyList<T>` and `List<T>` for ordered findings. Use UTF's `NUnit.Framework.TestAttribute`, `TestCaseAttribute`, `Assert.That` and NUnit constraints. Reuse `Sandspire.Editor` in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Sandspire.Tests.Editor` in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` for the direct Editor edge and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` for UTF wiring. Unity's built-in Editor compilation, asset import and EditMode runner supply integration and verification. Typed input requires no CLI parsing, serialization, schema or source parsing, or file I/O.

## Dependencies

- The PR-014ZG plan row declares no explicit predecessor. Reuse the existing Editor test infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/ReleaseReportTestStatusAudit.cs`
- `Assets/_Sandspire/Editor/ReleaseReportTestStatusAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/ReleaseReportTestStatusAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/ReleaseReportTestStatusAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Complete PASS | `PassReport_AllRequiredSuitesPassed_ReturnsNoFindings` verifies an empty result when EditMode and PlayMode both pass. | `ReleaseReportTestStatusAuditTests.cs` EditMode results | APK report consistency contract |
| Absent suite | `PassReport_RequiredSuiteAbsent_FlagsMissingSuite` verifies each required suite independently and both absent together, including suite identity, missing reason and finding order. | `ReleaseReportTestStatusAuditTests.cs` EditMode results | Missing suite findings contract |
| Suite did not run | `PassReport_RequiredSuiteNotRun_FlagsNotRunSuite` verifies NOT RUN for each required suite with the other suite passing. | `ReleaseReportTestStatusAuditTests.cs` EditMode results | NOT RUN findings contract |
| Failed suite | `PassReport_RequiredSuiteFailed_FlagsFailedSuite` verifies FAIL for each required suite with the other suite passing. | `ReleaseReportTestStatusAuditTests.cs` EditMode results | FAIL findings contract |
| Other report statuses | `NonPassReport_IncompleteSuiteResults_ReturnsNoFindings` verifies scope for BLOCKED and INCOMPLETE. | `ReleaseReportTestStatusAuditTests.cs` EditMode results | APK report status contract |
| Editor assembly and metadata | Compile both scripts in their existing Editor assemblies and verify two-line companions with distinct fresh GUIDs. | GATE Compile and metadata inspection | Editor scripts, Unity asset metadata and existing assembly contract |

## Tests

- Implement `PassReport_AllRequiredSuitesPassed_ReturnsNoFindings`, `PassReport_RequiredSuiteAbsent_FlagsMissingSuite`, `PassReport_RequiredSuiteNotRun_FlagsNotRunSuite`, `PassReport_RequiredSuiteFailed_FlagsFailedSuite` and `NonPassReport_IncompleteSuiteResults_ReturnsNoFindings` with those exact names per Lessons item 15. Use self-contained fixtures and run every case without skips. Assert the affected suite and distinct reason for each finding. These cases cover silent report errors under Architecture §10.1. Essential gameplay cases are inapplicable to the metadata audit.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and required Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and a passing EditMode suite with all named cases discovered and fresh results for the candidate SHA.
- Require human visual acceptance for changes to appearance or feel, with a screenshot or video. Visual acceptance, human playtest and Android build evidence are inapplicable to this metadata-only audit.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/ReleaseReportTestStatusAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/ReleaseReportTestStatusAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/ReleaseReportTestStatusAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/ReleaseReportTestStatusAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`, through existing assembly references. Package and lock edits are excluded. Use standard two-line companions containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges, under Architecture §3 and `docs/ADR/ADR-test-assembly-references.md`. Keep external references in `FoundationLayout.cs`. Reuse the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` grant, which retains the baseline shared quota of 35. This slot has zero new edges and zero policy-edit lines. If another edge is required, give the controller its consumer, target, consuming row, dependency and proposed quota for a revised reservation before changing policy. An authorized revision must cover the allowlist, regenerated outputs and companions with preserved GUIDs, and refreshed fingerprints together.

Architecture §1 caps Editor logic at 350 lines per file and C# tests at 400. Keep methods to 40 lines and four parameters, files to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use C# 9 block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert both new scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
