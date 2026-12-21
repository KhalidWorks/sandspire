# PR-014ZT — UI / Skills

<!-- Controller spec SHA-256: d65a4911cb2ceca3bc508df4ea51a154660339f925f9005ecd6841e0ea7ee298 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement the GDD §11.5 skill-choice tap gate in `Sandspire.UI`. On each panel opening, record the caller-supplied unscaled elapsed timestamp. Compare the original touch-start timestamp on the same monotonic timeline against that opening. Accept an otherwise eligible tap when its start is at least 350 ms after the current opening. A touch already down on open or begun during the lockout remains blocked even if released after the threshold. Reopening starts a fresh lockout. Use exact millisecond boundary semantics.

Keep the gate outside simulation under GDD §14.2, Architecture §§2–4 and the elapsed-time ownership contract in `docs/CONTRACTS.md`. The caller supplies timing and touch provenance. The gate owns the timing decision only. Exclude input capture and gesture recognition, panel/card rendering, long-press behavior, pause wiring, skill selection and granting, save or migration changes, scene and asset wiring, tracked generated outputs, cloud CI and workflows.

Use C# integral millisecond arithmetic and comparisons with the Unity .NET BCL `System.Int64` and `System.Boolean`. Use UTF `NUnit.Framework.TestAttribute`, `Assert.That`, `Is.True` and `Is.False`. Unity engine and Editor built-ins are available through existing assemblies. This logic needs no engine clock, CLI, serialization, structural validation, source parsing or file I/O. Reuse the existing `Sandspire.UI`, `Sandspire.Editor` and `Sandspire.Tests.Editor` asmdefs. Follow the delegation pattern of `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` (`RoomRecordGapPreview.Evaluate`). The thin Editor preview delegates to the runtime gate and exposes only Editor-owned or BCL types to tests. Reuse `TestAssemblyReferenceAllowlist.Entries` and `FoundationLayout.ExternalReferences` in the corresponding files under `Assets/_Sandspire/Editor/Generators/`.

## Dependencies

- The PR-014ZT plan row declares no predecessor. Reuse existing Tests.Editor and UTF infrastructure from PR-006EC and the Editor edge registered by PR-006EAAA against PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/SkillChoiceTouchGate.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/SkillChoiceTouchGate.cs.meta`
- `Assets/_Sandspire/Editor/SkillChoiceTouchGatePreview.cs`
- `Assets/_Sandspire/Editor/SkillChoiceTouchGatePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SkillChoiceTouchGatePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SkillChoiceTouchGatePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Early start and late release | `TouchStartedAt349Ms_RejectsAfterThreshold` rejects a touch started 349 ms after opening and released after 350 ms. | SkillChoiceTouchGatePreviewTests.cs EditMode results | Tap timing contract |
| Inclusive boundary | `TouchStartedAt350Ms_Accepts` accepts a fresh touch started exactly 350 ms after a nonzero opening timestamp. | SkillChoiceTouchGatePreviewTests.cs EditMode results | Tap timing contract |
| Touch held on open | `TouchAlreadyDownOnOpen_RejectsAfterThreshold` rejects a touch started before opening and released after the lockout. | SkillChoiceTouchGatePreviewTests.cs EditMode results | Touch provenance contract |
| Reopening | `PanelReopened_RestartsTouchLockout` uses the same gate across openings and verifies that a touch eligible under the first opening is blocked under the second, and a fresh touch at the second opening plus 350 ms is accepted. | SkillChoiceTouchGatePreviewTests.cs EditMode results | Panel lifecycle contract |
| Assembly and import | Runtime gate compiles in UI, preview in Editor and tests in Tests.Editor. Each added script imports with a distinct fresh two-line companion. | GATE Compile and metadata inspection | Three scripts and three metadata assets, existing assembly contract |
| Appearance and feel in the integrated panel | pending human playtest | pending human playtest | Skill-choice panel and touch feel |

## Tests

- Implement `TouchStartedAt349Ms_RejectsAfterThreshold`, `TouchStartedAt350Ms_Accepts`, `TouchAlreadyDownOnOpen_RejectsAfterThreshold` and `PanelReopened_RestartsTouchLockout` with these exact names per Lessons item 15. Drive runtime logic through the thin Editor preview using self-contained timestamps and always-enabled cases. Cover silent accidental selections and essential gameplay timing under Architecture §10.1. Use no wall-clock waits or automated appearance or feel assertions.
- The writer runs applicable sandbox checks including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful import and compilation, zero new warnings and fresh EditMode results on the exact candidate SHA with all named and inherited cases passing.
- Require human visual acceptance with screenshot or video on Android when the panel is wired. Check appearance and tap feel, including holding through open and tapping again after the lockout. This foundation slot supplies a code-only preview, so the integrated playtest remains pending.
- Report changed files, commands and actual results, test counts and duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/SkillChoiceTouchGate.cs` | +68 -0 | budget 68
- `Assets/_Sandspire/Runtime/UI/Screens/SkillChoiceTouchGate.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/SkillChoiceTouchGatePreview.cs` | +48 -0 | budget 48
- `Assets/_Sandspire/Editor/SkillChoiceTouchGatePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SkillChoiceTouchGatePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SkillChoiceTouchGatePreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d), built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency through existing references. Package and lock edits are excluded. Each companion consists of `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. Generated outputs and migrations are outside this slot.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZT uses the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge (35-line registered quota, zero edit lines for this slot) and the existing production `Sandspire.Editor` → `Sandspire.UI` edge. If implementation reveals a new direct test edge, report its source, target, consuming row, PR-006E prerequisite and proposed quota to the controller for a plan revision before editing. Any authorized revision must reserve the policy edit, regenerated outputs and updated fingerprints together.

Architecture §1 caps pure logic and Editor tool files at 350 lines each, Unity adapters and MonoBehaviours at 250 and C# tests at 400. Cap functions at 40 lines and four parameters. Apply the other §1 limits, including one public and up to three nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs or records), five constructor dependencies, 10 public methods, three nesting levels, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap includes all additions and deletions in code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the full delivery exceeds 800 changed lines.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. The controller verifies compilation and passing inherited EditMode tests on the reverted candidate.
