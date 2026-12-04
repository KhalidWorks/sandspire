# PR-006EABA — Foundation

<!-- Controller spec SHA-256: 8f4ae8a2ccf742f17dcf4e905677bbf9829a9e2809a7a06a033d06491724a84c -->

## Scope

Foundation phase (`foundation`), plan row PR-006EABA. Terra 6.2 implements the row. Fast Checks and the local UNITY EditMode gate verify that ordinary EditMode discovery exercises the Foundation checks alongside the eight legacy DashModel cases.

GDD §§14.2, 14.4, 14.9 and 14.12 govern deterministic checks, dependency integrity and scene-free gameplay tests (ARCH-01, ARCH-03 and ARCH-08). GDD §§15.6–15.7 govern regression evidence and the legacy eight-test baseline. Follow Architecture §§1, 3, 6, 9 and 10.1, the unified contracts in `docs/CONTRACTS.md` (ADR-0001, including Foundation reference eligibility and DashModel ownership), the accepted `docs/ADR/ADR-test-assembly-references.md` and the C# 9 block-scoped namespace ADR.

Record internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. This row reserves zero live-edge and policy lines. Use Editor-only BCL reflection through the existing assemblies. If an internal edge is discovered to be necessary, coordinate its consuming row, reference quota, generation, companions and fingerprints with the controller under Architecture §9. Keep any such change outside this reservation.

Preserve the legacy `Sandspire.Tests.EditMode` reference to `Sandspire.Core` and all existing graph behavior. Exclude changes to asmdefs, asmrefs, live edges, generated outputs and companions, existing GUIDs, fingerprints, the generator, `FoundationLayout.cs`, live policy, packages, project settings, Python tools, CI and workflows. Generated additions, modifications and deletions each total zero, including companions. The bridge script and its Unity companion are the only new Unity assets. Gameplay, appearance, feel, scenes and save formats are outside scope.

## Dependencies

- PR-006EAAC supplies the Python graph regression suite. Its prerequisite chain, PR-006EAAB and PR-006EAAA, supplies the membership checker and baseline policy source.

## Allowed paths
- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`
- `Assets/Tests/EditMode/FoundationGateTests.cs`
- `Assets/Tests/EditMode/FoundationGateTests.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| EditMode bridge calls the Foundation entry point | `FoundationChecks_RunPasses` is an ordinary NUnit test that resolves `Sandspire.Tests.Editor.FoundationChecks` from `Sandspire.Tests.Editor` and invokes its public static parameterless `Run()`. Missing or mismatched entry point, invocation failure or failed checks fail the test. | `Assets/Tests/EditMode/FoundationGateTests.cs`, UNITY EditMode XML and Editor log | Legacy EditMode discovery and Foundation check entry-point contract |
| Legacy movement cases remain discoverable | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` retain their NUnit attributes, assertions and assembly, and each passes. | `Assets/Tests/EditMode/DashModelTests.cs`, UNITY EditMode XML | Legacy DashModel charge, movement and edge-case contracts |
| Live outputs are validated read-only | `CheckProjectOutputs` checks expected content and rejects missing, orphaned or invalid companions and invalid or duplicate GUIDs. `FoundationChecks_RunPasses` exercises it through `Run()`. | `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`, UNITY EditMode XML and candidate diff | Generated assets, their companions and GUID integrity |
| Tracked outputs survive both generation passes | `Generation_PreservesBytesAndGuids` retains the explicit existing root GUID assertion, compares relative paths and raw bytes across both calls and cleans up the temporary tree on success and failure. `FoundationChecks_RunPasses` exercises it through `Run()`. | `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`, UNITY EditMode XML | Tracked generator outputs, placeholders and root, folder and file metadata |
| Graph behavior stays stable | `CheckGraph` and `Cycle_IsRejected` retain their behavior and run through `FoundationChecks_RunPasses`. | UNITY EditMode XML and Editor log, candidate assembly checker and diff | Existing dependency graph and regression checks |
| Candidate respects the reservation | Only the three implementation paths and this spec appear in the candidate diff. The bridge companion has a new unique GUID. Generated fingerprints match and the local aggregate gate passes. | Candidate path and GUID inventory, generated check and Fast Checks results | Bridge script and companion, generated baseline and project configuration |

## Tests

Terra 6.2 runs these commands at the candidate root and records the actual output and exit status.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` for the candidate graph. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0 and all existing assembly graph regressions pass. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and its explicit analyzer stages. |

- Implement `FoundationChecks_RunPasses` in `FoundationGateTests` in the existing `Sandspire.Tests.EditMode` assembly. Use NUnit `[Test]` and resolve the exact type and assembly names and public static zero-parameter `Run()` signature. Surface the underlying failure when invocation wraps a failed Foundation check. Run unconditionally under normal discovery, with no environment gating, skips, explicit tests or fallback that could mask a failure.
- Keep `CheckProjectOutputs` read-only in `Run()`. Retain expected content checks and the current placeholder handling. Verify required root, folder and file companions, reject orphan companions, and require a single valid, non-empty GUID entry per required companion with uniqueness across the checked tree. Preserve `CheckGraph`, `Cycle_IsRejected` and their existing assertions and entry-point wiring.
- In `Generation_PreservesBytesAndGuids`, seed a fresh temporary tree from the tracked generator output bytes, covering the root companion, nested folders and their companions, files and their companions, and placeholders. Preserve the explicit assertion that an existing root companion retains its GUID and content. Snapshot the seeded tree before either call, after the first `GenerateAt` and after the second. Compare relative path sets and exact file bytes before and after each call, covering additions, deletions and modifications. Use `GenerateAt` only on the temporary root and clean up the tree and any reservation file in failure and success paths.
- Verify the original NUnit `[Test]` attributes and assertions of `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` in `Assets/Tests/EditMode/DashModelTests.cs` against the pre-row base. Verify the unchanged legacy assembly name and direct `Sandspire.Core` reference.
- UNITY runs the pinned Editor locally on the candidate with `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <results-xml> -logFile <editor-log>`, substituting the pinned executable and fresh artifact paths outside the project. Expect exit 0, one discovered passing result for `FoundationChecks_RunPasses` and one for each of the eight cases named above in the legacy assembly, with no compile errors, failures or skips for these cases. Use the Editor log to corroborate the Foundation run and report actual totals and duration from XML. UNITY owns execution, logs, XML and EditMode evidence.
- Compare added, modified and deleted paths against the pre-row base, including new companions. Confirm the reserved paths, the new unique script GUID, the preservation of existing GUIDs and the absence of generated changes. Record per-file additions and deletions, commands, actual results, test counts, durations and remaining issues. Use the exact assertion names in Acceptance and Tests so the evidence pointers resolve under Lesson 15.

Architecture §10.1 limits automation here to silent failures in assembly discovery, graph validation, generation and metadata, plus the existing essential DashModel cases. Require human visual acceptance for changes to appearance or feel, with `pending human playtest` in both proof columns for any such criterion. Visual acceptance and Android evidence are inapplicable to this test-only row.

The controller inserts Evidence after specification and owns reviews, reviewed SHAs and merging.

## Limits

| File | Budget |
| --- | --- |
| `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | 75 changed test lines. 154 lines at baseline and 229 lines maximum after this row, within the Architecture Editor-tool ceiling of 350 and C# test ceiling of 400. |
| `Assets/Tests/EditMode/FoundationGateTests.cs` | 50 changed test lines and 50 total lines maximum, within the C# test ceiling of 400. |
| `Assets/Tests/EditMode/FoundationGateTests.cs.meta` | 5 changed test lines and 5 total lines maximum. |
| `docs/tasks/PR-006EABA.md` | 670 changed spec lines maximum. |

Plan estimates are 0 code lines and 130 test lines. The PR cap is 800 changed lines across code, tests and the spec, counting additions and deletions together. Architecture §1 caps functions at 40 lines and 4 parameters, top-level types per file at 1 public and up to 3 nonpublic, fields at 12 per class (20 for logic-free DTOs and records), constructor dependencies at 5, public methods at 10 per class, nesting at 3, cyclomatic and cognitive complexity at 10 and 15 respectively, and implemented interfaces at 3 per class. Stop and report `needs slicing` if the reservation is insufficient.

Use the locked versions and assembly restrictions in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore `FoundationChecks.cs` to its pre-row version and remove the bridge script, its companion and this spec when reverting the entire row. Rerun the four candidate-root checks above, compare graph edges, generated fingerprints and existing GUIDs against the pre-row base, and have UNITY verify the eight legacy cases still pass and the bridge is absent from discovery.
