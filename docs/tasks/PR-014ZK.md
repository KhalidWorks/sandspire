# PR-014ZK — UI / Results

<!-- Controller spec SHA-256: 276ccecd672de896ae3e898c918806b815789c5d37c151debc1051475711e38c -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement a read-only room-record message projection in `Sandspire.UI` for GDD §§5.6 and 11.7. Accept a current room ordinal and the prior best room ordinal for the same tower, supplied by the caller before any record update. Positive ordinals identify rooms, zero for the current attempt means no room reached, and a nullable prior ordinal represents record absence. Reject negative current ordinals and present prior ordinals below one.

Return an immutable typed display case and a nonnegative number of rooms remaining to tie. Use `NoPriorRecord` with zero remaining when the prior best is absent. With a prior best, a positive difference of one yields `OneRoomShort`, and a larger positive difference yields `BelowRecord`, both with the exact difference. Equality yields `Tie` with zero remaining. Exceeding the prior best yields `Surpassed` with zero remaining. The display case determines whether the gap applies.

Provide an Editor-only callable `RoomRecordGapPreview.Evaluate` that delegates to `RoomRecordGap.Evaluate` and exposes the case identifier and gap using a named BCL value tuple of string and int. Use the runtime enum's `ToString()` to expose the identifier. Keep runtime result types behind the Editor entry point so Tests.Editor uses its existing direct Editor edge. The preview identifier is diagnostic data.

Follow `docs/CONTRACTS.md` §§1–2 and 4 for simulation and state ownership and the existing run-end event boundary, and Architecture §§2–4 for UI and Editor ownership and assembly dependencies. Keep record ownership, storage and localization in their existing layers. Exclude save reads and writes, migrations, record mutation, localization keys or copy, screen and HUD wiring, retry and reward behavior, assets and scenes, package changes, generated outputs, cloud CI and workflow changes.

Use C# nullable integers (`System.Nullable<int>`), an enum and a readonly result type for the runtime contract, `System.ArgumentOutOfRangeException` for argument checks and `System.ValueTuple<string, int>` for the preview transfer. Use pinned UTF through `NUnit.Framework` with `[Test]`, `[TestCase]`, `Assert.That` and `Assert.Throws<T>`. Reuse the `Sandspire.UI`, `Sandspire.Editor` and `Sandspire.Tests.Editor` assembly definitions at `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef`, `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse `TestAssemblyReferenceAllowlist.Entries` and `FoundationLayout.ExternalReferences` in their respective files under `Assets/_Sandspire/Editor/Generators/`. The existing assemblies provide Unity built-in references. The typed projection and preview require no Unity API calls, CLI parsing, serialization, structural or source parsing, or file I/O.

## Dependencies

- The PR-014ZK plan row lists no explicit predecessor. Reuse the existing Tests.Editor and UTF infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/RoomRecordGap.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/RoomRecordGap.cs.meta`
- `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs`
- `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/RoomRecordGapPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/RoomRecordGapPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| No prior record | `NoPriorRecord_ReturnsNoGap` checks current room 9 with no prior best and expects NoPriorRecord and zero. | `RoomRecordGapPreviewTests.cs` EditMode results | Results display contract |
| One room short | `OneRoomShort_ReturnsOneRoomToTie` checks current room 9 against prior best 10 and expects OneRoomShort and one. | `RoomRecordGapPreviewTests.cs` EditMode results | GDD §§5.6 and 11.7 message selection |
| Larger gap | `BelowRecord_ReturnsExactGap` checks rooms 8 and 0 against prior best 10 and expects BelowRecord with gaps of two and ten. | `RoomRecordGapPreviewTests.cs` EditMode results | Results gap contract |
| Tie | `Tie_ReturnsZeroRoomsToTie` checks 10 against 10 and expects Tie and zero. | `RoomRecordGapPreviewTests.cs` EditMode results | Results display contract |
| Surpassed | `Surpassed_ReturnsZeroRoomsToTie` checks 11 against 10 and expects Surpassed and zero. | `RoomRecordGapPreviewTests.cs` EditMode results | Results display contract |
| Invalid input | `InvalidRoomOrdinal_IsRejected` checks negative current and zero or negative present prior ordinals. | `RoomRecordGapPreviewTests.cs` EditMode results | Caller input contract |
| Delegation and ownership | Preview calls the runtime projection directly. The projection derives its immutable result solely from its arguments. | GATE Compile and inspection of the two scripts | UI and Editor assembly contracts, run and save ownership |
| Unity metadata | Each new script has a standard two-line companion with a distinct fresh GUID. | GATE Fast Checks and metadata inspection | Three new script assets and their metadata |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful Unity import and compile, zero new warnings and passing inherited and new EditMode cases on the exact candidate SHA.
- Implement `NoPriorRecord_ReturnsNoGap`, `OneRoomShort_ReturnsOneRoomToTie`, `BelowRecord_ReturnsExactGap`, `Tie_ReturnsZeroRoomsToTie`, `Surpassed_ReturnsZeroRoomsToTie` and `InvalidRoomOrdinal_IsRejected` with those exact names per Lessons item 15. Call the Editor preview in every case and check both fields for valid inputs. Use self-contained fixtures with no skips or environment gates. Cover silent display classification and gap errors at the essential boundaries per Architecture §10.1.
- Appearance and feel require human visual acceptance with screenshot or video evidence when the projection is wired into a screen. This callable foundation has no visible change, so visual playtest and Android evidence are inapplicable to this slot.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/RoomRecordGap.cs` | +86 -0 | budget 86
- `Assets/_Sandspire/Runtime/UI/Screens/RoomRecordGap.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` | +30 -0 | budget 30
- `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/RoomRecordGapPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/RoomRecordGapPreviewTests.cs.meta` | +2 -0 | budget 2

Use pinned Unity 6000.6.10f1 (40e81493c67d) and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency through the existing Unity references. Use the Unity .NET BCL APIs named in Scope for in-memory values and validation. Each new companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. This row consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota. The existing `Sandspire.Editor` → `Sandspire.UI` edge supports the adapter. If another direct test edge is discovered, report its source, target, consuming row, prerequisite and proposed quota to the controller before any out-of-slot edit. Any revised reservation must cover the allowlist, regenerated outputs and refreshed fingerprints together.

Architecture §1 caps pure C# logic and Editor tools at 350 lines per file, Unity adapters at 250 and tests at 400. Limit each function to 40 lines and four parameters, each file to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the overall delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the projection, preview, fixture and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect the configured checks and remaining EditMode suite to pass with the reverted fixture absent.
