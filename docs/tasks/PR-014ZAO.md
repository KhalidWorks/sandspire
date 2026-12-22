# PR-014ZAO — Rooms / Editor

<!-- Controller spec SHA-256: fd78b1252984d0184971d8b10771349b810cd9b16e217398a4d0aea55f78de4e -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `TowerObjectiveAllowlistAudit.Audit` as a read-only Editor audit for GDD §6.5. Accept typed, supplied metadata consisting of a mapping from tower ID to allowed objective IDs and an ordered list of rooms, each with an explicit room ID, tower ID and ordered objective IDs. Compare IDs by exact ordinal identity. For a tower with an allowlist, return a finding with room ID and objective ID for every disallowed objective occurrence. A supplied empty allowlist rejects every objective. For a tower with no entry, return a separate missing-allowlist finding with room ID and tower ID, once for that room even if it has no objectives. Keep both result lists in input order and leave the supplied metadata untouched.

Follow `docs/CONTRACTS.md` §§2–3 (ADR-0001) for stable content IDs and content ownership, and Architecture §§3, 5 and 10.1 for Editor boundaries and semantic content checks. The caller supplies the §6.5 policy and room metadata. Exclude hard-coded tower policy, inference from room ID prefixes, live content or schema edits, generation and pipeline integration, runtime objective evaluation, save changes, scenes, UI, Android builds and cloud CI or workflow changes.

Use C# value tuples and `IReadOnlyList<T>` for typed input and findings, and .NET BCL `Dictionary<TKey,TValue>.TryGetValue`, `HashSet<T>.Contains` using `StringComparer.Ordinal` on the audit’s tower dictionary and objective sets, and `List<T>.Add` for ordered accumulation. Reuse the typed scan pattern of `OrdinaryRoomWaveCountAudit.Audit` in `Assets/_Sandspire/Editor/OrdinaryRoomWaveCountAudit.cs` and the ordinary NUnit fixture pattern in `Assets/_Sandspire/Tests/Editor/OrdinaryRoomWaveCountAuditTests.cs` (`MixedWaveCounts_ReportsOnlyFailingRoomIdsInInputOrder`). Use UTF and its pinned NUnit APIs `[Test]`, `Assert.That`, `Is.EqualTo` and `Is.Empty`. Reuse the existing `Sandspire.Editor` and `Sandspire.Tests.Editor` asmdefs for Unity's built-in script import and ordinary EditMode discovery. The typed boundary requires no UnityEngine or UnityEditor calls, CLI parsing, serialization, structural validation, source parsing or file I/O.

## Dependencies

- The PR-014ZAO plan row lists no prerequisite PRs. The base revision supplies `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef`, `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, the existing internal Tests.Editor → Editor grant and pinned UTF.

## Allowed paths

- `Assets/_Sandspire/Editor/TowerObjectiveAllowlistAudit.cs`
- `Assets/_Sandspire/Editor/TowerObjectiveAllowlistAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/TowerObjectiveAllowlistAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/TowerObjectiveAllowlistAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Tower isolation | `CrossTowerObjectives_ReportsOnlyDisallowedRoomObjectivePairs` verifies that each room uses its tower's policy and reports the exact disallowed pairs in input order. | GATE EditMode XML for TowerObjectiveAllowlistAuditTests.cs | GDD §6.5 objective compatibility contract |
| Missing tower policy | `MissingTowerAllowlist_ReportsRoomAndTowerIds` verifies a separate finding per affected room, including a room without objectives. | GATE EditMode XML for TowerObjectiveAllowlistAuditTests.cs | Missing allowlist diagnostic contract |
| Empty policy | `EmptyTowerAllowlist_ReportsEveryObjectiveAsDisallowed` verifies that an existing empty policy yields objective findings and no missing-policy finding. | GATE EditMode XML for TowerObjectiveAllowlistAuditTests.cs | Supplied allowlist contract |
| Editor boundary and metadata | Both scripts compile in the existing assemblies and have distinct, fresh two-line metadata companions. | GATE Compile, dependency checks and metadata inspection | Editor audit and fixture scripts and their Unity metadata |
| Appearance and feel if changed | pending human playtest | pending human playtest | Visual acceptance applies to appearance or feel changes. This slice changes no scene or presentation assets. |

## Tests

- Per Architecture §10.1 and Lessons items 14–15, implement the following exact ordinary EditMode test names in `TowerObjectiveAllowlistAuditTests.cs`. Use self-contained synthetic gameplay metadata, with no skips or environment gates.
  - `CrossTowerObjectives_ReportsOnlyDisallowedRoomObjectivePairs` uses two known towers with different allowed objectives. Verify that the same objective passes for its allowed tower and fails for the other, that case variants fail exact matching, and that all and only the failing room and objective pairs appear in input order. Expect no missing-policy findings.
  - `MissingTowerAllowlist_ReportsRoomAndTowerIds` includes a known-tower control and rooms from an unknown tower, with and without objectives. Expect exact room and tower pairs in room order and no disallowed-objective findings.
  - `EmptyTowerAllowlist_ReportsEveryObjectiveAsDisallowed` supplies an empty list for a known tower and expects each supplied objective to appear as a room and objective pair, with no missing-policy findings.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized environment under `docs/ADR/hosted-unity-editmode.md`. Expect compilation and a passing full EditMode suite with each named method discovered and passing in fresh XML for the candidate SHA.
- Require human visual acceptance with a screenshot or video for any appearance or feel change. A human playtest and Android evidence do not apply to this Editor-only audit.
- Report files, commands and actual results, test counts and duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/TowerObjectiveAllowlistAudit.cs` | +118 -0 | budget 118
- `Assets/_Sandspire/Editor/TowerObjectiveAllowlistAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/TowerObjectiveAllowlistAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/TowerObjectiveAllowlistAuditTests.cs.meta` | +2 -0 | budget 2

Use pinned Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` and `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json` under `docs/DEPENDENCIES.md` §§3, 5–7. Use the existing authorized package paths and refs, C# and permitted .NET BCL built-ins. Follow `docs/ADR/ADR-csharp9-block-namespaces.md`. Give both scripts two-line companions with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`, preserving existing GUIDs. This slot budgets zero migrations and generated-output changes.

Put internal test assembly references and their quotas, including newly discovered edges, in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`). External references stay in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Reuse the existing Tests.Editor → Editor edge recorded for PR-006EAAA with quota 35 and baseline PR-006EAA. This reservation adds zero edges and budgets zero policy-change lines. If an additional internal edge is discovered, report its consumer, target, consuming row, dependency and proposed quota to the controller before editing. The controller must revise the reservation to cover the allowlist, PR-006E dependency, regenerated outputs and companions, and updated fingerprints under Architecture §3 and `docs/ADR/ADR-test-assembly-references.md`.

Architecture §1 caps Editor code at 350 lines per file and C# tests at 400. Apply at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class.

The 800-changed-line PR cap counts additions plus deletions in code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery would exceed the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert both new scripts and their companions together. Run `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized environment. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
