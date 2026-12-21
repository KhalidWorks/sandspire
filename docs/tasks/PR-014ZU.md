# PR-014ZU — UI / Challenges

<!-- Controller spec SHA-256: 9b22bdf357d523aac336cb957378b54dcebbb4e0b45810f97fb598f5cfc02667 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `DailyChallengeResultOrder` for the local daily challenge ordering in GDD §10.5. Compare caller-supplied results lexicographically by completed rooms descending, points descending, active play duration ascending, then result ID ascending with case-sensitive ordinal comparison. Advance to the next key only on equality. Equal values for all four keys compare equal. Compare numeric values directly across the full representable range of each key and preserve the supplied duration's precision.

Expose the runtime comparison through `DailyChallengeResultOrderPreview`, a thin Editor adapter that forwards typed sample inputs and returns the runtime result. Keep the comparison in UI runtime and exercise it through the preview from Tests.Editor. Follow Architecture §§2–4 and `docs/CONTRACTS.md` §§1–2 for assembly boundaries, simulation time and state ownership. Consume already supplied results. Runs and Infrastructure retain run state, recording and persistence. Economy retains reward grants through RewardLedger. Exclude scoring and timing calculations, result ID allocation, unlocks, seeds, standardized loadouts, attempt and practice rules, rewards, global leaderboards, screen and scene wiring, localization, save formats, migrations, generated outputs, package changes and cloud CI or workflow changes.

Use Unity's .NET BCL numeric `CompareTo` and `StringComparer.Ordinal.Compare`. Use pinned UTF through `NUnit.Framework` with `[Test]`, `[TestCase]` and `Assert.That`. Reuse the existing assembly definitions by file and assembly name: `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef` (`Sandspire.UI`), `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor`) and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`). Reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` through the existing assembly setup. `RoomRecordGapPreview.Evaluate` in `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` is the forwarding pattern. The assemblies provide Unity's built-in engine and Editor references. The typed comparison and preview need no Unity API calls, CLI parsing, serialization, structural or source parsing, or file I/O.

## Dependencies

- The PR-014ZU plan row lists no explicit predecessors. Its gate is `phase.contracts`.
- Reuse Tests.Editor and UTF from PR-006EC and the existing Tests.Editor → Editor edge recorded under PR-006EAAA with baseline PR-006EAA. Editor already references UI.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/DailyChallengeResultOrder.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/DailyChallengeResultOrder.cs.meta`
- `Assets/_Sandspire/Editor/DailyChallengeResultOrderPreview.cs`
- `Assets/_Sandspire/Editor/DailyChallengeResultOrderPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DailyChallengeResultOrderPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/DailyChallengeResultOrderPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Completed rooms | `MoreCompletedRooms_RankFirst` verifies that more rooms win even when all lower keys favor the other result. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Local result ordering contract |
| Points | `EqualRooms_HigherPointsRankFirst` verifies descending points when rooms tie, with lower keys favoring the other result. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Local result ordering contract |
| Active play duration | `EqualRoomsAndPoints_ShorterDurationRanksFirst` verifies ascending supplied duration when rooms and points tie, even when the ID favors the other result. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Local result ordering contract |
| Result ID | `EqualNumericKeys_OrdinalIdRanksFirst` uses case-distinct IDs that distinguish ordinal from case-insensitive comparison. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Local result ID comparison contract |
| Full tie | `IdenticalKeys_CompareEqual` verifies equality for separately supplied results with the same keys. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Comparator equality contract |
| Numeric extremes | `ExtremeNumericValues_PreserveOrder` covers the low and high representable values of each numeric key independently, tying all higher-priority keys, with operands checked in both directions. | DailyChallengeResultOrderPreviewTests.cs EditMode results | Comparator boundary behavior |
| Assembly and asset import | Preview forwards to runtime and the fixture calls the preview through the existing assembly references. Each script imports with its distinct fresh two-line companion. | GATE Compile and EditMode, metadata and forwarding inspection | Runtime, Editor and test script assets and assembly contract |
| Ownership | Ordering consumes supplied values and has no recording, reward or clock side effects. | Changed-path and runtime source inspection | Read-only UI ordering contract |

## Tests

- Implement `MoreCompletedRooms_RankFirst`, `EqualRooms_HigherPointsRankFirst`, `EqualRoomsAndPoints_ShorterDurationRanksFirst`, `EqualNumericKeys_OrdinalIdRanksFirst`, `IdenticalKeys_CompareEqual` and `ExtremeNumericValues_PreserveOrder` under those exact names per Lessons item 15. Call the preview in every test. Assert the comparison sign for both operand orders for unequal cases and zero for equal keys. Use self-contained samples and cover silent misranking and essential result cases under Architecture §10.1. Run all cases without skips, environment gates or wall-clock waits.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit code zero and `ALL: PASS`. Derive expected check counts from the runner's configured checks list.
- The controller owns GATE verification, including Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect clean import and compilation with zero new warnings and the inherited EditMode suite and every named case discovered and passing on the exact candidate SHA.
- Require human visual acceptance for any appearance or feel change, with a screenshot or video. For any such acceptance row, use 'pending human playtest' in both proof columns. This slot's callable preview and runtime comparison introduce no rendered UI or feel change. Visual and Android build evidence are inapplicable.
- Report changed files, commands and actual results, test counts and durations, added and deleted lines, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/DailyChallengeResultOrder.cs` | +86 -0 | budget 86
- `Assets/_Sandspire/Runtime/UI/Screens/DailyChallengeResultOrder.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/DailyChallengeResultOrderPreview.cs` | +30 -0 | budget 30
- `Assets/_Sandspire/Editor/DailyChallengeResultOrderPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DailyChallengeResultOrderPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DailyChallengeResultOrderPreviewTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity 6000.6.10f1 (40e81493c67d) BCL and built-in `com.unity.test-framework@1.8.0` with built-in `com.unity.ext.nunit@2.1.0` through existing references. Add each companion with exactly two lines, `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZU consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota. If a new edge is discovered, report its source, target, consuming row, prerequisite and proposed quota to the controller before editing. Any newly required edge needs controller-approved reservation coverage for the allowlist, regenerated outputs and refreshed fingerprints, with the PR-006E dependency and approved policy recorded where applicable. No migrations or generated outputs are expected in this reservation.

Architecture §1 caps pure logic and Editor tools at 350 lines per file, Unity adapters and MonoBehaviours at 250, and C# tests at 400. Methods have at most 40 lines and four parameters. Use at most one public and three nonpublic top-level types per file, 12 fields per class or 20 in logic-free DTOs or records, five constructor dependencies, 10 public methods per class, three levels of nesting, cyclomatic complexity of 10, cognitive complexity of 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the overall delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three implementation scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
