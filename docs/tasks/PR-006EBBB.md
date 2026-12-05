# PR-006EBBB — Foundation

<!-- Controller spec SHA-256: 9ad6a74212f1ba8b6ad3480af23255d485dcc5ef01c8e9cc95c27c4d1ca57beb -->

## Scope

Foundation phase (`foundation`), plan row PR-006EBBB, writer Terra 6.2. Verify through Fast Checks and the `test-assembly-adr` UNITY EditMode gate.

> وسّع مصفوفة العينات المستقلة في FoundationGraphChecks عبر المحلّل المشترك.

Extend the EditMode fixtures for the assembly dependency contract through the shared resolver and validator from PR-006EBBA. Apply GDD §§14.4, 14.7, 14.9 and 14.12 for assembly direction, staged asset loading, automated verification and architecture gates, and §§15.6–15.7 for regression evidence. Apply Architecture §§1, 3, 6, 8, 9 and 10.1, the unified contracts in `docs/CONTRACTS.md` (ADR-0001), the C# 9 block-namespace ADR, the test-assembly reference ADR and ADR-0005 in `docs/DEPENDENCIES.md` §§2, 3 and 7. Apply the approved P0 exception in `docs/ADR/ADR-localization-dependencies.md`.

Store direct internal test references and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. External references belong in `FoundationLayout.cs`. Both shared live policies are outside this slice's edit reservation. If implementation discovers a need for a new live edge, report its exact consumer, target, field, consuming row and quota to the controller for separate authorization and reservation. Retain the owner-approved live baseline from PR-006EBBA, recorded by PLAN-REV-34 (`db28a67960e4ee717d55b17b1a98a57d4d56dcf1`).

Consumer Sandspire.Tests.EditMode, target Sandspire.Core, field references, consuming row PR-006EBBA, quota one existing direct internal edge and zero new live edges.

Preserve the shared implementation, Python checker, aggregate runner, live policies, asmdefs, asmrefs and metadata. PR-006EC owns generator activation. Package and lock changes, generated outputs and fingerprints, project settings, cloud CI, workflows, scenes, assets, save formats, gameplay, appearance and feel are outside scope. The existing C# fixture retains its companion `.meta` and GUID. The Python source needs no Unity companion.

## Dependencies

- PR-006EBBA supplies the merged shared validation path, fixture setup, inherited assertions, live policy wiring, public `Run()` and EditMode bridge. PR-006EBA supplies the inherited external grants through that prerequisite.

## Allowed paths

- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs`
- `tools/ci/asmdef_verdict_test.py`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| External authorization | `ExternalPolicy_IsConsumerAndFieldSpecific` verifies exact consumer and field grants, including legacy and P0 exceptions, and diagnoses forbidden and unknown references in both fields. | UNITY bridge and per-variant diagnostics | External reference contract |
| Name and GUID resolution | `ReferenceResolution_RejectsMissingAndAmbiguous` verifies unique resolution, missing and ambiguous diagnostics, and equivalent external authorization by name and GUID. `ResolutionDiagnostics_AreEnforced` retains its predecessor coverage. | UNITY bridge and resolution diagnostics | Assembly resolution and companion metadata contract |
| Dependency ceilings | `ExternalReferences_DoNotCount` checks each boundary, exemptions and independent count diagnostics. `ProductionLimits_ArePreserved` retains inherited ceiling checks. | UNITY bridge and count diagnostics | Production dependency ceilings |
| Exact production membership | `ProductionLimits_ArePreserved` and `ProductionMembership_RejectsUnlistedRunsFeature` reject resolved unlisted edges even within their ceilings. | UNITY bridge and membership diagnostics | Production dependency membership |
| Production-to-test ban | `ProductionToTest_IsRejected` diagnoses ordinary production, Editor and Composition edges to tests, including legacy EditMode. | UNITY bridge and resolved-edge diagnostics | Production and test assembly direction |
| Internal DAG | `ExternalReferences_StayOutsideDag` verifies acyclic acceptance with approved externals and internal-cycle rejection. `Cycle_IsRejected` retains its cycle assertion. | UNITY bridge and cycle diagnostic | Internal assembly DAG |
| Missing reference | `MissingReference_IsRejected` retains its source, field, original reference and missing reason assertion. | UNITY bridge | Assembly resolution diagnostics |
| Pure assembly isolation | `PureAssemblies_RequireNoEngineReferences` accepts true, rejects false and absent independently, and covers pure Content with approved Newtonsoft. | UNITY bridge and engine isolation diagnostics | Pure assembly contract |
| Five baseline memberships | `BaselineEdges_MatchPythonMembership` accepts the full policy and rejects each fixed-graph omission with source, target and missing membership. | UNITY bridge per-variant log and Python comparison artifact for the baseline matrix | Direct test membership |
| Equal-count replacement | `SameCountDag_RequiresListedEdges` accepts the listed seven-edge DAG and rejects the equal-count replacement against the same policy. | UNITY bridge per-variant log and Python comparison artifact for the seven-edge matrix | Exact test membership |
| Exempt targets require membership | `FoundationAndContracts_RequireMembership` accepts the listed pair and rejects each fixed-graph omission with source, target and missing membership. | UNITY bridge per-variant log and Python comparison artifact for the pair | Foundation and Contracts test membership |
| Live and generated output checks | `FoundationChecks_RunPasses` invokes `Run()`, including live checks, `CheckProjectOutputs`, all fixtures and `Generation_PreservesBytesAndGuids` with both scratch passes and inventory, byte and GUID comparisons. | Fresh UNITY EditMode XML and Editor log | Live and generated assembly contracts, scripts, PlayMode constraints and metadata |
| Essential legacy movement | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` all pass. | Fresh UNITY EditMode XML and Editor log | Legacy DashModel gameplay contract |
| Candidate integrity | The base comparison shows zero live-edge and generated inventory, byte, GUID or fingerprint changes. | Base-to-candidate comparison and per-file diff counts | Live assemblies, generated outputs and companions |

## Tests

Run every assigned and inherited case without skips or environment gates. Use the exact names below and in Acceptance under Lesson 15. Reuse the fixture-owned setup in `FoundationGraphChecks.cs`. Inject complete graphs, resolution metadata and independent policies into the shared sample path from PR-006EBBA. Provide explicit empty reference fields and policies where applicable, including membership, quotas, legacy baseline and external grants. Declare policies independently of graph edges and live files. Satisfy unrelated rules in negative cases, with the count and production-membership overlap handled below.

### Shared C# matrix

- `ExternalPolicy_IsConsumerAndFieldSpecific` exercises these inherited grants with exact consumer, target and field. Consumer names below carry the `Sandspire.` prefix.

  | Consumer | Field | Approved targets |
  | --- | --- | --- |
  | Gameplay.Unity | `references` | `Unity.InputSystem`, `Unity.RenderPipelines.Universal.Runtime` |
  | Presentation | `references` | `Unity.Cinemachine`, `Unity.RenderPipelines.Universal.Runtime` |
  | UI, Editor | `references` | `Unity.Localization`, `Unity.ResourceManager` |
  | Editor | `references` | `glTFast` for import only |
  | Content, Infrastructure, Editor | `precompiledReferences` | `Newtonsoft.Json.dll` |
  | Tests.Core, Tests.Editor | `references` | `Unity.PerformanceTesting`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner` |
  | Tests.PlayMode | `references` | `Unity.PerformanceTesting`, `UnityEngine.TestRunner` |
  | Tests.Core, Tests.Editor, Tests.PlayMode, Tests.EditMode | `precompiledReferences` | `nunit.framework.dll` |
  | Tests.EditMode | `references` | `UnityEngine.TestRunner`, `UnityEditor.TestRunner` only |

  Exercise acceptance and rejection in both fields, including another consumer using a known target, an unknown target supplied with resolving metadata, wrong-field references and extra legacy externals in both fields. Exercise the Editor versus PlayMode runner distinction and the Performance Testing denial for legacy EditMode. Legacy EditMode's two runner references and NUnit DLL are its only external targets. Cover the UI and Editor `Unity.ResourceManager` exception for approved Localization APIs returning `AsyncOperationHandle`. Reject direct Addressables references in P0. The approved package edge is locked and transitive from Localization to Addressables. Assert source, field, original reference and reason for each rejection.
- `ReferenceResolution_RejectsMissingAndAmbiguous` verifies unique, absent and duplicate names and GUIDs, including unique internal resolution and unique authorized external GUID resolution. Check an external target with permitted and forbidden consumers by both name and GUID and compare verdicts. In both reference fields assert source, field, original reference and the missing or ambiguous reason, as applicable. Preserve the existing `ResolutionDiagnostics_AreEnforced` assertions for resolution, missing, ambiguous, unknown and unauthorized cases.
- `ExternalReferences_DoNotCount` accepts exactly 4, 6 and 10 counted internal edges and rejects one over each ceiling. Include listed Foundation and Contracts edges as exempt targets and approved external references where applicable. Exercise count-exempt Editor and Composition above 10 counted edges. When the same overflow graph also violates production membership, assert that rejection and independently assert the count diagnostic with fixture-owned membership permitting the overflow edge so the earlier check cannot mask the count. `ProductionLimits_ArePreserved` retains its 4, 6 and 10 cases and exemptions, including the in-limit unlisted edge. Preserve `ProductionMembership_RejectsUnlistedRunsFeature` through the existing bridge.
- `ProductionToTest_IsRejected` retains the predecessor cases and checks ordinary production, Editor and Composition edges to tests, including legacy EditMode. Keep counts valid and graphs resolved and acyclic. Assert source, resolved target and the production-to-test reason.
- `ExternalReferences_StayOutsideDag` verifies that the shared DAG contains only resolved internal edges. Accept an acyclic internal graph with approved externals that would be unresolved vertices if traversed. Reject a resolved internal cycle with the same external grants and other checks satisfied. Preserve `Cycle_IsRejected` and `MissingReference_IsRejected` with equivalent assertions through the existing path.
- `PureAssemblies_RequireNoEngineReferences` independently rejects explicit false and an omitted property and accepts true. Supply distinct inputs for false and absent, keeping the remaining checks satisfied. Include pure Content with the approved Newtonsoft DLL in `precompiledReferences`.

### C# and Python membership verdicts

Use full `Sandspire.` names. Retain the three named C# methods through the shared sample path and reproduce these exact variants in `tools/ci/asmdef_verdict_test.py`.

- `BaselineEdges_MatchPythonMembership` accepts Tests.Core → Foundation, Tests.PlayMode → Foundation and Gameplay.Unity, and Tests.Editor → Foundation and Editor. Hold all five graph edges fixed and omit each policy membership independently.
- `SameCountDag_RequiresListedEdges` accepts the seven-edge DAG with Tests.Core → Foundation, Contracts and Movement, Tests.PlayMode → Foundation and Combat, and Tests.Editor → Foundation and Editor. Keep Content present in both graphs and hold the policy fixed. Replace Tests.Core → Movement with Tests.Core → Content, preserving seven edges and acyclicity.
- `FoundationAndContracts_RequireMembership` accepts Tests.Core → Foundation and Contracts, then omits each membership independently while holding both graph edges fixed.

Use isolated temporary candidate roots with complete assembly definitions and independent, complete block-scoped C# 9 policy sources at `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Write the internal `Entries` tuples in the parser's expected order `SourceAssembly, TargetAssembly, ConsumingRow, Quota, BaselineRow`. Write `ExternalReferences` tuples as `Consumer, Field, Target`, with an explicit empty array for these matrices. Reuse the temporary-root helpers from `tools/ci/test_asmdef_deps.py` where practical. Clean up temporary roots on success and failure.

From the candidate root run `python tools/ci/asmdef_verdict_test.py`. For each variant run `python tools/ci/check_asmdef_deps.py <temporary-root>`. Require exit 0 and `PASS` for acceptance. Require a nonzero exit and `FAIL` with source, target and missing-membership reason for rejection. Log the matching C# case and variant verdict in the UNITY bridge, with the rejection diagnostic where applicable. Retain a comparison artifact for each matrix with every variant, command, exit status, actual output, agreement with the corresponding C# assertion, comparison counts and durations. Expect agreement for each variant across all three matrices.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

### Candidate and UNITY verification

Run these commands from the candidate root with the locked tooling.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` on the live graph. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0 and all existing dependency cases pass without skips. |
| `python tools/ci/asmdef_verdict_test.py` | Exit 0 and all three matrices agree with the C# verdicts. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and explicit analyzer stages. |

- Preserve public static parameterless `Run()` and `FoundationGateTests.FoundationChecks_RunPasses`. Wire every C# fixture through this existing bridge. Keep `CheckProjectOutputs` with the 21 generated assemblies, script-presence and PlayMode constraint checks. Keep `Generation_PreservesBytesAndGuids` with both scratch generation passes and the output, byte and GUID comparisons.
- In UNITY run the Editor pinned in `ProjectSettings/ProjectVersion.txt` with `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <results-xml> -logFile <editor-log>`. Use fresh XML and Editor log paths outside the project and retain both artifacts. Require exit 0, successful compilation and a passing result for `FoundationChecks_RunPasses` and each legacy case, with zero skips. Use ordinary EditMode discovery for `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected`.
- Compare the candidate with its base for zero changes to resolved live edges and generated inventory, including added, modified or deleted outputs and companions, bytes, GUIDs and fingerprints. Record the existing legacy EditMode → Core edge unchanged and cite the approved one-edge quota from Scope.
- Report actual per-file additions and deletions, totals, final lengths, commands, outputs, exit statuses, test counts, results, durations, artifact pointers and remaining issues. The controller inserts Evidence after this step and owns reviews, reviewed SHAs and merging.
- Apply Architecture §10.1 to silent dependency and generation failures and the essential legacy gameplay cases. Appearance and feel changes require human visual acceptance with a screenshot or video and `pending human playtest` in both proof columns. Visual acceptance and Android build evidence are inapplicable for this Editor-test-only scope.

## Limits

| File | Numeric budget |
| --- | --- |
| `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs` | 260 changed test lines maximum against merged PR-006EBBA (`e953bbf`), measured at 210 lines. Maximum net growth 190, final size 400 lines maximum. |
| `tools/ci/asmdef_verdict_test.py` | 100 changed test lines maximum for the comparison matrix only. |
| `docs/tasks/PR-006EBBB.md` | 450 changed spec lines maximum. |

Plan estimates are 0 code and 350 changed test lines. Count additions plus deletions per file and across the 800-changed-line full PR cap for code, tests and spec. Architecture §1 caps C# test files at 400 lines and functions at 40 lines and 4 parameters. Apply the C# limits of 1 public and 3 nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs and records), 5 constructor dependencies, 10 public methods and 3 implemented interfaces. Apply nesting 3, cyclomatic complexity 10 and cognitive complexity 15. If the reservation is insufficient, stop and report `needs slicing`.

Use the locked versions and per-assembly restrictions in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore `FoundationGraphChecks.cs` to the pre-row version and remove the new Python comparison and task spec when reverting the whole row. Rerun the four inherited candidate-root commands and pinned UNITY EditMode bridge and legacy cases. Verify the restored base's live edges, including legacy EditMode → Core, and generated inventory, bytes, GUIDs and fingerprints.
