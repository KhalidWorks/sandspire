# PR-014ZAD — Runs / Endless

<!-- Controller spec SHA-256: 9f6edea2e65ba321a03a8aaff62464ebc448a9bbc2b31da796df82ff51c7a055 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement the Endless skill choice cadence in GDD §5.7 as a pure Runs rule. `EndlessSkillMilestone.IsEligible(int previousCompletedRooms, int currentCompletedRooms)` returns true only for two nonnegative totals where the current total advances by exactly one and reaches a positive multiple of three. An unchanged total, a negative total, a decrease or a jump of two or more returns false. Preserve this behavior across the full `int` range without overflow.

Under `docs/CONTRACTS.md` §§1–2 (ADR-0001) and Architecture §§3–4, the caller supplies both totals for the same Endless attempt. The helper returns eligibility for RunManager to consume. RunManager owns when to request and handle offers, and RoomManager retains ownership of room completion. RunManager wiring, offer generation and selection, rewards, unlocks, room generation, scoring, Daily Challenge, leaderboards, persistence, scenes, player-facing UI and cloud CI or workflow changes are outside this slice.

Use C# `int`, `bool`, comparison and remainder operators and safe widening to `long` for the transition check. Use the BCL constants `int.MinValue` and `int.MaxValue` for boundary fixtures. Use pinned UTF's `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That`, `Is.True` and `Is.False`. Use Unity's existing script import and EditMode discovery. The preview requires no UnityEngine or UnityEditor API calls. Typed inputs require no CLI parsing, serialization, structural validation, source parsing or file I/O.

Reuse the direct-forwarding pattern in `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` (`RoomRecordGapPreview.Evaluate`). `EndlessSkillMilestonePreview.Evaluate` takes the same two integers and directly returns the runtime result. Reuse the `Sandspire.Editor` → `Sandspire.Runs` reference in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef`, the `Sandspire.Tests.Editor` assembly in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, `TestAssemblyReferenceAllowlist.Entries` and `FoundationLayout.ExternalReferences`. Tests call the preview through the existing Editor edge.

## Dependencies

- `docs/PR_PLAN.md` lists no prerequisite PR for PR-014ZAD. Its base supplies the existing Runs and Editor assemblies, the PR-006EAAA test edge and pinned UTF wiring.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Runs/Core/EndlessSkillMilestone.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/EndlessSkillMilestone.cs.meta`
- `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs`
- `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/EndlessSkillMilestonePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/EndlessSkillMilestonePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Milestone cadence | `FirstMilestone_IsEligible` verifies 2 → 3 and `SecondMilestone_IsEligible` verifies 5 → 6. `NonMilestoneCompletion_IsIneligible` verifies 0 → 1 and 3 → 4. | `EndlessSkillMilestonePreviewTests.cs` EditMode XML | Runs eligibility contract |
| Unchanged totals | `UnchangedTotal_IsIneligible` verifies 0 → 0 and 3 → 3. | `EndlessSkillMilestonePreviewTests.cs` EditMode XML | RunManager offer eligibility |
| Invalid transitions | `InvalidTransition_IsIneligible` verifies negative inputs, rollback, a skipped completion ending on a milestone and integer extremes. | `EndlessSkillMilestonePreviewTests.cs` EditMode XML | Runs input contract |
| Editor and asset boundaries | The preview forwards to the pure runtime helper. All three scripts compile in their existing assemblies and have distinct fresh two-line metadata companions. | GATE Compile, source diff and metadata inspection | Runs script, Editor preview, Editor fixture and their metadata |
| Appearance and feel if changed | pending human playtest | pending human playtest | Visual acceptance applies to appearance or feel changes. This slice adds no scene or presentation assets. |

## Tests

- Per Architecture §10.1 and Lessons item 15, implement these exact EditMode methods in `EndlessSkillMilestonePreviewTests.cs` with self-contained inputs through the preview.
  - `FirstMilestone_IsEligible` and `SecondMilestone_IsEligible` expect true for 2 → 3 and 5 → 6 respectively.
  - `NonMilestoneCompletion_IsIneligible` expects false for 0 → 1 and 3 → 4.
  - `UnchangedTotal_IsIneligible` expects false for 0 → 0 and 3 → 3.
  - `InvalidTransition_IsIneligible` expects false for −1 → 0, 0 → −1, 4 → 3, 1 → 3, `int.MinValue` → `int.MaxValue` and `int.MaxValue` → `int.MinValue`.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment under `docs/ADR/hosted-unity-editmode.md`. Expect compilation and a passing EditMode suite with all named methods and parameterized cases discovered, executed and passing in fresh XML for the candidate SHA.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. Visual tests, human playtest and Android evidence are inapplicable to the pure rule and typed preview shipped here.
- Report changed files, commands and actual outputs, test counts, results and durations, added and deleted lines, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Runs/Core/EndlessSkillMilestone.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/Features/Runs/Core/EndlessSkillMilestone.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/EndlessSkillMilestonePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/EndlessSkillMilestonePreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with built-in `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json`. Use the existing package and assembly references, C# and permitted BCL built-ins for the typed checks. The runtime helper stays engine-free and deterministic under `docs/CONTRACTS.md` §1 and Lessons item 3. Use block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

Each new script gets a standard two-line companion with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations, generated-output changes and assembly graph changes.

Internal direct test references and their quotas belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. PR-014ZAD reuses `Sandspire.Tests.Editor` → `Sandspire.Editor` with zero new edges and a zero-line policy change quota. If a new direct internal edge is needed, report its consumer, target, row, dependency and proposed quota to the controller before editing. A revised reservation must cover the allowlist, regenerated outputs and updated fingerprints together under Architecture §3 and the test assembly ADR.

Architecture §1 caps pure logic and Editor tools at 350 lines per file and C# tests at 400. Apply at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
