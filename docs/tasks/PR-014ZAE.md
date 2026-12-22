# PR-014ZAE — Skills / Progression

<!-- Controller spec SHA-256: e4cff563954774358d14bed625819d6038d1f6171d44fa620b3938e973d1f6bc -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimate 120 code lines and 105 test lines.

## Scope

Implement GDD §8.1’s repeat-pick rule in `Sandspire.Skills`. The caller supplies the current level and rarity of an already-owned, stackable skill after a repeat pick is accepted. Return level 2 from level 1 and level 3 from level 2, carrying the supplied rarity through unchanged. Reject level 3 as capped and any level outside 1–3 as invalid. Rejection yields no upgrade, including when level 0 is supplied.

Follow the simulation and state ownership contracts in `docs/CONTRACTS.md` §§1–2 (ADR-0001) and Architecture §§3–4. The transition is deterministic and stateless. Skills / SkillSystem owns the attempt state and any writes. First acquisition, drafting and offer eligibility, rarity selection or weights, instant effects such as S02, effect values, persistence and save encoding, and gameplay or scene wiring are out of scope.

Reuse the existing assembly references in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Follow the scalar boundary pattern in `Assets/_Sandspire/Editor/SkillUpgradeCardPreview.cs` (`SkillUpgradeCardPreview`). The new Editor preview delegates directly to the Skills rule and exposes only C# scalar values across the test boundary. The card preview serves a separate offer contract and remains outside the runtime call path. Reuse `Invoke-EditMode` in `tools/build/build.ps1` for Unity verification.

Use C# integer comparisons and arithmetic for the domain rule and pass rarity through as an opaque value. Use UTF’s NUnit APIs `Test`, `TestCase`, `Assert.That` and `Is.EqualTo` for EditMode checks. The .NET BCL primitive types suffice for the boundary. Unity’s built-in test runner supplies discovery and execution. The scalar preview needs no UnityEngine or UnityEditor API calls.

## Dependencies

- The plan row declares no explicit predecessor. It relies on the base Skills, Editor and Tests.Editor assemblies, the existing PR-006E-series test-reference policy and pinned UTF.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Skills/Core/SkillLevelAdvance.cs`
- `Assets/_Sandspire/Runtime/Features/Skills/Core/SkillLevelAdvance.cs.meta`
- `Assets/_Sandspire/Editor/SkillLevelAdvancePreview.cs`
- `Assets/_Sandspire/Editor/SkillLevelAdvancePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SkillLevelAdvancePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SkillLevelAdvancePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Repeat picks | `RepeatPick_AdvancesToNextLevel` verifies 1 → 2 and 2 → 3. | GATE EditMode XML for SkillLevelAdvancePreviewTests.cs | Attempt skill level transition contract |
| Cap | `CappedLevel_RejectsUpgrade` verifies level 3 yields no upgrade. | GATE EditMode XML for SkillLevelAdvancePreviewTests.cs | Level cap contract |
| Invalid level | `InvalidLevel_RejectsUpgrade` verifies negative, zero and above-cap inputs yield no upgrade. | GATE EditMode XML for SkillLevelAdvancePreviewTests.cs | Repeat-pick input contract |
| Rarity | `ValidUpgrade_PreservesSuppliedRarity` verifies distinct supplied rarity values survive both transitions. | GATE EditMode XML for SkillLevelAdvancePreviewTests.cs | Skill rarity contract |
| Ownership and test route | Tests call the thin preview, which delegates to the runtime rule. The rule calculates a result from its inputs and leaves state writes to SkillSystem. | GATE source and assembly graph checks | Skills ownership contract and Editor test boundary |
| Unity metadata | Each new script has its standard two-line companion with a fresh unique GUID. | GATE metadata diff and generated inventory check | Skills, Editor and Tests.Editor script assets |

## Tests

- Follow Architecture §10.1. Implement and run `RepeatPick_AdvancesToNextLevel`, `CappedLevel_RejectsUpgrade`, `InvalidLevel_RejectsUpgrade` and `ValidUpgrade_PreservesSuppliedRarity` exactly as named, using self-contained cases through the Editor preview. Expect all cases to pass without skips, environment gates or timed waits.
- The writer runs `git diff --check`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py` in the sandbox. Expect clean whitespace, an accepted assembly graph, an intact generated baseline and `ALL: PASS`. Derive expected check counts from the runner’s checks list.
- The controller owns GATE, including Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` through the authorized Unity path. Expect successful compilation and passing ordinary EditMode results, with fresh XML and Editor log for the exact candidate showing all named cases.
- Require human visual acceptance for any appearance or feel change, with a screenshot or video for a visual change. This slice provides only a scalar rule and a nonvisual adapter, so appearance and feel acceptance and Android build evidence are inapplicable.
- Report the files, per-file additions and deletions, commands and actual output, test counts, results, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Skills/Core/SkillLevelAdvance.cs` | +78 -0 | budget 78
- `Assets/_Sandspire/Runtime/Features/Skills/Core/SkillLevelAdvance.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/SkillLevelAdvancePreview.cs` | +38 -0 | budget 38
- `Assets/_Sandspire/Editor/SkillLevelAdvancePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SkillLevelAdvancePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SkillLevelAdvancePreviewTests.cs.meta` | +2 -0 | budget 2

Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md` and pinned Unity 6000.6.10f1 (40e81493c67d). Use the built-in `com.unity.test-framework` 1.8.0 with its pinned `com.unity.ext.nunit` 2.1.0 dependency through the existing Tests.Editor references. .NET BCL APIs are subject to the determinism contract. CLI parsing, serialization, structural validation, source parsing and runtime file I/O are outside scope. Use `fileFormatVersion: 2` and a fresh `guid` in each new companion, preserving existing GUIDs. There are no migrations or generated outputs. Package, Unity settings, cloud CI and workflow edits are outside the reservation.

Reuse `Sandspire.Tests.Editor → Sandspire.Editor → Sandspire.Skills`. The existing direct test edge is recorded in `TestAssemblyReferenceAllowlist.cs` under PR-006EAAA with its shared 35-line quota. This row needs zero new direct test edges and zero reference-policy change lines. Record any newly discovered internal test edge and its quota in `TestAssemblyReferenceAllowlist.cs` only under a controller-approved plan revision that reserves the policy edit and any regenerated outputs, metadata and fingerprints. Report consumer, target, consuming row and quota to the controller before changing the graph. Keep external references in `FoundationLayout.cs`.

Apply Architecture §1 ceilings of 350 lines for pure logic or Editor tools, 250 for a Unity adapter if applicable, and 400 for tests. Per function use at most 40 lines and four parameters, with nesting up to three and cyclomatic and cognitive complexity up to 10 and 15 respectively. Apply the remaining Architecture §1 type limits and the tighter file budgets above. Count additions and deletions across code, tests, metadata and the verified controller-rendered spec toward the 800-changed-line cap. The controller calculates the rendered spec’s contribution. GATE verifies the spec’s pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if delivery would exceed the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation to remove the three scripts and their companions together. Run `git diff --check` and `python tools/ci/run_all.py`. Expect a clean whitespace check and `ALL: PASS`. The controller verifies that Unity compiles and the remaining EditMode suite passes after rollback.
