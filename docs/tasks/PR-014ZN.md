# PR-014ZN — Skills / Editor

<!-- Controller spec SHA-256: 45efd15676d6c641e3afaf357be57f696dc881968862db7e405f95e16a3380fc -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `SkillUpgradeCardPreview` as a read-only Editor projection for one supplied skill card under GDD §§8.1 and 8.4. Take the supplied rarity key, current level, maximum level and authored effect values by level. Return the rarity key unchanged and expose the current and offered levels and their authored effect values where present. Level zero denotes first acquisition, with no current effect and the authored level-one effect offered. For an owned skill below the supplied maximum, preview the current and next authored levels as an upgrade. At the supplied maximum, retain the current effect and return no upgrade, offered level or offered effect. Represent absence explicitly so a legitimate authored zero remains distinguishable. Use the supplied maximum and values directly, without interpolating effects or hard-coding the design example's three levels.

Follow `docs/CONTRACTS.md` §§1–3 and Architecture §§2–3. Skills owns skill levels, eligibility and card drawing. Runs owns run orchestration and restoration of choices. The Editor projection reads caller-supplied inputs without changing them. Exclude eligibility and synergy weighting, drawing and rerolls, runtime effects and progression, card rendering and localization lookup, content or balance changes, scenes, save formats, migrations, generated outputs, cloud CI and workflow changes.

Use Unity's .NET BCL `IReadOnlyList<T>` and its count and indexer for ordered authored values, `Nullable<T>` for optional value types and standard argument exceptions for input guards. Use pinned UTF through `NUnit.Framework` with `[Test]`, `Assert.That` and `Is.EqualTo`. Reuse `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`) and the existing references from `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Unity's built-in Editor and engine references are available through the existing assemblies. The typed projection requires no Unity API calls, CLI, serialization, schema validation, source parsing or file I/O.

## Dependencies

- The PR-014ZN plan row lists no explicit predecessor. Reuse existing Tests.Editor and UTF infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/SkillUpgradeCardPreview.cs`
- `Assets/_Sandspire/Editor/SkillUpgradeCardPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SkillUpgradeCardPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SkillUpgradeCardPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| First acquisition | `UnownedSkill_OffersAuthoredLevelOneAsAcquisition` verifies the acquisition state, absent current effect, offered level one and its authored effect, and the unchanged rarity key. | `SkillUpgradeCardPreviewTests.cs` EditMode results | Editor preview contract |
| Final upgrade | `PenultimateSkill_OffersAuthoredFinalLevelAsUpgrade` verifies the upgrade state, exact current and final authored effects and levels, and the unchanged rarity key at a supplied maximum other than three. | `SkillUpgradeCardPreviewTests.cs` EditMode results | Editor preview contract |
| Already maxed | `MaxedSkill_KeepsCurrentEffectAndOffersNoUpgrade` verifies that the maximum-level effect and rarity key are retained and the offer is absent. | `SkillUpgradeCardPreviewTests.cs` EditMode results | Editor preview contract |
| Editor assemblies and metadata | Both scripts compile in their existing Editor assemblies. Both new companions have exactly two lines and distinct fresh GUIDs. | GATE Compile and metadata inspection | Two script assets and their companions, existing assembly contract |

## Tests

- Implement `UnownedSkill_OffersAuthoredLevelOneAsAcquisition`, `PenultimateSkill_OffersAuthoredFinalLevelAsUpgrade` and `MaxedSkill_KeepsCurrentEffectAndOffersNoUpgrade` under those exact names per Lessons item 15. Use self-contained fixtures with distinct, nonuniform authored effect values. Include an authored zero to distinguish a value from absence. Run every case without skips or environment gates. Test these silent output failures and essential skill cases under Architecture §10.1.
- From the candidate root the writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace and exit 0 with `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful import and compilation, zero new warnings, passing inherited cases and each named case discovered and passing in EditMode for the candidate SHA.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. This data-only projection has no visual surface and needs no Android run. Apply visual acceptance when a later card UI renders these values.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/SkillUpgradeCardPreview.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/SkillUpgradeCardPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SkillUpgradeCardPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SkillUpgradeCardPreviewTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity 6000.6.10f1 (40e81493c67d) and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency through the existing references. Package and lock edits are excluded. Use the approved APIs and built-ins for generic work. Create standard two-line companions with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges, under `docs/ADR/ADR-test-assembly-references.md`. Keep external references in `FoundationLayout.cs`. PR-014ZN reuses the `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota. If a new edge is required, give the controller its source, target, consuming row, prerequisite and proposed quota before editing outside the slot. A revised reservation must account for the policy edit, regenerated outputs and refreshed fingerprints together.

Architecture §1 caps the Editor tool at 350 lines and the C# test file at 400 lines. Methods are capped at 40 lines and four parameters. Each file may have one public and up to three nonpublic top-level types. Limit fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use C# 9 block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across implementation, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the overall cap would be exceeded.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert both scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass, with the reverted fixture absent.
