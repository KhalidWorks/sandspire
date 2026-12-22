# PR-014ZZ — Progression / Mastery

<!-- Controller spec SHA-256: 9722cb455e30da40143c5acbfc66f7b28c6742c60421db01a5dd86dd77252d03 -->

Foundation · `phase.contracts` · Writer Terra 6.2 · Plan estimates 120 code lines and 105 test lines.

## Scope

Implement the T04 mastery qualification in pure `Sandspire.Progression` Core. GDD §§10.1, 10.2 and 13.1.1 require a tower win in the same attempt, at least three distinct completed rooms with a thermal hazard and zero environmental damage, and no rewarded revive. Evaluate caller-supplied facts for one T04 tower attempt. Each authoritative room fact supplies its room instance identity, completion, thermal-hazard presence and environmental damage for the visit. Count each qualifying instance once, even when its fact is repeated. Separate visits can share a room template. Return the qualifying count and eligibility without retaining state.

Apply Architecture §§2–4 and the determinism and ownership contracts in `docs/CONTRACTS.md` (ADR-0001) §§1–2. Reuse `RoomInstanceId` and its `CompareTo` in `Assets/_Sandspire/Runtime/Foundation/RoomInstanceId.cs`. Use .NET BCL `IReadOnlyList<T>` for supplied facts and `SortedSet<RoomInstanceId>.Add` and `Count` for distinct membership without hash-based iteration. Keep this attempt-level evaluation outside the per-step simulation. Reuse the forwarding pattern in `Assets/_Sandspire/Editor/NarrationMusicDuckPreview.cs` (`NarrationMusicDuckPreview.Multiplier`): the Editor preview delegates to the runtime evaluator through an Editor-owned entry point. Reuse the existing Editor and Tests.Editor asmdef references and UTF's NUnit `Test`, `TestCase`, `Assert.That` and `Is.EqualTo` APIs.

RunManager and the Rooms and Combat owners supply the run outcome and recorded room facts. ProgressionService and RewardLedger retain ownership of the seal and first-award issuance. Exclude tracking and reconciliation of room facts, ad or revive handling, achievement evaluation, wiring, persistence, migrations, reward grants, room generation, UI and gameplay assets, dependency changes, and cloud CI or workflow changes.

## Dependencies

- The plan row declares no predecessor PRs. It consumes the existing Foundation, Progression, Editor and Tests.Editor assemblies, pinned UTF and the approved unified contracts under `phase.contracts`.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Progression/Core/ThermalMasteryQualification.cs`
- `Assets/_Sandspire/Runtime/Features/Progression/Core/ThermalMasteryQualification.cs.meta`
- `Assets/_Sandspire/Editor/ThermalMasteryQualificationPreview.cs`
- `Assets/_Sandspire/Editor/ThermalMasteryQualificationPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/ThermalMasteryQualificationPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/ThermalMasteryQualificationPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Three-room threshold | `QualifyingRoomCount_RequiresAtLeastThree` covers two, three and four eligible rooms on wins without a rewarded revive. | EditMode XML for `ThermalMasteryQualificationPreviewTests.cs` | T04 mastery decision |
| Room eligibility | `RoomFacts_ExcludeIncompleteNonThermalAndDamagedRooms` verifies each exclusion independently. | EditMode XML for `ThermalMasteryQualificationPreviewTests.cs` | T04 room-fact contract |
| Distinct visits | `RepeatedRoomFacts_CountEachVisitOnce` supplies two distinct qualifying instances and repeats a fact. The count stays at two and eligibility stays false. | EditMode XML for `ThermalMasteryQualificationPreviewTests.cs` | Room instance identity contract |
| Tower outcome | `TowerWithoutWin_DoesNotQualify` verifies that three qualifying rooms cannot substitute for a win. | EditMode XML for `ThermalMasteryQualificationPreviewTests.cs` | Run outcome contract |
| Revive veto | `RewardedRevive_VetoesMastery` verifies that a rewarded revive disqualifies a three-room win while preserving the room count. | EditMode XML for `ThermalMasteryQualificationPreviewTests.cs` | Rewarded-revive eligibility contract |
| Ownership and assembly boundaries | Editor preview forwards to runtime, Tests.Editor uses existing edges, and the evaluator returns a decision without a state write or grant. | GATE compilation, assembly graph and candidate diff | Progression and reward contracts, Editor preview and test assembly |
| Script metadata | Each new C# script has a standard two-line companion with a fresh unique GUID. | GATE path and metadata diff | Three Unity script assets and their GUIDs |
| Appearance and feel | pending human playtest | pending human playtest | T04 mastery presentation and feel at integration |

## Tests

- Under Architecture §10.1, run the named EditMode methods through the Editor preview with self-contained facts. Implement `QualifyingRoomCount_RequiresAtLeastThree`, `RoomFacts_ExcludeIncompleteNonThermalAndDamagedRooms`, `RepeatedRoomFacts_CountEachVisitOnce`, `TowerWithoutWin_DoesNotQualify` and `RewardedRevive_VetoesMastery` with the exact spelling and casing required by Lessons item 15. Expect all cases to pass. Use no waits, skips or environment gates.
- The writer runs `git diff --check` and `python tools/ci/run_all.py` in the sandbox. Expect clean whitespace and every listed check to pass, including dependency, size, generated inventory and assembly checks. Derive expected check counts from the runner's checks list.
- The controller owns GATE and Unity acceptance. Use the existing `Invoke-EditMode` in `tools/build/build.ps1` through the authorized Unity path with `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and a passing ordinary EditMode suite, with the named cases discovered and fresh XML and Editor log for the exact candidate. Unity must never run on the owner PC.
- Require human visual acceptance for appearance and human playtest acceptance for feel when the result first appears in gameplay. Verify the displayed mastery outcome after a clean qualifying win and after a rewarded-revive win. Capture a screenshot or video for any visual change. This foundation slice has a code-only preview and ships no visible changes. Android evidence applies at integration.
- Report changed files, additions and deletions, commands and actual results, test counts, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Progression/Core/ThermalMasteryQualification.cs` | +88 -0 | budget 88
- `Assets/_Sandspire/Runtime/Features/Progression/Core/ThermalMasteryQualification.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/ThermalMasteryQualificationPreview.cs` | +28 -0 | budget 28
- `Assets/_Sandspire/Editor/ThermalMasteryQualificationPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/ThermalMasteryQualificationPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/ThermalMasteryQualificationPreviewTests.cs.meta` | +2 -0 | budget 2

Use C# 9 block-scoped namespaces under ADR-csharp9-block-namespaces and the pinned Unity Editor 6000.6.10f1 (40e81493c67d). UTF is `com.unity.test-framework` 1.8.0 from the existing Unity built-in package lock, used through Tests.Editor and its existing NUnit reference. Unity built-ins are permitted within Editor and Tests.Editor. The forwarding preview requires no engine API, and Progression Core has no engine references. Use the approved BCL collections under the determinism contract. CLI parsing, serialization, structural validation, source parsing and file I/O are outside scope. Use the two-line Unity metadata format with `fileFormatVersion: 2` and a fresh `guid` per script. No migrations or generated outputs are needed.

Reuse `Sandspire.Tests.Editor → Sandspire.Editor` and `Sandspire.Tests.Editor → Sandspire.Foundation`, recorded in `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` under PR-006EAAA at 35 lines each. The Editor already references Progression and Foundation. This slot requires zero new internal test edges and zero reference-change lines. Put all internal test edges and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. If another edge is needed, give the controller its consumer, target, consuming row and quota so the controller can authorize the dependency, policy edit, regenerated outputs and fingerprints in a revised reservation before any such edits.

Architecture §1 ceilings are 350 lines for pure logic or an Editor tool, 250 for a Unity adapter or MonoBehaviour if applicable, and 400 for a test file. Limit each function to 40 lines and four parameters, nesting to three, and cyclomatic and cognitive complexity to 10 and 15 respectively. Apply the remaining Architecture §1 type limits and the tighter file budgets above. Count added and deleted lines across code, tests, metadata and the verified controller-rendered spec toward the 800-changed-line PR cap. Count zero lines for binary or mode-only changes. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery would exceed the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation to remove the three scripts and their three companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect both to pass. The controller verifies Unity compilation and the remaining EditMode suite on the rollback candidate. The spec accounts for no save migration or generated asset rollback.
