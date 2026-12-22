# PR-014ZAB — Economy / Equipment

<!-- Controller spec SHA-256: 5103d754ae95a55813c3b7b4b60cc36a8da641f7ea79e74970bba099bd4e648c -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimates 120 code lines and 105 test lines.

## Scope

Implement the GDD §9.7 equip request check in pure Economy Core. Take the requested slot, the catalog slot for the same item (absent on a catalog miss), and the authoritative ownership flag for that item. Allow only when ownership is true and the requested and catalog slots are the same supported slot: weapon, armor or amulet. Deny unknown items even when the ownership flag is true, invalid values on either input even when equal, mismatches, and unowned items. Return an allow or deny decision for the inventory owner to apply.

Follow `docs/CONTRACTS.md` (ADR-0001) §§1–3 for determinism, state ownership and catalog authority, and Architecture §§3–4 for assembly boundaries. The evaluator is stateless. Catalog resolution, ownership lookup, inventory mutation, default equipment, purchases and RewardLedger writes, equipment effects, save formats, gameplay wiring, UI, scenes, packages, cloud CI and workflows are outside this slice.

Use C# 9 scalar comparisons and an explicit three-slot domain check. A nullable scalar (`System.Nullable<T>` for a value-type slot) can carry the catalog miss, and a Boolean can carry the decision across assemblies. Use UTF's bundled NUnit `TestCaseAttribute`, `Assert.That` and `Is.EqualTo` for EditMode assertions. Reuse the existing `Sandspire.Economy` assembly in `Assets/_Sandspire/Runtime/Features/Economy/Core/Sandspire.Economy.asmdef`, the references in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, and `Invoke-EditMode` in `tools/build/build.ps1`. There is no existing equip rule to reuse in the Economy base. The thin Editor preview forwards fixture inputs to the production evaluator and returns its decision through an API that exposes only Editor or BCL types. Keep the slot rule in the evaluator.

## Dependencies

- The PR-014ZAB plan row declares no explicit predecessor. It relies on the existing Economy, Editor and Tests.Editor assemblies, the locked UTF package, and the GDD §9.7 contract.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Economy/Core/EquipmentSlotAdmission.cs`
- `Assets/_Sandspire/Runtime/Features/Economy/Core/EquipmentSlotAdmission.cs.meta`
- `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs`
- `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/EquipmentSlotAdmissionPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/EquipmentSlotAdmissionPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Matching owned item | `OwnedMatchingSlot_AllowsEquip` allows each of weapon, armor and amulet. | EditMode XML for the preview fixture | Equip decision contract |
| Cross-slot requests | `OwnedCrossSlot_DeniesEquip` denies all six ordered mismatches among valid slots. | EditMode XML for the preview fixture | Equip decision contract |
| Ownership | `UnownedMatchingSlot_DeniesEquip` denies matching requests for each slot when ownership is false. | EditMode XML for the preview fixture | Inventory ownership contract |
| Catalog miss | `UnknownItem_DeniesEquip` denies an absent catalog slot with a valid request and a true ownership flag. | EditMode XML for the preview fixture | Catalog input contract |
| Invalid slots | `InvalidSlot_DeniesEquip` denies invalid request and catalog values independently and when both carry the same invalid value. | EditMode XML for the preview fixture | Slot input contract |
| Decision boundary | The preview invokes the runtime evaluator, and the evaluator returns a decision without applying it. | GATE source inspection and EditMode compilation | Economy, Editor and inventory owner contracts |
| Assembly and metadata | The existing assembly edges suffice and all three scripts have two-line companions with unique fresh GUIDs. | GATE assembly graph, generated inventory and metadata diff | Three script assets and assembly contracts |
| Appearance and feel | pending human playtest | pending human playtest | Equipment interaction in the first playable integration |

## Tests

- Use self-contained EditMode cases through the preview under Architecture §10.1. Implement `OwnedMatchingSlot_AllowsEquip`, `OwnedCrossSlot_DeniesEquip`, `UnownedMatchingSlot_DeniesEquip`, `UnknownItem_DeniesEquip` and `InvalidSlot_DeniesEquip` exactly as named. Expect all parameterized cases to run and pass without skips, environment gates or timing dependencies.
- The writer runs `git diff --check`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py` in the sandbox. Expect a clean diff check, an accepted assembly graph, a matching generated baseline and `ALL: PASS`. Derive expected check counts from the runner’s checks list. If the runner's checks change in a separately authorized task, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The controller owns GATE verification and Unity acceptance. Use `pwsh -File tools/build/build.ps1 -Mode Tests` through the authorized Unity path, with fresh EditMode XML and Editor log for the exact candidate. Expect compilation, discovery and passing results for the full EditMode suite, including the named cases.
- Require human visual acceptance for appearance and hands-on acceptance for feel when the first playable equipment integration exposes the interaction. Check that an allowed request updates the intended slot and a denied request leaves the displayed loadout intact. Capture a screenshot or video for visual changes. This foundation slice provides a callable preview only, so human playtest evidence is pending and Android build evidence is inapplicable.
- Report changed files, additions and deletions, commands, actual outputs, test counts, results, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Economy/Core/EquipmentSlotAdmission.cs` | +78 -0 | budget 78
- `Assets/_Sandspire/Runtime/Features/Economy/Core/EquipmentSlotAdmission.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs` | +38 -0 | budget 38
- `Assets/_Sandspire/Editor/EquipmentSlotAdmissionPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/EquipmentSlotAdmissionPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/EquipmentSlotAdmissionPreviewTests.cs.meta` | +2 -0 | budget 2

Use C# 9 block-scoped namespaces under Unity 6000.6.10f1 (40e81493c67d) and the built-in `com.unity.test-framework` 1.8.0 with its locked built-in `com.unity.ext.nunit` 2.1.0 in Tests.Editor. BCL use is subject to the determinism contract. Unity built-ins are available within existing Editor and test assembly permissions. The evaluator and preview need no Unity API calls. Generic CLI parsing, serialization, structural validation, source parsing and safe file I/O require no new code here. Reuse the existing verification tools. Each new script companion has exactly `fileFormatVersion: 2` and a `guid:` line with a fresh unique GUID. Preserve all existing GUIDs. There are zero migrations and zero generated-output changes.

Reuse `Sandspire.Tests.Editor → Sandspire.Editor` and `Sandspire.Editor → Sandspire.Economy`. PR-014ZAB has zero new internal test edges and zero reference-change lines. Record internal test assembly references and their quotas, including newly discovered edges, in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`). Keep external references in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If an additional edge is needed, report its consumer, target, consuming row and quota to the controller for a revised reservation before any reference changes. The revised reservation must cover the policy, PR-006EC dependency, regenerated assembly definitions and updated fingerprints.

Architecture §1 ceilings are 350 lines for pure logic or an Editor tool, 250 for a MonoBehaviour or Unity adapter if applicable, and 400 for a test file. Each function is at most 40 lines and four parameters. Nesting is at most three, and cyclomatic and cognitive complexity are at most 10 and 15. Apply the remaining Architecture §1 type limits and the tighter per-file budgets above. Count additions plus deletions across code, tests, metadata and the verified controller-rendered spec toward the 800-changed-line PR cap. The controller calculates the spec contribution. GATE verifies the pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation change to remove the three scripts and their companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect a clean diff check and `ALL: PASS`. The controller verifies Unity compilation and the remaining EditMode suite after rollback.
