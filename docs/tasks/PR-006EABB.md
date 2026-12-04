# PR-006EABB — Foundation

<!-- Controller spec SHA-256: c27d29de116dfa3a12b5191224187c1f05f32b8c28f9dceb0ac3aa0f844c1b29 -->

## Scope

Foundation phase (`foundation`), plan row PR-006EABB, `test-assembly-adr` gate. Terra 6.2 implements the row. Fast Checks verify the candidate and the local UNITY EditMode gate exercises the Foundation validator through the existing bridge.

GDD §§14.4, 14.9 and 14.12 govern assembly dependencies and automated validation (ARCH-01, ARCH-07 and ARCH-08). GDD §§15.6–15.7 govern regression evidence and the legacy eight-case baseline. Apply Architecture §§1, 3, 6, 8, 9 and 10.1, the unified contracts in `docs/CONTRACTS.md`, ADR-0001 for Foundation reference eligibility, the accepted `docs/ADR/ADR-test-assembly-references.md` for explicit test membership, and `docs/ADR/ADR-csharp9-block-namespaces.md` for C# 9 block-scoped namespaces. The production counting exemptions for Foundation and Contracts apply only to production.

Record internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. The live policy source is `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. Its Unity companion is `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta`. Both are read-only for this row. This row reserves zero lines for new live edges. Coordinate any newly discovered live-edge need with the controller under Architecture §9 before activation, identifying the consuming row, quota, paths, companions, generated outputs and fingerprints.

Apply shared-policy membership to every direct internal test edge in `FoundationChecks.CheckGraph`; retain reference resolution, cycle detection, the production ceilings and the production-to-test ban. Keep `FoundationChecks.Run()` public, static and parameterless. Have it validate the live graph with the shared policy and pass the same `CheckGraph` entry point to the sample checks with injectable sample policies. Put fixture setup and assertions in the internal `FoundationGraphChecks` type in the existing `Sandspire.Tests.Editor` assembly. Use one validator implementation for both call paths. Keep the existing generation and output checks in `Run()`.

Preserve the legacy EditMode assembly and its direct `Sandspire.Core` reference. Exclude changes to asmdefs, asmrefs, live edges, generated outputs and their companions, existing GUIDs, fingerprints, the generator, `FoundationLayout.cs`, live policy, packages, project settings, Python tools, CI and workflows. Generated additions, modifications and deletions each total zero, including companions. The graph test script and its companion are the only new Unity assets. Gameplay, appearance, feel, scenes and save formats are outside scope.

## Dependencies

- PR-006EABA supplies the existing EditMode bridge and generation and output checks. Its prerequisite chain PR-006EAAC, PR-006EAAB and PR-006EAAA supplies the Python regression suite, Python membership checker and shared baseline policy.

## Allowed paths

- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`
- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs`
- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Baseline membership matches Python | `BaselineEdges_MatchPythonMembership` accepts all five listed edges, then rejects each individually omitted membership with source, target and reason while the graph stays fixed. Python agrees on acceptance and each rejection. | Graph samples through the UNITY bridge and writer’s temporary-root Python comparison | Shared test assembly policy contract |
| Membership governs equal-count graphs | `SameCountDag_RequiresListedEdges` accepts a seven-edge listed DAG and rejects a resolved unlisted replacement with the same edge count and policy. | Graph samples through the UNITY bridge and writer’s temporary-root Python comparison | Direct test edge membership contract |
| Foundation and Contracts need explicit membership | `FoundationAndContracts_RequireMembership` accepts both listed edges and rejects each independent omission with the graph fixed. | Graph samples through the UNITY bridge and writer’s temporary-root Python comparison | Foundation and Contracts test reference contract |
| Cycles fail validation | `Cycle_IsRejected` calls the shared `CheckGraph` entry point and asserts the cycle diagnostic. | Graph samples through the UNITY bridge | Assembly DAG contract |
| Missing targets fail validation | `MissingReference_IsRejected` identifies the unresolved target and rejection reason. | Graph samples through the UNITY bridge | Assembly reference resolution contract |
| Production limits stay effective | `ProductionLimits_ArePreserved` accepts at 4, 6 and 10 and rejects above each limit. Foundation and Contracts are excluded from the count. Editor and Composition are exempt from the count. | Graph samples through the UNITY bridge | Production dependency budgets |
| Production cannot reference tests | `ProductionToTest_IsRejected` identifies the source, target and rejection reason in an acyclic graph within the applicable count limit. | Graph samples through the UNITY bridge | Production-to-test dependency ban |
| Existing EditMode entry point covers all Foundation checks | `FoundationChecks_RunPasses` calls `Run()` and exercises the live graph, all seven sample methods, `CheckProjectOutputs` and `Generation_PreservesBytesAndGuids`. | UNITY EditMode XML and Editor log | EditMode bridge, graph checks and generated asset validation |
| Legacy cases remain discoverable | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` pass through ordinary discovery. | UNITY EditMode XML and legacy asmdef diff | DashModel contracts and direct legacy Core reference |
| Candidate stays within the reservation | Inventory confirms the three implementation paths and this spec, unique new script GUID, unchanged existing GUIDs and zero generated changes. | Candidate path and GUID inventory, generated check and Fast Checks results | Graph test script and companion, live policy, generated assets and fingerprints |

## Tests

Terra 6.2 runs these checks from the candidate root and records actual output and exit status.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` for the live graph. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0 and all existing assembly dependency regressions pass. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and its explicit analyzer stages. |

Use complete self-contained fixture policies and graphs under Lesson 14. Pass the validator that `Run()` calls into the sample checks and inject the fixture policy for every sample, including those with no allowed test edges. Use the exact names below under Lesson 15.

- `BaselineEdges_MatchPythonMembership` builds the five baseline memberships explicitly: Tests.Core → Foundation, Tests.PlayMode → Foundation and Gameplay.Unity, and Tests.Editor → Foundation and Editor, using full `Sandspire.` assembly names. With the full fixture policy all pass. Remove each membership independently, restore it before the next case and leave the graph fixed. Each failure must identify the source, target and missing membership.
- `SameCountDag_RequiresListedEdges` first accepts a DAG with seven listed direct test edges. Replace one edge with an unlisted edge to a resolved target, keeping the graph acyclic, the count at seven and the policy identical. Assert the replacement source, target and missing membership.
- `FoundationAndContracts_RequireMembership` starts with both edges present and listed. Remove just Foundation membership, then just Contracts membership from the original complete policy while keeping both graph edges. Assert the source, omitted target and missing membership for each rejection.
- `Cycle_IsRejected` drives a resolved cycle through `CheckGraph`, with other checks satisfied, and asserts the cycle diagnostic. `MissingReference_IsRejected` uses an absent target and asserts the target name and unresolved-reference reason.
- `ProductionLimits_ArePreserved` checks acceptance at and rejection one above the applicable counted limits: 4 for the ordinary production units, 6 for Runs, Presentation, UI and Infrastructure, and 10 for Gameplay.Unity. Include Foundation and Contracts in the graph to show they do not consume those allowances. Show Editor and Composition accept more than 10 counted references in otherwise valid DAGs. Assert the over-limit source and reason.
- `ProductionToTest_IsRejected` uses a resolved, acyclic production-to-test edge within the count ceiling and asserts source, target and the production-to-test reason. Include Editor and Composition to show their count exemptions leave the ban intact.
- For `BaselineEdges_MatchPythonMembership`, `SameCountDag_RequiresListedEdges` and `FoundationAndContracts_RequireMembership`, reproduce the same graph and policy matrices in temporary roots. Place an independent complete C# 9 policy at the path the Python checker reads, including tuple metadata in the checker’s expected format. Run `python tools/ci/check_asmdef_deps.py <temporary-root>` for each accepted and rejected case. Expect exit 0 and PASS for accepted samples and nonzero and FAIL with source, target and missing membership for each rejected sample. Record the comparison against the corresponding C# assertions. Clean up temporary files after success or failure.
- Keep `FoundationChecks_RunPasses`, `CheckProjectOutputs` and `Generation_PreservesBytesAndGuids` wired through the existing bridge and `Run()` chain, with existing byte, GUID and output assertions intact. Keep `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` in the legacy assembly with their existing NUnit attributes and assertions. All checks run under ordinary discovery without environment gates or skips.
- UNITY runs the pinned local Editor on the candidate with `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <results-xml> -logFile <editor-log>`, using fresh artifact paths outside the project. Expect successful compilation, exit 0, and a passing XML result for the bridge and each named legacy case, with no failures or skips in those cases. The seven sample assertions run inside the bridge result. UNITY owns EditMode execution, evidence, logs and XML.
- Compare added, modified and deleted paths against the pre-row base. Record per-file additions, deletions and final lengths, actual function and type limits, and verification of the new unique GUID through the controller’s companion mechanism. Preserve all existing GUIDs. Check the unchanged legacy Core reference, live policy source and companion independently, generated inventory and fingerprints. Report commands, results, test counts, durations and any remaining issues.

Architecture §10.1 limits automated coverage here to silent graph, discovery and generated-output failures and the existing essential gameplay cases. Changes to appearance or feel require human visual acceptance with `pending human playtest` in both proof columns and a screenshot or video. This row has no appearance or feel change and requires no Android build evidence.

The controller inserts Evidence after specification and owns reviews, reviewed SHAs and merging.

## Limits

| File | Budget |
| --- | --- |
| `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | 60 changed implementation lines and 10 changed test lines. At most 299 total lines (154 + 75 + 60 + 10), within the Architecture §1 ceiling of 350. |
| `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs` | 160 changed test lines and 160 total lines maximum, within the C# test ceiling of 400. |
| `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs.meta` | 5 changed test allocation lines and 5 total lines maximum. |
| `docs/tasks/PR-006EABB.md` | 565 changed spec lines maximum within the row’s remaining PR allowance. |

Plan estimates are 60 code lines and 175 test lines. The PR cap is 800 changed lines across code, tests and the spec, counting additions and deletions together. Architecture §1 caps functions at 40 lines and 4 parameters, top-level types per file at 1 public and up to 3 nonpublic, fields at 12 per class (20 for logic-free DTOs and records), constructor dependencies at 5, public methods at 10 per class, nesting at 3, cyclomatic and cognitive complexity at 10 and 15 respectively, and implemented interfaces at 3 per class. Verify actual lengths and limits on the candidate. Stop and report `needs slicing` if the reservation is insufficient.

Use locked versions and per-assembly restrictions from `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore `FoundationChecks.cs` to its pre-row version and remove `FoundationGraphChecks.cs`, its companion and this spec when reverting the entire row. Rerun the four candidate-root checks. Compare live edges, policy, generated fingerprints and existing GUIDs against the pre-row base. UNITY verifies the existing bridge and legacy cases still pass.
