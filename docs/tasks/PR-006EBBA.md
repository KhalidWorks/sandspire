# PR-006EBBA — Foundation

<!-- Controller spec SHA-256: 6df3f7c1aa33993cc09ab010f8795eccd953730dc29eb3e24f8b5eb6634ed716 -->

## Scope

Foundation phase (`foundation`), plan row PR-006EBBA, gates `phase.contracts` and `test-assembly-adr`. Writer Terra 6.2.

نفّذ المحلّل المشترك واربطه بفحص المرشح الحي؛ أبقِ عينات السلف عاملة عبر جسر الاختبارات.

Apply GDD §§14.2, 14.4, 14.7, 14.9 and 14.12 for dependency direction, staged asset loading and gate coverage, §§4.1–4.2 for the legacy movement baseline, and §§15.6–15.7 for regression evidence. Apply Architecture §§1, 3, 6, 8, 9 and 10.1, the unified contracts and ADR-0001 in `docs/CONTRACTS.md`, the test-assembly reference and C# 9 block-namespace ADRs, the Localization dependency ADR and ADR-0005 in `docs/DEPENDENCIES.md`.

- Wire the live candidate and fixture-owned inputs through one reusable resolver and validator. Accept explicit graphs, resolution metadata and policies for both paths. Discover the live graph independently of the 21 generated-assembly inventory, script-presence and PlayMode constraint checks. Include legacy `Sandspire.Tests.EditMode`, its direct `Sandspire.Core` edge and resolution metadata for external targets.
- Resolve exact names and GUIDs through companion `.meta` files, including unique authorized external GUIDs. Apply the same consumer and field rules to name and GUID references. Reject missing, ambiguous, unknown and unauthorized references in `references` and `precompiledReferences`. Report the source, field, original reference and reason.
- Consume `TestAssemblyReferenceAllowlist.cs` for governed internal test references and quotas and `FoundationLayout.cs` for external references, as supplied by the predecessor. Both shared policy files are outside the edit reservation. Preserve PR-006EBA's consumer, field and target restrictions, including the P0 Localization exception for approved `Unity.ResourceManager` APIs and the restriction on direct Addressables references. Legacy EditMode's only external permissions are `UnityEngine.TestRunner` and `UnityEditor.TestRunner` in `references` and `nunit.framework.dll` in `precompiledReferences`.
- Supply exact live production membership independently of observed edges, including Editor and Composition. Give legacy `Sandspire.Core` an explicit empty outgoing policy. Reject any direct production edge outside membership, including within the count ceiling. Count only resolved internal edges. Preserve the 4/6/10 ceilings and the Foundation and Contracts target exemptions. Editor and Composition are exempt from counts only. Reject ordinary production, Editor and Composition edges to every test assembly, including legacy EditMode. Traverse only resolved internal edges for the DAG and require `noEngineReferences` true for pure assemblies.
- The owner-approved [PR-006EBBA plan row](../PR_PLAN.md) authorizes this narrow exception to shared internal test membership for the live legacy baseline. Retain the plan approval receipt as evidence before restarting EBBA. Carry the authorized scope and quota exactly as follows.

  > Consumer Sandspire.Tests.EditMode, target Sandspire.Core, field references, consuming row PR-006EBBA, quota one existing direct internal edge and zero new live edges.

- Declare that exact membership as a separate live-baseline policy input in `FoundationChecks.cs`, independent of observed edges. Enforce it with the same shared membership validator used for governed test assemblies and fixtures. Keep legacy EditMode in resolution, the DAG and the production-to-test ban. Reject any additional legacy internal target. The resolver and validator must enforce membership on every applicable path, with zero grants appended to the shared policies.
- For any newly proposed live edge, report the consumer, target, consuming row and quota to the controller for separate authorization under Architecture §9. In the authorized row, record internal test edges and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs` and keep external references in `FoundationLayout.cs`.
- Preserve the public parameterless `Run()`, the `FoundationGateTests` bridge, `CheckProjectOutputs` and `Generation_PreservesBytesAndGuids`. Keep all seven predecessor samples compiling and executing through the shared path. PR-006EBBB owns the expanded fixture matrix and the three temporary-root Python verdict comparisons and their evidence. Generator activation belongs to PR-006EC.
- Exclude changes to runtime code, both shared policies, asmdefs, asmrefs, Unity companions, generated inventory, bytes, GUIDs and fingerprints, package declarations and locks, project settings, gameplay, assets, scenes, save formats, appearance and feel, Python tools and runner, cloud CI and workflows.

## Dependencies

- PR-006EBA supplies the shared live external policy, candidate-root Python checks and inherited graph baseline.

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
| Live and fixture entry points | `FoundationChecks_RunPasses` calls public parameterless `Run()` and exercises the shared validator on the live graph and all inherited fixture cases. The live path reads both shared policies and the independently declared production and legacy memberships. | UNITY bridge XML and Editor log, plus candidate source | Assembly graph and policy input contracts |
| Exact reference resolution and external authorization | `FoundationChecks_RunPasses` exercises live resolution using exact identities and consumer and field grants. `MissingReference_IsRejected` checks a missing reference with source, field, original reference and reason. The shared path applies these diagnostics to missing, ambiguous, unknown and unauthorized references in both fields and applies identical policy to name and GUID forms. | UNITY bridge and resolver source. Expanded external and resolution fixtures are assigned to PR-006EBBB. | Assembly and DLL references, companion metadata, external policy |
| Baseline test membership | `BaselineEdges_MatchPythonMembership` accepts all five memberships and rejects each independent omission with the graph fixed. | UNITY bridge evidence for the complete baseline and each omission | Governed test assembly membership |
| Listed DAG membership | `SameCountDag_RequiresListedEdges` accepts the listed seven-edge DAG and rejects its equal-count replacement with policy fixed. | UNITY bridge evidence for both variants | Direct test membership and dependency DAG |
| Foundation and Contracts membership | `FoundationAndContracts_RequireMembership` accepts the listed pair and rejects each independent omission with the graph fixed. | UNITY bridge evidence for the pair and both omissions | Test membership for Foundation and Contracts |
| Internal DAG and pure assemblies | `Cycle_IsRejected` isolates an internal cycle. `FoundationChecks_RunPasses` validates the live DAG using only resolved internal edges and requires `noEngineReferences` true for pure assemblies. | UNITY bridge and shared validator source | Dependency DAG and pure assembly isolation |
| Exact production membership and ceilings | `ProductionLimits_ArePreserved` covers the 4, 6 and 10 ceilings and their overflows, target exemptions and Editor and Composition count exemptions. It rejects an in-limit production edge outside membership. | UNITY bridge and count and membership diagnostics | Production dependency membership and ceilings |
| Production-to-test ban | `ProductionToTest_IsRejected` preserves rejection for ordinary production, Editor and Composition. `FoundationChecks_RunPasses` applies the same ban to the live graph, including legacy EditMode as a test target. | UNITY bridge and shared validator source | Production-to-test dependency contract |
| Approved legacy baseline | `FoundationChecks_RunPasses` validates the one declared legacy EditMode to Core membership with the shared validator. Base comparison records the existing edge and zero new live edges. | UNITY bridge, base comparison and owner-approved plan receipt | Legacy EditMode and Core assembly dependency |
| Generated inventory and repeatability | `CheckProjectOutputs` preserves layout and metadata checks, with separate generated inventory, script and PlayMode constraint checks. `Generation_PreservesBytesAndGuids` compares output paths, bytes and GUIDs after both scratch passes. Base comparison reports zero generated inventory, byte, GUID or fingerprint changes. | UNITY bridge, candidate generated check and base comparison | 21 generated assembly outputs, Unity metadata and fingerprints |
| Legacy movement baseline | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` all pass in ordinary EditMode discovery. | Fresh UNITY XML and Editor log for the legacy cases | Legacy dash input, charge and gravity behavior |

## Tests

Run every assigned or inherited case without skips or environment gates. Under Architecture §10.1, use automated checks for silent dependency failures and essential gameplay. Changes to appearance or feel require human visual acceptance, a screenshot or video and `pending human playtest` in both proof columns. Visual acceptance and Android evidence are inapplicable to this test-source slice.

In `FoundationGraphChecks.cs`, migrate all seven inherited samples to explicit fixture-owned graphs, resolution metadata and policies. Supply `noEngineReferences`, explicit empty fields and empty policies where applicable. Keep graphs and policies independent of live data and declare membership independently of observed edges. Preserve the existing C# assertions and execute each sample through `Run()` under `FoundationChecks_RunPasses` using the shared resolver and validator.

- `BaselineEdges_MatchPythonMembership` accepts the five listed direct edges (Core tests to Foundation, PlayMode tests to Foundation and Gameplay.Unity, Editor tests to Foundation and Editor) and rejects each independent removal from the policy with the graph fixed. Assert the source, target and missing membership for each rejection.
- `SameCountDag_RequiresListedEdges` accepts the inherited listed seven-edge DAG. With the policy fixed, replace the Tests.Core to Movement edge with Tests.Core to Content. Assert rejection for missing membership despite equal count and acyclicity.
- `FoundationAndContracts_RequireMembership` accepts the inherited Tests.Core pair and rejects each independent policy omission with the graph fixed. Assert the source, target and missing membership for each rejection.
- `Cycle_IsRejected` gives both internal cycle edges membership and satisfies other rules. Assert the cycle and its assembly.
- `MissingReference_IsRejected` exercises the inherited unresolved target. Assert the source, field, original reference and missing reason.
- `ProductionLimits_ArePreserved` keeps the existing count cases at and above the relevant ceilings, Foundation and Contracts target exemptions and the Editor and Composition 11-edge cases. Provide independently declared memberships for the count fixtures, including the overflow edges where needed to isolate count failures. Add an in-limit unlisted production edge and assert missing membership.
- `ProductionToTest_IsRejected` retains the Movement, Editor and Composition cases and verifies source, resolved test target and the production-to-test diagnostic.
- `CheckProjectOutputs` keeps output and companion metadata checks. Also keep the generated-only count of 21, script-presence and `UNITY_INCLUDE_TESTS` PlayMode constraint checks separate from discovery of the full live graph. `Generation_PreservesBytesAndGuids` retains both scratch generation passes, output inventory, byte and GUID comparisons and scratch cleanup.

For the UNITY gate, use Unity Editor 6000.6.10f1 (40e81493c67d), pinned in `ProjectSettings/ProjectVersion.txt`. With `UNITY_EDITOR` set to that executable, run from the candidate root with fresh artifact paths outside the checkout.

```sh
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$UNITY_RESULTS" -logFile "$UNITY_LOG"
```

Expect successful compilation and passing fresh XML and Editor log for `FoundationChecks_RunPasses` and the ordinary legacy suite in `Assets/Tests/EditMode`. Confirm `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut` and `ZeroSwipeIsRejected` explicitly. Record per-variant UNITY bridge evidence for the five baseline memberships and each fixed-graph omission, the listed DAG and its equal-count replacement, and the listed Foundation and Contracts pair and each fixed-graph omission. Include the actual accepted or rejected verdict and the diagnostic for each rejection.

The writer runs these commands from the candidate root.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` for the live candidate. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0 with every existing case passing and zero skips. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive the expected check count from the checks list and explicit analyzer stages. |

Compare the candidate to the pre-row base and record zero live edge changes and zero generated inventory additions, modifications or deletions, including companions, with matching bytes, GUIDs and fingerprints. Record `Sandspire.Tests.EditMode → Sandspire.Core` as an existing, unchanged live edge and cite the approved one-edge baseline scope and quota and retained plan approval receipt. Verify the change reservation and report per-file additions, deletions and totals, commands and actual outputs, counts, results, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

| File | Budget |
| --- | --- |
| `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | 320 changed test lines maximum, 189 baseline lines, 161 maximum net growth, 350 final lines maximum. |
| `Assets/_Sandspire/Tests/Editor/FoundationGraphChecks.cs` | 140 changed test lines maximum, 131 baseline lines, 79 maximum net growth, 210 final lines maximum. |
| `docs/tasks/PR-006EBBA.md` | 340 changed spec lines maximum. |

Plan estimates are 0 code and 460 test lines. Count additions plus deletions against each file allocation and the full 800-changed-line PR cap across code, tests and task spec. Apply Architecture §1's 400-line test-file limit and the tighter row limits above. Methods have at most 40 lines and 4 parameters. Allow 1 public and at most 3 nonpublic top-level types per file, 12 fields per class (20 for logic-free DTOs or records), 5 constructor dependencies, 10 public methods and 3 implemented interfaces per class. Nesting is capped at 3 and cyclomatic and cognitive complexity at 10 and 15. Stop and report `needs slicing` if the reservation is insufficient.

Use the locked versions and per-assembly restrictions in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report NEEDS_LIBRARY: yes, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore both Editor test sources to their pre-row versions. Remove this spec when reverting the whole row. Rerun the four candidate-root checks and pinned UNITY EditMode gate against the restored baseline. Verify the legacy EditMode to Core edge and matching live edge and generated inventories, bytes, GUIDs and fingerprints against the pre-row base.
