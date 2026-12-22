# PR-014ZAH — Progression / Achievements

<!-- Controller spec SHA-256: 5bdadf29e44227adceb2a9e65d403a6e86135e3bff7f6a499e18b6b2720144f9 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `DoubleRiskTowerWin.Evaluate` in the pure `Sandspire.Progression` assembly for A21 eligibility under GDD §§5.1, 5.4 and 10.3. Accept one read-only attempt snapshot by value with the tower-win outcome and separate confirmed-choice values for the forks after rooms 4 and 8. A named `System.ValueTuple` of a Boolean win flag and two nullable Booleans suffices. For each fork, true means confirmed risky, false means confirmed safe, and null covers a missing or unconfirmed choice. Return true only when the same attempt won the tower and both fork values are true. Evaluate each snapshot independently so choices from separate attempts cannot accumulate.

Follow the ownership contract in `docs/CONTRACTS.md` (ADR-0001) and Architecture §§3–4. Runs / RunManager owns attempt state, fork confirmations and the final outcome. Economy / RewardLedger owns issuance of the GDD's 15-gem reward and its idempotency. Exclude attempt recording, reward issuance, integration wiring, other achievements, persistence, content and balance edits, UI and scenes, and cloud CI or workflow changes.

Expose `DoubleRiskTowerWinPreview.Evaluate` as a thin in-memory Editor adapter that delegates once to the runtime rule, following the existing `RiskyMinibossTowerCountPreview.Evaluate` pattern in `Assets/_Sandspire/Editor/RiskyMinibossTowerCountPreview.cs`. Reuse the existing Editor and Tests.Editor assembly declarations, `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Use C# Boolean comparisons and the Unity runtime's .NET BCL `System.ValueTuple` and `System.Nullable<bool>` for the in-memory input. Use pinned UTF's `NUnit.Framework.TestAttribute`, `TestCaseAttribute`, `Assert.That`, `Is.True` and `Is.False`. Existing Unity Editor and engine built-ins are available in their authorized assemblies. The adapter requires only C# and BCL. CLI parsing, serialization, structural validation, source parsing and file I/O are outside the rule and preview.

## Dependencies

- The PR-014ZAH plan row has no explicit predecessor IDs and carries the `phase.contracts` gate key.
- Reuse the existing PR-006EC Editor UTF wiring and the PR-006EAAA internal Editor test edge with PR-006EAA baseline attribution.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Progression/Core/DoubleRiskTowerWin.cs`
- `Assets/_Sandspire/Runtime/Features/Progression/Core/DoubleRiskTowerWin.cs.meta`
- `Assets/_Sandspire/Editor/DoubleRiskTowerWinPreview.cs`
- `Assets/_Sandspire/Editor/DoubleRiskTowerWinPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DoubleRiskTowerWinPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/DoubleRiskTowerWinPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Winning double-risk route | `TwoConfirmedRiskyForksWithWin_IsEligible` returns true for a winning snapshot with confirmed risky choices at both forks. | `DoubleRiskTowerWinPreviewTests.cs` EditMode results | A21 eligibility contract |
| Mixed route | `MixedRouteWithWin_IsIneligible` returns false for either placement of the confirmed safe choice. | `DoubleRiskTowerWinPreviewTests.cs` EditMode results | Room 4 and room 8 choice contract |
| Loss | `TwoConfirmedRiskyForksWithLoss_IsIneligible` returns false even with both choices confirmed risky. | `DoubleRiskTowerWinPreviewTests.cs` EditMode results | Tower outcome contract |
| Missing confirmation and attempt isolation | `SeparateIncompleteAttempts_AreIneligible` returns false for consecutive winning attempts with complementary missing or unconfirmed choices. | `DoubleRiskTowerWinPreviewTests.cs` EditMode results | Single-attempt snapshot contract |
| Runtime delegation | The preview forwards one snapshot to the pure rule and Tests.Editor uses the existing Editor reference. | GATE Compile and source diff | Progression, Editor and Tests.Editor assembly contracts |
| Script metadata | Each new script has a standard two-line companion with a fresh unique GUID. | GATE Fast Checks and metadata inspection | Three script assets and their companions |

## Tests

- Under Architecture §10.1, cover the essential eligibility cases and silent false grants using self-contained EditMode fixtures through the preview. Implement `TwoConfirmedRiskyForksWithWin_IsEligible`, `MixedRouteWithWin_IsIneligible` with both route orders, `TwoConfirmedRiskyForksWithLoss_IsIneligible`, and `SeparateIncompleteAttempts_AreIneligible` with consecutive snapshots each missing a different confirmation. Keep these names exactly as written per Lessons item 15. Run all cases without skips or environment gates.
- The writer runs applicable sandbox checks from the candidate root, including `git diff --check` and `python tools/ci/run_all.py`. Expect no whitespace errors, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list. If the runner's checks change, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally with all cases passing. Runner edits are outside this reservation.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation, every named case discovered and passing, and a passing EditMode suite with zero failures or skips. Retain fresh XML and an Editor log for the candidate SHA.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. Visual acceptance and Android device evidence are inapplicable to this in-memory rule and preview.
- Report files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Progression/Core/DoubleRiskTowerWin.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/Features/Progression/Core/DoubleRiskTowerWin.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/DoubleRiskTowerWinPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/DoubleRiskTowerWinPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DoubleRiskTowerWinPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DoubleRiskTowerWinPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt`, built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`. Use the pinned built-ins through existing authorized references under `docs/DEPENDENCIES.md` (ADR-0005). Package and lock changes are excluded.

Reuse `Sandspire.Tests.Editor → Sandspire.Editor` with a zero-line policy change quota for PR-014ZAH and the existing `Sandspire.Editor → Sandspire.Progression` reference. Put internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. If a new internal edge is discovered, give the controller the source, target, consuming row, dependency and proposed quota before editing the assembly policy. A revised reservation must cover the allowlist, PR-006E dependency as applicable, regenerated outputs and refreshed fingerprints together.

Use `fileFormatVersion: 2` followed by `guid: <fresh unique 32-character lowercase hexadecimal GUID>` for each script companion. Preserve existing GUIDs. This reservation has zero migrations and zero generated outputs added, modified or deleted.

Architecture §1 caps pure C# and Editor tools at 350 lines each, Unity adapters at 250 if applicable, and C# tests at 400. Use at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. Implementation and test reservations total 225 changed lines, including metadata. The controller calculates the rendered spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the overall cap would be exceeded.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent. This slice requires no save restoration.
