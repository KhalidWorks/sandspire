# PR-014ZAJ — Runs / Daily Challenge

<!-- Controller spec SHA-256: 6af4a4ba88446778906ae11eb8942f4a508b2f497e814bb961b751b230b5239b -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement recorded-result admission for GDD §10.5 as a pure Runs decision. For a challenge day already resolved by the caller, take the optional authoritative ranked attempt ID, whether that day has a recorded result, and a candidate with its attempt ID, ranked or practice status, and confirmation status. Admit only a confirmed ranked candidate whose valid ID matches the day's valid authoritative ranked attempt ID while the day has no recorded result. Deny a missing authority, invalid candidate ID, unconfirmed result, practice result, ID mismatch or existing record. Even a repeat from the same ranked attempt is denied once a result exists.

Follow `docs/CONTRACTS.md` §§1–2 (ADR-0001) for determinism, supplied facts and state ownership, and Architecture §§3–4 for the engine-free Runs boundary. The caller resolves the day and supplies authoritative facts. The decision neither consumes an attempt nor writes or reserves a record. Day and seed calculation, unlocks, attempt lifecycle and recovery, ranking, scoring, rewards, atomic writes, saves and migrations, game UI, scenes, Android builds and cloud CI or workflow changes are outside this slice.

Reuse `RunId` from `Assets/_Sandspire/Runtime/Foundation/RunId.cs` through the existing Runs, Editor and Tests.Editor Foundation references. Use `RunId.IsValid` and `RunId.Equals(RunId)` for validity and ordinal identity. Use C# booleans, built-in logical operators and nullable value types (`System.Nullable<T>.HasValue` and `Value`) for optional authority. Use a typed candidate value to stay within the method parameter limit. Use pinned UTF through `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That`, `Is.True` and `Is.False`. Use Unity's built-in script import and UTF EditMode discovery. The typed rule and preview require no UnityEngine or UnityEditor API calls, CLI parsing, serialization, structural validation, source parsing or file I/O.

Reuse the direct-forwarding pattern in `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs` (`EndlessSkillMilestonePreview.Evaluate`). Have `DailyRecordedResultAdmissionPreview.Evaluate` call the runtime rule with the supplied facts and return its decision. Reuse `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` for the Editor → Runs edge and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` for Tests.Editor → Editor and UTF. Tests call the preview through those existing edges.

## Dependencies

- The PR-014ZAJ plan row lists no prerequisite PRs. The base revision supplies Runs, Foundation, Editor, Tests.Editor, pinned UTF and the PR-006EAAA Tests.Editor edges to Editor and Foundation.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Runs/Core/DailyRecordedResultAdmission.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/DailyRecordedResultAdmission.cs.meta`
- `Assets/_Sandspire/Editor/DailyRecordedResultAdmissionPreview.cs`
- `Assets/_Sandspire/Editor/DailyRecordedResultAdmissionPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DailyRecordedResultAdmissionPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/DailyRecordedResultAdmissionPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| First result | `ConfirmedMatchingRankedResult_WithNoRecord_IsAdmitted` verifies admission for a confirmed result from the day's authoritative ranked attempt. | EditMode XML for DailyRecordedResultAdmissionPreviewTests.cs | Runs admission contract |
| Confirmation | `UnconfirmedMatchingRankedResult_IsDenied` verifies denial even with matching IDs and an empty day. | EditMode XML for DailyRecordedResultAdmissionPreviewTests.cs | Result confirmation boundary |
| Practice | `ConfirmedPracticeResult_IsDenied` verifies denial even with matching IDs and an empty day. | EditMode XML for DailyRecordedResultAdmissionPreviewTests.cs | Ranked and practice boundary |
| Identity | `MismatchedAttemptIds_AreDenied` and `MissingOrInvalidAttemptIds_AreDenied` verify that authority must be present, valid and equal to the valid candidate ID. | EditMode XML for DailyRecordedResultAdmissionPreviewTests.cs | Ranked attempt identity contract |
| Existing record | `ExistingRecord_BlocksReplacement` verifies denial for a confirmed matching result even from the original ranked attempt. | EditMode XML for DailyRecordedResultAdmissionPreviewTests.cs | One recorded result per day contract |
| Editor and asset boundaries | The preview forwards to the engine-free runtime rule. The three scripts compile in their existing assemblies and have distinct fresh two-line metadata companions. | GATE Compile, source diff and metadata inspection | Runtime script, Editor preview, EditMode fixture and metadata |
| Appearance and feel if changed | pending human playtest | pending human playtest | Visual acceptance applies to appearance or feel changes. This slice adds no scene or presentation assets. |

## Tests

- Per Architecture §10.1, cover silent admission failures and the essential allowed case through the preview in `DailyRecordedResultAdmissionPreviewTests.cs`, using self-contained supplied facts. Implement these exact method names per Lessons item 15.
  - `ConfirmedMatchingRankedResult_WithNoRecord_IsAdmitted` expects true for a confirmed ranked candidate with matching valid IDs and no existing record.
  - `UnconfirmedMatchingRankedResult_IsDenied` expects false with confirmation absent and all other admission conditions satisfied.
  - `ConfirmedPracticeResult_IsDenied` expects false for a confirmed practice result with matching valid IDs and no existing record.
  - `MismatchedAttemptIds_AreDenied` expects false for distinct valid IDs with all other admission conditions satisfied. Include a case-only difference to verify ordinal identity.
  - `MissingOrInvalidAttemptIds_AreDenied` expects false for missing authority, a supplied invalid authority ID, an invalid candidate ID and two default IDs, with confirmation, ranked status and no existing record.
  - `ExistingRecord_BlocksReplacement` expects false for a confirmed ranked result with matching valid IDs and an existing record.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment under `docs/ADR/hosted-unity-editmode.md`. Expect compilation and a passing full EditMode suite, including discovery and execution of each named method and parameterized case in fresh XML for the candidate SHA.
- Require human visual acceptance with a screenshot or video for any change to appearance or feel. Visual tests, a human playtest and Android evidence are inapplicable to this pure rule and typed preview.
- Report changed files, commands and actual results, test counts and durations, added and deleted lines and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Runs/Core/DailyRecordedResultAdmission.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/Features/Runs/Core/DailyRecordedResultAdmission.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/DailyRecordedResultAdmissionPreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/DailyRecordedResultAdmissionPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DailyRecordedResultAdmissionPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DailyRecordedResultAdmissionPreviewTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity Editor 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` and `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json` under `docs/DEPENDENCIES.md` §§3, 5–7. Use existing package paths and references, C# and permitted .NET BCL built-ins. Follow the determinism restrictions in Contracts §1 and Lessons item 3. Use block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

Give each new script a standard two-line companion with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot budgets zero migrations and generated-output changes.

Internal test references and their quotas belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`), including newly discovered edges. External references stay in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Reuse the existing Tests.Editor → Editor and Tests.Editor → Foundation edges with zero new edges and a zero-line policy change quota. If a new edge is needed, report its source, target, consuming row, dependency and proposed quota to the controller before editing. A revised reservation must cover the allowlist, required PR-006E dependency, regenerated outputs and companions, and updated fingerprints together under Architecture §3 and `docs/ADR/ADR-test-assembly-references.md`.

Architecture §1 caps pure logic and Editor tools at 350 lines per file and C# tests at 400. Apply at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests` through the authorized environment. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
