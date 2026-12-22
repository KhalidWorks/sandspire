# PR-014ZAN — Economy / Upgrades

<!-- Controller spec SHA-256: b75ff724f39419e7c57d4c9a6af4f1bda2c166140d79f6d9b0d6b168ed1cc1c6 -->

Foundation · Plan gate `phase.contracts` · Writer Terra 6.2 · Estimates 120 code and 105 tests.

## Scope

Implement a pure Boolean eligibility rule in `Sandspire.Economy` for Caravan Gold (GDD §9.5). Accept a caller-supplied reward category and currency. Return true only for the explicit room category with gold. Return false for first-clear rewards, gems, unrelated categories such as mission rewards, and unrecognized inputs. GDD §§9.1–9.4 distinguish currency, room rewards and the separate first-clear grant. The caller classifies each grant, including when room and first-clear rewards arise from the same completion.

Reuse `RewardKind` from `Assets/_Sandspire/Runtime/Contracts/RewardKind.cs` for the currency input. Define the category as a narrowly scoped enum nested in `CaravanGoldBonusScope`. Use C# enum equality and Boolean conjunction. Reuse the direct forwarding pattern of `EquipmentSlotAdmissionPreview.AllowsEquip` in `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs`. The thin Editor preview translates Editor-owned inputs to runtime categories and `RewardKind` and forwards the Boolean result from the runtime rule. Keep classification logic in Economy. Keep the preview API free of Economy and Contracts types so the tests only need their existing Editor reference.

Use pinned UTF's `NUnit.Framework` APIs `[Test]`, `Assert.That`, `Is.True` and `Is.False`, and Unity's built-in script import and EditMode discovery. Use the existing local checker for source and structural checks. The implementation requires no UnityEngine or UnityEditor calls, additional .NET BCL APIs, CLI parsing, serialization, source parsing or file I/O.

Follow the determinism, state ownership and event contracts in `docs/CONTRACTS.md` §§1, 2 and 4 (ADR-0001) and assembly boundaries in Architecture §§3–4. Progression owns purchased upgrades and rates. Reward producers own classification and base amounts, and EconomyService and RewardLedger own balance changes and idempotent transactions. Applying rates, calculating or rounding amounts, wiring live grants, publishing events, changing saves or content, and adding presentation, cloud CI or workflow changes are outside this slice.

## Dependencies

- The PR-014ZAN plan row declares no prerequisite PRs. Reuse the base Economy, Contracts, Editor and Tests.Editor assemblies and pinned UTF, including the existing Tests.Editor → Editor edge from PR-006EAAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Economy/Core/CaravanGoldBonusScope.cs`
- `Assets/_Sandspire/Runtime/Features/Economy/Core/CaravanGoldBonusScope.cs.meta`
- `Assets/_Sandspire/Editor/CaravanGoldBonusScopePreview.cs`
- `Assets/_Sandspire/Editor/CaravanGoldBonusScopePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/CaravanGoldBonusScopePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/CaravanGoldBonusScopePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Room gold | `RoomGold_IsEligible` returns true for a room grant in gold. | `CaravanGoldBonusScopePreviewTests.cs`, GATE EditMode XML | Room reward eligibility contract |
| First-clear gold | `FirstClearGold_IsIneligible` returns false for a first-clear grant in gold. | `CaravanGoldBonusScopePreviewTests.cs`, GATE EditMode XML | First-clear reward eligibility contract |
| Gems | `RoomGems_AreIneligible` returns false for a room grant in gems. | `CaravanGoldBonusScopePreviewTests.cs`, GATE EditMode XML | Gem reward eligibility contract |
| Unrelated gold | `MissionGold_IsIneligible` returns false for a mission grant in gold. | `CaravanGoldBonusScopePreviewTests.cs`, GATE EditMode XML | Mission reward eligibility contract |
| Assembly and script assets | Preview delegates to the pure rule, and each new script compiles in its existing assembly and has a fresh two-line companion. | GATE Compile, source diff and metadata inspection | Economy rule, Editor preview, EditMode fixture and three script companions |
| Appearance and feel if changed | pending human playtest | pending human playtest | Visual acceptance applies to appearance or feel changes. This slice affects no presentation assets, scenes or save formats. |

## Tests

- Under Architecture §10.1 and Lessons items 14–15, use self-contained inputs to test silent reward eligibility failures and the essential positive case through the Editor preview. Implement these exact method names in `CaravanGoldBonusScopePreviewTests.cs`.
  - `RoomGold_IsEligible` expects true for room and gold.
  - `FirstClearGold_IsIneligible` expects false for first-clear and gold.
  - `RoomGems_AreIneligible` expects false for room and gems.
  - `MissionGold_IsIneligible` expects false for mission and gold.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect no whitespace errors, exit zero and `ALL: PASS`. Derive expected check counts from the configured checks list. If an authorized change alters the runner's checks, update and run both aggregate tests locally with `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py`. Expect both to pass.
- The controller owns GATE verification, including Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment per `docs/ADR/hosted-unity-editmode.md`. Expect clean compilation and a passing full EditMode suite. Verify discovery and passing results for each named method in fresh XML for the candidate SHA.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. The code-only preview calls for neither automated visual tests nor Android evidence.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Economy/Core/CaravanGoldBonusScope.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/Features/Economy/Core/CaravanGoldBonusScope.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/CaravanGoldBonusScopePreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/CaravanGoldBonusScopePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/CaravanGoldBonusScopePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/CaravanGoldBonusScopePreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt`, built-in `com.unity.test-framework@1.8.0` and built-in `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json`. Use existing package and assembly paths, permitted .NET BCL APIs subject to Lessons item 3, and C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`. Keep Economy engine-free. Use approved APIs for generic work. If an unmet capability blocks the pinned contract, stop before editing and report the needed library, capability and consuming runtime in the requested `NEEDS_LIBRARY` form.

Write exactly two lines per new script companion, `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations or generated-output changes.

Reuse Economy → Contracts, Editor → Economy, Editor → Contracts and Tests.Editor → Editor. Internal direct test references and their quotas, including newly discovered edges, belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`). External references stay in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). This reservation has zero new edges and a zero-line policy quota. If a new edge is discovered, give the controller the source, target, consuming row, PR-006E dependency and proposed quota for a reservation revision before any policy edit. The revised row must cover the policy entry, regenerated outputs and updated fingerprints together under Architecture §3 and `docs/ADR/ADR-test-assembly-references.md`.

Architecture §1 limits pure C# logic and Editor tools to 350 lines per file, Unity adapters to 250 and C# tests to 400. Observe the 40-line and four-parameter method limits, one public and up to three nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs or records), five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `git diff --check` and `python tools/ci/run_all.py`, then have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect clean whitespace and all configured checks and remaining EditMode tests to pass with the reverted fixture absent.
