# PR-014ZAM — Rooms / Encounters

<!-- Controller spec SHA-256: a713138229cf4f282340fd869438ad7e584d31c257f89be81ac31c012e6808c9 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `ActiveSummonCapacity.Evaluate` in pure `Sandspire.Rooms` for the per-room six-active-summons cap in GDD §§2.3 and 2.5. Accept the authoritative active summoned count and requested spawn count as signed integers. An active count outside 0–6 or a negative request returns zero. For valid inputs, return `System.Math.Min(requestedSpawnCount, 6 - activeSummonedCount)`. Validate before arithmetic so extreme integers follow the same contract. A zero request and a room already at six each return zero.

Follow the deterministic simulation and single-owner contracts in `docs/CONTRACTS.md` §§1–2 (ADR-0001) and Architecture §§3–4. The rule returns admission from a caller-supplied snapshot and keeps no state. The encounter and entity owners retain authoritative counting, spawn execution and lifetime. Exclude tracking, resurrection behavior, other room limits, gameplay wiring, events, save formats, migrations, content, scenes, balance changes, and cloud CI or workflow changes.

Expose `ActiveSummonCapacityPreview.Evaluate` as a thin in-memory Editor adapter forwarding both inputs and returning the runtime result. Follow `RoomRecordGapPreview.Evaluate` in `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` for the delegation pattern. Reuse `Sandspire.Editor` and `Sandspire.Tests.Editor` in their existing asmdef files, `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Use built-in C# integer comparisons and subtraction, the Unity runtime's .NET BCL `System.Math.Min(int, int)`, and UTF's `NUnit.Framework.TestAttribute`, `TestCaseAttribute`, `Assert.That` and `Is.EqualTo`. The preview needs no UnityEngine or UnityEditor API. CLI parsing, serialization, structural validation, source parsing and file I/O are outside the implementation.

## Dependencies

- The PR-014ZAM plan row has no explicit predecessor IDs and carries the `phase.contracts` gate key.
- Reuse the existing PR-006EC Editor UTF wiring and the PR-006EAAA internal Editor test edge with PR-006EAA baseline attribution.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Rooms/Core/ActiveSummonCapacity.cs`
- `Assets/_Sandspire/Runtime/Features/Rooms/Core/ActiveSummonCapacity.cs.meta`
- `Assets/_Sandspire/Editor/ActiveSummonCapacityPreview.cs`
- `Assets/_Sandspire/Editor/ActiveSummonCapacityPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/ActiveSummonCapacityPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/ActiveSummonCapacityPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Request fits | `RequestWithinCapacity_AdmitsRequestedCount` admits the requested count up to an exact fill and admits zero for a zero request. | `ActiveSummonCapacityPreviewTests.cs` EditMode results | Rooms admission contract |
| Partial admission | `RequestExceedsRemainingCapacity_AdmitsOnlyRemainingSlots` returns two for four active and five requested. | `ActiveSummonCapacityPreviewTests.cs` EditMode results | Six-active-summons cap |
| Exactly full | `AtCapacity_AdmitsZero` returns zero for six active and a positive request. | `ActiveSummonCapacityPreviewTests.cs` EditMode results | Six-active-summons cap |
| Invalid counts | `InvalidCounts_AdmitZero` rejects negative active counts, above-cap active counts and negative requests. | `ActiveSummonCapacityPreviewTests.cs` EditMode results | Input validation contract |
| Runtime delegation | The Editor preview forwards both counts to the pure Rooms rule and returns its result through existing assembly references. | GATE Compile and source diff | Rooms, Editor and Tests.Editor assembly contracts |
| Script metadata | Each script has a two-line companion with a fresh unique GUID. | GATE Fast Checks and metadata inspection | Three script assets and companions |

## Tests

- Under Architecture §10.1, exercise the essential gameplay rule and silent over-admission through the Editor preview using self-contained EditMode cases. Implement `RequestWithinCapacity_AdmitsRequestedCount` with (0, 6) → 6, (2, 1) → 1 and (2, 0) → 0. Implement `RequestExceedsRemainingCapacity_AdmitsOnlyRemainingSlots` with (4, 5) → 2 and (4, `int.MaxValue`) → 2, `AtCapacity_AdmitsZero` with (6, 1) → 0, and `InvalidCounts_AdmitZero` with (-1, 1), (7, 1), (3, -1), (`int.MinValue`, 1) and (3, `int.MinValue`) each returning zero. Keep names exactly as written per Lessons item 15. Run all cases without skips or environment gates.
- The writer runs applicable sandbox checks from the candidate root, including `git diff --check` and `python tools/ci/run_all.py`. Expect no whitespace errors, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list. If the runner's checks change in a separately authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally with all cases passing. Runner edits are outside this reservation.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation, every named case discovered and passing, and the full EditMode suite with zero failures or skips. Retain the fresh XML and Editor log for the candidate SHA.
- Require human visual acceptance with a screenshot or video for any change to appearance or feel. This in-memory rule and preview have no visual or feel changes, and Android evidence is inapplicable.
- Report files, commands and actual results, test counts and durations, added and deleted lines, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Rooms/Core/ActiveSummonCapacity.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/Features/Rooms/Core/ActiveSummonCapacity.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/ActiveSummonCapacityPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/ActiveSummonCapacityPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/ActiveSummonCapacityPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/ActiveSummonCapacityPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt`, built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`. Use these through the existing authorized Tests.Editor references under `docs/DEPENDENCIES.md`. Keep package and lock changes outside this slot.

Reuse `Sandspire.Tests.Editor → Sandspire.Editor` with a zero-line policy change quota for PR-014ZAM and the existing `Sandspire.Editor → Sandspire.Rooms` reference. Put internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. For any newly discovered internal test edge, give the controller the source, target, consuming row, dependency and proposed quota before editing assembly policy. Any authorized revision must reserve the policy file, regenerated outputs and refreshed fingerprints together, with the PR-006E dependency as applicable.

Each script companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>` on two lines. Preserve existing GUIDs. This slot has zero migrations, zero new folders and zero generated outputs added, modified or deleted.

Architecture §1 caps pure C# and Editor tools at 350 lines each, MonoBehaviours and Unity adapters at 250 if applicable, and C# tests at 400. Use at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. Implementation and test reservations total 225 changed lines including metadata. The controller calculates the rendered spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the overall cap would be exceeded.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent. No save restoration is required.
