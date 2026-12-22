# PR-014ZAL — Economy / Rewards

<!-- Controller spec SHA-256: c8bc840881efee52e7bd0d7a933951b7ae740899e7016e24dd2c0fc0494d869b -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimates 120 code lines and 105 test lines.

## Scope

Implement the GDD §9.4 summoned-defeat gold guard in `SummonedDefeatGoldAdmission`. Accept two caller-supplied facts in memory: whether the authoritative defeat source identifies the defeated enemy as summoned and whether the proposed gold is already budgeted for the room. Reject standalone gold attributed to a summoned enemy. A summoned defeat with room-budgeted gold and an ordinary defeat with standalone gold both pass this guard. Derive neither fact from enemy names, presentation, or the proposed amount.

Return the Boolean decision for EconomyService to consume. A pass permits further reward evaluation. Under GDD §§9.4 and 14.2 and ADR-0001 (`docs/CONTRACTS.md` §§1–2 and 4), EconomyService owns amount calculation and RewardLedger owns idempotent commitment and grant events. This slice excludes service wiring, defeat tracking, budget calculation, balance or ledger writes, reward keys and events, tuning, content, scenes, saves, player-facing UI, package changes, cloud CI and workflows.

Follow Architecture §§3–4 for dependency direction. Exercise the runtime rule through `SummonedDefeatGoldAdmissionPreview`, a thin Editor-only forwarder with Boolean inputs and output so Tests.Editor only names Editor types. Follow the existing forwarding pattern in `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs` (`EquipmentSlotAdmissionPreview.AllowsEquip`). Reuse `Sandspire.Economy`, `Sandspire.Editor` and `Sandspire.Tests.Editor` from their existing asmdefs and `Invoke-EditMode` in `tools/build/build.ps1`. Use C# Boolean operators and the BCL `System.Boolean` type for the domain decision and UTF's bundled NUnit `TestAttribute`, `Assert.That`, `Is.True` and `Is.False` for EditMode assertions.

## Dependencies

- The PR-014ZAL plan row declares no predecessor PRs. It is gated by `phase.contracts` and relies on the existing Economy, Editor and Tests.Editor assembly graph and pinned UTF.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Economy/Core/SummonedDefeatGoldAdmission.cs`
- `Assets/_Sandspire/Runtime/Features/Economy/Core/SummonedDefeatGoldAdmission.cs.meta`
- `Assets/_Sandspire/Editor/SummonedDefeatGoldAdmissionPreview.cs`
- `Assets/_Sandspire/Editor/SummonedDefeatGoldAdmissionPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SummonedDefeatGoldAdmissionPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SummonedDefeatGoldAdmissionPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Summoned standalone gold | `SummonedStandaloneGold_IsRejected` observes false through the preview. | EditMode XML for `SummonedDefeatGoldAdmissionPreviewTests` | EconomyService gold admission contract |
| Summoned room-budgeted gold | `SummonedRoomBudgetedGold_IsAdmitted` observes true through the preview. | EditMode XML for `SummonedDefeatGoldAdmissionPreviewTests` | Room-budgeted gold admission contract |
| Ordinary defeat | `OrdinaryStandaloneGold_IsAdmitted` observes true through the preview. | EditMode XML for `SummonedDefeatGoldAdmissionPreviewTests` | Ordinary defeat gold admission contract |
| Ownership and assembly boundary | The guard returns only a decision from the two authoritative inputs. The preview delegates directly and the existing graph suffices. | GATE source inspection and assembly dependency check | EconomyService and RewardLedger contracts, Economy and Editor assemblies |
| Script metadata | Each new script has a standard two-line companion with a fresh unique GUID. | GATE metadata inspection | Three script assets and their companions |
| Appearance and feel at playable integration | pending human playtest | pending human playtest | Player-facing gold feedback when the rule is wired into gameplay |

## Tests

- Under Architecture §10.1, exercise the silent currency failure and essential admission cases through the preview in `Assets/_Sandspire/Tests/Editor/SummonedDefeatGoldAdmissionPreviewTests.cs`. Implement `SummonedStandaloneGold_IsRejected`, `SummonedRoomBudgetedGold_IsAdmitted` and `OrdinaryStandaloneGold_IsAdmitted` exactly as named. Use self-contained inputs and standard EditMode discovery. Expect each case to pass with zero skips, environment gates or timed waits.
- The writer runs applicable sandbox checks including `git diff --check`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py`. Expect a clean diff check, passing assembly and generated inventory checks and `ALL: PASS`. Derive expected check counts from the runner's checks list. Any separately authorized change to the runner's checks requires updating and running both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The controller owns GATE verification, including Unity acceptance. Use `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment with the pinned Editor. Expect clean compilation, zero new warnings and a passing ordinary EditMode suite. Retain fresh XML and Editor logs for the exact candidate with each named case discovered and passed.
- Require human visual acceptance of reward feedback and hands-on acceptance of feel at playable integration. Defeat a summoned and an ordinary enemy and complete the room. Check that standalone gold feedback is absent for the summon and room-budgeted rewards remain visible when earned. Capture a screenshot or video for visual changes. This code-only foundation slice has no playable appearance or feel change and requires no Android build evidence.
- Report changed files, additions and deletions, commands and actual outputs, test counts, results, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Economy/Core/SummonedDefeatGoldAdmission.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/Features/Economy/Core/SummonedDefeatGoldAdmission.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/SummonedDefeatGoldAdmissionPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/SummonedDefeatGoldAdmissionPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SummonedDefeatGoldAdmissionPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SummonedDefeatGoldAdmissionPreviewTests.cs.meta` | +2 -0 | budget 2

Use C# 9 block-scoped namespaces under the approved C# namespace ADR. Unity 6000.6.10f1 (40e81493c67d) supplies built-in `com.unity.test-framework` 1.8.0 with locked `com.unity.ext.nunit` 2.1.0 in Tests.Editor. Unity built-ins are permitted within existing assembly permissions. Economy Core requires only pure C# and the BCL and keeps `noEngineReferences`. Use the standard Unity script metadata format with exactly `fileFormatVersion: 2` and a `guid:` line in each companion. Preserve existing GUIDs and generate fresh GUIDs at authoring time outside simulation. CLI parsing, serialization, structural validation, source parsing and file I/O are outside the guard and preview. Reuse existing verification tooling. Migration and generated-output changes are both zero.

Reuse `Sandspire.Tests.Editor` → `Sandspire.Editor` and `Sandspire.Editor` → `Sandspire.Economy`. This slot reserves zero new internal test edges and zero reference-change lines. Internal test references and their quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. External references belong in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If a new edge is discovered, report its consumer, target, consuming row and quota to the controller for a revised reservation before editing references. Any authorized revision must account for the PR-006E policy, regenerated outputs with companion metadata, and updated fingerprints.

Architecture §1 ceilings are 350 lines for the pure logic file, 250 for the Editor adapter, and 400 for the C# test file. Each function has at most 40 lines and four parameters. Nesting depth is at most three, cyclomatic complexity at most 10 and cognitive complexity at most 15. Apply the remaining Architecture §1 type limits and tighter per-file budgets above.

Count additions plus deletions across code, tests, metadata and the verified controller-rendered task spec toward the 800-changed-line PR cap. Count binary or mode-only changes as zero lines. The controller calculates the rendered spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the PR cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the delivery together, removing the runtime guard, Editor preview, EditMode tests and all three companions. Run `git diff --check` and `python tools/ci/run_all.py`. Expect a clean diff check and `ALL: PASS`. The controller verifies compilation and the remaining EditMode suite in the authorized Unity environment.
