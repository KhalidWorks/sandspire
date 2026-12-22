# PR-014ZAI — Progression / Missions

<!-- Controller spec SHA-256: f8641ef64d5df9a3ff04e811d973d232030f292031aeb8f3aac90fb018871603 -->

Foundation · Plan gate `phase.contracts` · Writer Terra 6.2 · Estimates 120 code and 105 tests.

## Scope

Implement the daily mission candidate eligibility rule from GDD §10.4 in pure `Sandspire.Progression`, following `docs/CONTRACTS.md` §§1–2 (ADR-0001) for determinism, state ownership and stable content IDs, and Architecture §§3–4 for assembly boundaries and explicit inputs.

`DailyMissionCandidateEligibility.IsEligible` takes nullable `ContentId` requirements for tower and weapon, and caller-supplied `ContentId[]` snapshots of unlocked towers and owned weapons. The caller supplies non-null snapshots, using empty arrays when it has no IDs. A null requirement imposes no restriction. A present requirement must be valid and match an ID in its corresponding snapshot. An invalid present ID is ineligible. Return true only when both conditions hold. Read the snapshots without retaining or mutating them. Validate authored IDs against the catalog at the owning boundary.

The Editor-only `DailyMissionCandidateEligibilityPreview.Evaluate` takes the same inputs and forwards directly to the runtime rule. Reuse `EndlessSkillMilestonePreview.Evaluate` in `Assets/_Sandspire/Editor/EndlessSkillMilestonePreview.cs` as the forwarding pattern, and `ContentId.IsValid` and `ContentId.Equals` from `Assets/_Sandspire/Runtime/Foundation/ContentId.cs` for validity and ordinal identity. Use C# nullable value types and Boolean operators, BCL `Array.IndexOf<T>` for membership and `Array.Empty<T>` for empty test inputs. Use pinned UTF's `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That`, `Is.True` and `Is.False`. Reuse Unity's built-in script import and EditMode discovery. The typed preview requires no UnityEngine or UnityEditor calls, CLI parsing, serialization, structural validation, source parsing or file I/O.

Leave unlock and ownership writes to Progression, mission selection and period/reset rules to their owners (PR-080 and PR-080A), progress and claims to PR-080A, and reward commitment to EconomyService and RewardLedger. Mission content, weekly missions, Daily Challenge (§10.5), saves and migrations, composition, presentation, scenes, and cloud CI or workflow changes are outside scope.

## Dependencies

- The PR-014ZAI plan row lists no prerequisite PRs. Reuse the base Progression, Foundation, Editor and Tests.Editor assemblies, the existing PR-006EAAA test edges, and pinned UTF.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Progression/Core/DailyMissionCandidateEligibility.cs`
- `Assets/_Sandspire/Runtime/Features/Progression/Core/DailyMissionCandidateEligibility.cs.meta`
- `Assets/_Sandspire/Editor/DailyMissionCandidateEligibilityPreview.cs`
- `Assets/_Sandspire/Editor/DailyMissionCandidateEligibilityPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DailyMissionCandidateEligibilityPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/DailyMissionCandidateEligibilityPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Unrestricted candidate | `UnrestrictedCandidate_IsEligible` accepts a candidate with neither requirement and empty snapshots. | `DailyMissionCandidateEligibilityPreviewTests.cs`, EditMode XML | Daily candidate eligibility contract |
| Unmet tower requirement | `UnmetTowerRequirement_IsIneligible` rejects with the required tower absent, even when the weapon requirement is satisfied. | `DailyMissionCandidateEligibilityPreviewTests.cs`, EditMode XML | Tower unlock contract |
| Unmet weapon requirement | `UnmetWeaponRequirement_IsIneligible` rejects with the required weapon absent, even when the tower requirement is satisfied. | `DailyMissionCandidateEligibilityPreviewTests.cs`, EditMode XML | Weapon ownership contract |
| Satisfied requirements | `SatisfiedRequirements_AreEligible` accepts both matches and each matched requirement on its own. | `DailyMissionCandidateEligibilityPreviewTests.cs`, EditMode XML | Daily candidate eligibility contract |
| Invalid present requirement | `InvalidRequirement_IsIneligible` rejects a present default ID in either slot, even when the corresponding snapshot contains that value. | `DailyMissionCandidateEligibilityPreviewTests.cs`, EditMode XML | Content ID and eligibility contracts |
| Assembly and asset boundaries | Preview delegates to Progression. The three scripts compile in the existing assemblies and each has a distinct fresh two-line companion. | GATE Compile, source diff and metadata inspection | Runtime rule, Editor preview, EditMode fixture and script metadata |
| Appearance and feel if changed | pending human playtest | pending human playtest | Visual acceptance applies to appearance or feel changes. This slice affects no presentation assets, scenes or save formats. |

## Tests

- Under Architecture §10.1 and Lessons items 14–15, exercise silent eligibility failures and essential cases through the preview with self-contained fixtures. Use these exact method names.
  - `UnrestrictedCandidate_IsEligible` expects true with both requirements absent and both snapshots empty.
  - `UnmetTowerRequirement_IsIneligible` expects false for required T02 with only T01 unlocked and required W02 owned.
  - `UnmetWeaponRequirement_IsIneligible` expects false for required W02 with only W01 owned and required T02 unlocked.
  - `SatisfiedRequirements_AreEligible` expects true for T02 and W02 when both appear alongside other IDs in their respective snapshots. Also expect true for each requirement on its own with the unrelated snapshot empty.
  - `InvalidRequirement_IsIneligible` expects false for a present `default(ContentId)` in either slot with that value in its corresponding snapshot.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list. If a future authorized scope changes that list, update and run both local aggregate tests, `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py`, and expect both to pass.
- The controller owns GATE verification, including Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment per `docs/ADR/hosted-unity-editmode.md`. Expect clean compilation and a passing full EditMode suite. Verify discovery and passing results for every named method and all its cases in fresh XML for the candidate SHA.
- Require human visual acceptance with a screenshot or video for any change in appearance or feel. This typed preview and pure rule require neither visual automation nor Android evidence.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Progression/Core/DailyMissionCandidateEligibility.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/Features/Progression/Core/DailyMissionCandidateEligibility.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/DailyMissionCandidateEligibilityPreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/DailyMissionCandidateEligibilityPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DailyMissionCandidateEligibilityPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DailyMissionCandidateEligibilityPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with built-in `com.unity.ext.nunit@2.1.0` as locked in `Packages/packages-lock.json`. Use existing package and assembly paths, permitted BCL APIs, and block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`. Keep the runtime engine-free and follow the determinism restrictions of `docs/CONTRACTS.md` §1 and Lessons item 3. Use only approved APIs for generic work. If an unmet capability blocks the pinned contract, stop before editing and report the needed library, capability and consuming runtime using the requested `NEEDS_LIBRARY` form.

Use exactly two lines per new script companion, `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations, generated-output changes and assembly graph changes.

Reuse the existing Editor → Progression and Editor → Foundation production references and Tests.Editor → Editor and Tests.Editor → Foundation test references. Internal direct test references and their quotas belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`), including newly discovered edges. External references stay in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). This row has zero new edges and a zero-line policy quota. If a new edge is discovered, give the controller the consumer, target, row, PR-006E dependency and proposed quota before editing outside the reservation. Any revised row must cover the policy edit, regenerated outputs and updated fingerprints together under Architecture §3 and `docs/ADR/ADR-test-assembly-references.md`.

Architecture §1 limits pure C# logic and Editor tools to 350 lines per file and C# tests to 400. Apply at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
