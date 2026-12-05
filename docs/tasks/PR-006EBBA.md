# PR-006EBBA — Foundation

<!-- Controller spec SHA-256: 01f3c8f70a9e519c2aacaa45470270fcb8cbf801c50b07e01add731b6a944405 -->

## Scope

Foundation phase (`foundation`), plan row PR-006EBBA, writer Terra 6.2. Fast Checks and the `test-assembly-adr` UNITY EditMode gate verify the candidate.

> نفّذ المحلّل المشترك واربطه بفحص المرشح الحي؛ أبقِ عينات السلف عاملة عبر جسر الاختبارات.

Apply GDD §§14.4, 14.7, 14.9 and 14.12 for dependency direction, staged asset loading and automated verification, and §§15.6–15.7 for regression evidence. Apply Architecture §§1, 3, 6, 8, 9 and 10.1, the unified contracts in `docs/CONTRACTS.md` and ADR-0001 for Foundation reference eligibility, the test-assembly reference ADR for direct internal membership and quotas, the C# 9 block-namespace ADR, and ADR-0005 in `docs/DEPENDENCIES.md` §§2, 3, 7 and 8, including the approved Localization exception.

### Shared validation

- Use one reusable resolver and validator for the live graph and inherited samples. Accept explicit graphs, resolution metadata and policies as inputs. Apply PR-006EBA's external policy from `FoundationLayout.cs` to the live graph and consume `TestAssemblyReferenceAllowlist.cs` as supplied for governed internal test edges and quotas. Keep both shared policies and their companions unedited.
- Keep the 21 generated-assembly output, script-presence and PlayMode constraint checks separate from live discovery. Live discovery includes `Sandspire.Tests.EditMode` and `Sandspire.Core` outside the generated tree. Preserve `UNITY_INCLUDE_TESTS` and existing `UNITY_EDITOR` behavior and run through ordinary Editor discovery.
- Resolve exact names and GUIDs using companion `.meta` files, including uniquely resolved authorized external GUIDs. Apply identical consumer, field and target rules by name or GUID. For both `references` and `precompiledReferences`, reject missing, ambiguous, unknown or unauthorized references with the source, field, original reference and reason.
- In `LiveContext`, retain every discovered asmdef by source identity. Report duplicate assembly names as ambiguity failures even when no reference names them. Validate both reference fields, `noEngineReferences` and the production-to-test ban on every discovered asmdef, including all duplicate-named sources. Name and GUID lookup must reject ambiguous matches.
- Declare an explicit literal per-assembly production allowed-target table in `FoundationChecks.cs` from Architecture §3 and `docs/CONTRACTS.md`, independent of discovered edges. Include exact sets for Runs, Editor, Composition, Presentation, UI, Content, Rooms, Economy and Movement as well as the remaining production modules. Runs lists Foundation and Contracts. Its orchestration ceiling grants zero unnamed feature targets. Presentation, UI, Content, Rooms, Economy and Movement each list Foundation and Contracts explicitly. For Composition and Editor, enumerate the documented modules for their roles using Architecture §3 rows 17–18 and cite the source rows in a code comment. Composition lists the documented runtime modules except itself. Editor lists the documented production modules for the Editor role, excluding itself. Give legacy `Sandspire.Core` an explicit empty outgoing policy.
- Enforce exact production and test membership on direct internal edges. Preserve production ceilings of 4 by default, 6 for Runs, Presentation, UI and Infrastructure, and 10 for Gameplay.Unity. Exclude Foundation and Contracts targets from production counting while still enforcing membership. Editor and Composition have count exemptions only. Reject edges from every production assembly, including Editor and Composition, to every test assembly, including legacy EditMode. Traverse only resolved internal edges for the DAG. Require `noEngineReferences` to be explicitly true for pure assemblies.

### Approved live legacy baseline

The owner-approved plan revision expressly authorizes this narrow task-spec exception to shared internal test membership for the live legacy baseline.

Consumer Sandspire.Tests.EditMode, target Sandspire.Core, field references, consuming row PR-006EBBA, quota one existing direct internal edge and zero new live edges.

The plan approval receipt is the merged PLAN-REV-34 controller plan (#81), commit `db28a67960e4ee717d55b17b1a98a57d4d56dcf1`, which records this authorization in the PR-006EBBA row of `docs/PR_PLAN.md` and `docs/plan/plan.json`. Retain the receipt with the authorization as evidence before restarting EBBA.

Declare the single membership and quota as a separate live-baseline policy input in `FoundationChecks.cs`, independent of observed edges. Bind it exclusively to `Sandspire.Tests.EditMode` in `references`. Apply the same membership validator to this input, the shared test policy and fixture policies. Use collision-safe quota assignment or explicitly diagnose a shared-policy collision. A collision grants no additional legacy targets. Keep legacy EditMode in resolution, the DAG and the production-to-test ban. Reject any additional legacy internal target and report it for separate authorization. The resolver and validator must apply membership on every internal edge. Both shared policies retain their supplied entries.

The general policy stores internal test references and quotas in `TestAssemblyReferenceAllowlist.cs` and external references in `FoundationLayout.cs`. Report any proposed new live edge, including needs discovered in this slice, with exact consumer, target, consuming row and requested quota for separate authorization under Architecture §9. Include the affected paths, companions, generated outputs and fingerprints for the authorized follow-up.

### Exclusions

PR-006EBBB owns the expanded fixture matrix, the three temporary-root Python verdict comparisons and their evidence. PR-006EC owns generator activation. Preserve live asmdefs, asmrefs, edges, shared policies, generated inventory and bytes, companions, GUIDs and fingerprints. Exclude changes to Python tools, runner checks, packages, lockfiles, project settings, cloud CI and workflows. This slice changes Editor test sources and the task spec. Scenes, assets, gameplay, appearance, feel and save formats are outside scope.

## Dependencies

- PR-006EBA supplies the shared external policy and Python validation. Its prerequisite PR-006EABB supplies the seven C# samples and shared test membership baseline, and PR-006EABA supplies the EditMode bridge and generated-output checks.

## Allowed paths

- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`
- `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Live discovery and shared resolution | `FoundationChecks_RunPasses` invokes `Run()` with the supplied live policies. Every asmdef is validated and duplicate names fail even when unreferenced. Unique GUIDs use the same field and consumer rules as names. | UNITY bridge and live resolver and discovery code in FoundationChecks.cs | Live asmdef and companion metadata resolution, external policy contract |
| Legacy baseline has exactly one authorized internal edge | `FoundationChecks_RunPasses` validates legacy EditMode through the shared membership path with the separate, consumer-bound quota. The base-to-candidate edge comparison records the existing Core edge unchanged. | UNITY bridge, PLAN-REV-34 receipt and live-edge comparison | Legacy EditMode and Core assembly contracts |
| Baseline membership | `BaselineEdges_MatchPythonMembership` accepts the five listed baseline edges and diagnoses each independent policy omission with the graph fixed. | UNITY bridge Editor log with acceptance and each omission verdict | Shared internal test membership |
| Equal-count DAG replacement | `SameCountDag_RequiresListedEdges` accepts the seven-edge listed DAG and diagnoses its resolved, equally sized unlisted replacement. | UNITY bridge Editor log with both verdicts | Direct test edge membership |
| Foundation and Contracts membership | `FoundationAndContracts_RequireMembership` accepts the listed pair and diagnoses each independent omission with the graph fixed. | UNITY bridge Editor log with acceptance and both omission verdicts | Foundation and Contracts test membership |
| Internal cycles are rejected | `Cycle_IsRejected` diagnoses a resolved internal cycle. | UNITY bridge sample | Internal assembly DAG |
| Missing references are rejected | `MissingReference_IsRejected` diagnoses the missing target with source, field, original reference and reason. | UNITY bridge sample | Assembly reference diagnostics |
| Production limits are preserved | `ProductionLimits_ArePreserved` verifies 4, 6 and 10 boundaries, each overflow, the two exempt targets and the two count-exempt consumers. | UNITY bridge sample | Production dependency ceilings |
| Production requires exact membership | `ProductionMembership_RejectsUnlistedRunsFeature` rejects a resolved Runs-to-feature edge absent from the documented set while within the count ceiling. `Run()` uses the same membership rule with the literal live table. | UNITY bridge sample and FoundationChecks.cs production table | Exact production dependency contract |
| Production cannot reference tests | `ProductionToTest_IsRejected` diagnoses ordinary production, Editor and Composition edges to tests, including legacy EditMode. | UNITY bridge sample | Production-to-test dependency ban |
| Pure assemblies require engine isolation | `Run()` requires `noEngineReferences` true for every pure assembly, including each duplicate-named source. | UNITY bridge and shared validator in FoundationChecks.cs | Pure assembly contract |
| Output checks and scratch generation remain intact | `FoundationChecks_RunPasses` invokes `Run()`, including `CheckProjectOutputs`, the 21-assembly, script and PlayMode checks, and `Generation_PreservesBytesAndGuids` with two scratch passes and output, byte and GUID comparisons. | UNITY EditMode XML and Editor log | Foundation generated outputs, companions and test-build constraints |
| Legacy dash baseline passes | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` pass through ordinary legacy discovery. | UNITY EditMode XML and Editor log | DashModel gameplay contract |
| Candidate stays within the reservation | The path and inventory comparison shows zero live-edge changes and zero generated additions, modifications, deletions, byte, GUID or fingerprint changes. All four candidate checks pass. | Candidate base comparison, generated check and Fast Checks | Live asmdefs, generated assets and fingerprints |

## Tests

Run every case assigned to or inherited by this slice without skips or environment gates. Use the same names in the Acceptance table and implementation under Lesson 15. Maintain all inherited C# assertions. Through the existing sample path, supply each of the seven inherited cases with a complete fixture-owned graph, resolution metadata, `noEngineReferences`, explicit empty reference fields where applicable, and independent production, internal test and external policies, including explicit empty policies. Do not read live policy or configuration to populate fixtures. Assign count-fixture membership independently of the observed graph edges.

- `BaselineEdges_MatchPythonMembership` accepts the five listed memberships with full `Sandspire.` names. Include Tests.Core → Foundation, Tests.PlayMode → Foundation and Gameplay.Unity, and Tests.Editor → Foundation and Editor. Remove each policy membership independently with the graph fixed. Assert source, target and missing membership.
- `SameCountDag_RequiresListedEdges` accepts the existing seven-edge listed DAG. Replace Tests.Core → Movement with Tests.Core → Content, preserving the graph's acyclicity, edge count and policy. Assert source, replacement target and missing membership.
- `FoundationAndContracts_RequireMembership` accepts the listed Tests.Core → Foundation and Tests.Core → Contracts pair. Omit each membership independently from the complete policy while keeping both graph edges. Assert source, omitted target and missing membership.
- `Cycle_IsRejected` asserts the cycle diagnostic on resolved internal edges with other checks satisfied. `MissingReference_IsRejected` independently asserts the unresolved-reference diagnostic, including source, field and original target.
- `ProductionLimits_ArePreserved` accepts at the ceiling and rejects one above it for Movement, Runs, Presentation, UI, Infrastructure and Gameplay.Unity as applicable. Include Foundation and Contracts as listed exempt targets and show Editor and Composition accept more than 10 listed references. Support the overflow edges in the fixture policies so the assertions isolate the count failure. Assert the over-limit source and reason.
- `ProductionMembership_RejectsUnlistedRunsFeature` uses the documented Runs membership (Foundation and Contracts) in an independently declared fixture policy. Add a resolved Runs → Combat edge to an otherwise valid acyclic graph. Verify the count is within 6 and assert source, target and missing production membership. Place this additional negative fixture in `FoundationChecks.cs` and execute it through the same validator in the bridge.
- `ProductionToTest_IsRejected` retains the existing ordinary production, Editor and Composition cases and covers legacy EditMode as a target. Use resolved, acyclic edges with valid counts and assert source, resolved target and production-to-test reason.
- `FoundationChecks_RunPasses` calls the existing public static parameterless `Run()` through `FoundationGateTests`. It runs live validation, all inherited samples and the added negative, `CheckProjectOutputs`, the generated assembly script and PlayMode checks with `UNITY_INCLUDE_TESTS`, and `Generation_PreservesBytesAndGuids`. Preserve both scratch generation passes and the output inventory, byte and GUID comparisons.
- Run `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` as ordinary legacy EditMode cases with their existing assertions.
- The UNITY gate runs the pinned Editor from `ProjectSettings/ProjectVersion.txt` on the candidate using `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults <results-xml> -logFile <editor-log>`. Use fresh artifact paths outside the project. Expect exit 0, successful compilation and a discovered passing XML result for the bridge and each legacy case with zero skips. Retain XML and Editor log. Record the accepted and rejected variants of the five-member baseline, seven-edge DAG and Foundation and Contracts pair in the bridge log, including each fixed-graph omission and the equal-count replacement. Identify the actual diagnostic for each rejection. The samples execute inside the bridge result.

The writer runs the following commands from the candidate root.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` on the live graph. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0 and all existing dependency cases pass without skips. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and explicit analyzer stages. |

Compare candidate and pre-row base for changed paths, resolved live edges, generated inventory including companions, bytes, GUIDs and fingerprints. Require zero differences for live edges and generated artifacts. Record `Sandspire.Tests.EditMode → Sandspire.Core` as an existing, unchanged live edge and cite the approved one-edge scope, quota and receipt above. Report actual command outputs and statuses, case counts, results, durations, per-file additions plus deletions, final lengths and remaining issues. Record fixes only with gate evidence. The controller inserts Evidence after this step and owns reviews, reviewed SHAs and merging.

Architecture §10.1 limits automated checks here to silent validation failures and existing essential gameplay cases. Require human visual acceptance for appearance and feel changes with `pending human playtest` in both proof columns and a screenshot or video. Visual acceptance and Android build evidence are inapplicable to this Editor-test-only slice.

## Limits

| File | Budget |
| --- | --- |
| `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | 320 changed test lines maximum from a 189-line baseline, 161 maximum net growth, 350 final lines maximum. |
| `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs` | 140 changed test lines maximum from a 131-line baseline, 79 maximum net growth, 210 final lines maximum. |
| `docs/tasks/PR-006EBBA.md` | 340 changed spec lines maximum. |

Plan estimates are 0 code and 460 changed test lines. Count additions plus deletions per file and across the 800-changed-line PR cap for code, tests and spec. Apply the Architecture §1 C# test file ceiling of 400 and Editor tool ceiling of 350, with the stricter row limits above. Functions have a 40-line and 4-parameter ceiling. Files have at most 1 public and 3 nonpublic top-level types. Classes have at most 12 fields (20 for logic-free DTOs and records), 5 constructor dependencies, 10 public methods and 3 implemented interfaces. Nesting is capped at 3, cyclomatic complexity at 10 and cognitive complexity at 15. Stop and report `needs slicing` if the reservation is insufficient.

Use locked versions and per-assembly restrictions from `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore both C# test files to their pre-row versions and remove this spec when reverting the whole row. Rerun the four candidate-root checks and the pinned UNITY bridge and legacy baseline. Verify the original live edges, including legacy EditMode → Core, and confirm matching generated inventory, bytes, GUIDs and fingerprints against the restored base.
