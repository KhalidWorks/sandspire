# PR-014ZAK — Infrastructure / Save

<!-- Controller spec SHA-256: b1f9c49533d6f125342c4e90d065f61904892f65f9beae9f3bfab9363c9d4c12 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `BackupRestoreCandidate.Select` in `Sandspire.Infrastructure` for GDD §13.2 recovery from an unusable save. Follow the durable save ownership and migration contracts in `docs/CONTRACTS.md` §§2–3 (ADR-0001) and the assembly and gate boundaries in Architecture §§3 and 9. Accept three caller-supplied `bool?` statuses in fixed order: primary, recent backup, emergency backup. A true status means the caller has validated the candidate as usable, false means invalid, and null means missing. Return a typed decision identifying the first usable slot as `Primary`, `RecentBackup` or `EmergencyBackup`, or return `None` when exhausted. The function is deterministic and operates entirely on the supplied statuses.

Use C# conditionals and enums with the .NET BCL `System.Nullable<bool>` representation. Expose `BackupRestoreCandidatePreview.Select` in `Sandspire.Editor` as a callable adapter that forwards the three statuses once and uses `System.Enum.ToString()` to expose the decision without a runtime type in the fixture. Follow the base-revision boundary pattern in `Assets/_Sandspire/Editor/SaveSchemaWriteGuardPreview.cs` (`SaveSchemaWriteGuardPreview.Evaluate`). Reuse the existing Editor and Tests.Editor assembly declarations, `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Use pinned UTF's `NUnit.Framework.TestAttribute`, `TestCaseAttribute`, `Assert.That` and `Is.EqualTo`. The current assembly references provide Unity built-ins, and this callable preview needs zero UnityEngine or UnityEditor API calls.

The save owner handles candidate discovery, validation, migration, temporary schema snapshots, physical restore and atomic storage writes, reward consistency and failure reporting. Exclude save format changes, repository wiring, CLI parsing, serialization, structural validation, source parsing, file I/O, scenes, UI, and cloud CI or workflow changes.

## Dependencies

- The PR-014ZAK plan row has no explicit predecessor IDs.
- Reuse foundation prerequisites PR-006EC for Editor UTF wiring and PR-006EAAA for the existing internal Editor test edge, with baseline attribution to PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/Infrastructure/Save/BackupRestoreCandidate.cs`
- `Assets/_Sandspire/Runtime/Infrastructure/Save/BackupRestoreCandidate.cs.meta`
- `Assets/_Sandspire/Editor/BackupRestoreCandidatePreview.cs`
- `Assets/_Sandspire/Editor/BackupRestoreCandidatePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/BackupRestoreCandidatePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/BackupRestoreCandidatePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Primary priority | `UsablePrimary_WinsOverUsableBackups` returns `Primary` when all slots are usable. | `BackupRestoreCandidatePreviewTests.cs` EditMode results | Recovery slot priority |
| Recent backup fallback | `UnusablePrimary_SelectsRecentBackup` returns `RecentBackup` with both backups usable and the primary invalid or missing. | `BackupRestoreCandidatePreviewTests.cs` EditMode results | Recovery from invalid or missing primary |
| Emergency backup fallback | `UnusablePrimaryAndRecentBackup_SelectEmergencyBackup` returns `EmergencyBackup` when only the emergency slot is usable. | `BackupRestoreCandidatePreviewTests.cs` EditMode results | Recovery from invalid or missing higher-priority slots |
| Exhaustion | `NoUsableSlots_ReturnsNone` returns `None` for every invalid or missing combination. | `BackupRestoreCandidatePreviewTests.cs` EditMode results | Explicit no-candidate decision |
| Ownership and assembly boundary | The preview forwards to the pure runtime selector. The fixture references the Editor adapter through the existing edge and the diff contains only reserved scripts, companions and the pinned spec. | GATE Compile, DependencyGate and source diff | Save owner contract and Infrastructure, Editor and Tests.Editor assembly contracts |
| Script metadata | Each script has a matching two-line companion with a fresh unique GUID. | GATE Fast Checks and metadata inspection | Three script assets and their companions |

## Tests

- The writer runs applicable sandbox checks from the candidate root, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation, discovery and passing results for every named case, and a passing EditMode suite with zero failures and skips on the candidate SHA.
- Through the preview, implement the exact names from the table per Lessons item 15. Use self-contained status tuples in primary, recent, emergency order. For `UsablePrimary_WinsOverUsableBackups`, use three true statuses. For `UnusablePrimary_SelectsRecentBackup`, cover false and null primary with both backups true. For `UnusablePrimaryAndRecentBackup_SelectEmergencyBackup`, cover every false or null combination of the first two slots with emergency true. For `NoUsableSlots_ReturnsNone`, cover every false or null combination of all three slots.
- These cases cover silent save failures under Architecture §10.1. Essential gameplay cases are inapplicable to this in-memory selector. Require human visual acceptance with a screenshot or video for appearance or feel changes. The callable preview has no visual surface. GDD §13.2 phone force-close and Android evidence belong to save integration.
- Report changed files, commands and actual results, test counts and duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Infrastructure/Save/BackupRestoreCandidate.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/Infrastructure/Save/BackupRestoreCandidate.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/BackupRestoreCandidatePreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/BackupRestoreCandidatePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/BackupRestoreCandidatePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/BackupRestoreCandidatePreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d), built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` from the project pins. Use the existing assembly references and approved built-ins. Package and lock changes are excluded.

Use `fileFormatVersion: 2` followed by `guid: <fresh unique 32-character lowercase hexadecimal GUID>` for each companion. Preserve existing GUIDs. This slot has zero migrations and zero generated output changes.

Reuse the direct internal test edge `Sandspire.Tests.Editor → Sandspire.Editor` with a zero-line policy change quota for PR-014ZAK and the existing production edge `Sandspire.Editor → Sandspire.Infrastructure`. Record internal test references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. If a new direct internal edge is discovered, give the controller its source, target, consuming row, PR-006E dependency and proposed quota before editing it. A revised reservation must cover the allowlist change, regenerated outputs with preserved GUIDs, and refreshed fingerprints in the same PR.

Architecture §1 caps pure C# logic and Editor tools at 350 lines each, Unity adapters at 250 if applicable, and C# tests at 400. Limit each method to 40 lines and four parameters. Limit each file to one public and up to three nonpublic top-level types. Limit classes to 12 fields or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods and three implemented interfaces. Maximum nesting depth is three, cyclomatic complexity is 10 and cognitive complexity is 15. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap includes additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec contribution. GATE verifies the pinned content and exempts the spec from the separate 20-changed-line plan allowance. Stop for slicing if the overall delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent. The selector has no persisted state to restore.
