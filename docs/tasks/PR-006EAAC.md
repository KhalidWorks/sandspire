# PR-006EAAC — Foundation

<!-- Controller spec SHA-256: a457ccc04bac5cf6deaacf6e2881e60ba6e7f452feb98953c91ad22724c861f7 -->

## Scope

أكمل اختبارات انحدار سياسة الحواف وأدلة القبول. خصّص 55 سطر اختبار.

Complete the Python assembly graph regression suite for plan row PR-006EAAC in the Foundation phase (`foundation`). Terra 6.2 implements the row. Fast Checks is the gate.

GDD §§14.4, 14.9 and 14.12 (ARCH-01 and ARCH-08) govern the dependency graph and its checks. Follow Architecture §§1, 3, 9 and 10.1, the [unified contracts](../CONTRACTS.md) and ADR-0001 for Foundation references, the accepted [test assembly references ADR](../ADR/ADR-test-assembly-references.md) for explicit membership, and the [C# 9 namespace ADR](../ADR/ADR-csharp9-block-namespaces.md) for block-scoped fixtures. Keep the legacy EditMode assembly under the existing graph checks.

Record internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-006EAAA supplied the five baseline edges under the shared 35-line source quota with original PR-006EAA attribution. This row adds synthetic edges inside temporary fixtures only and reserves zero lines for live policy changes. Coordinate any discovered live-edge need with the controller under Architecture §9 so the consuming row budgets the policy changes and owns regeneration, companions and fingerprints.

Preserve every existing test and assertion. Preserve the actual graph edges, asmdefs, asmrefs, generated outputs and fingerprints, existing GUIDs, live policy and its companion, `FoundationLayout.cs`, `FoundationChecks.CheckGraph`, the Python checker, the runner, packages, Unity settings and workflows. Generated additions, modifications and deletions total zero, including .meta files. Exclude cloud CI and changes to assets, scenes, save formats, gameplay, appearance and feel.

## Dependencies

- PR-006EAAB supplies the candidate-root policy checker and fixture migration. Its prerequisite PR-006EAAA supplies the baseline policy source and Unity companion.

## Allowed paths
- `tools/ci/test_asmdef_deps.py`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Candidate policy controls a fixed graph | `test_candidate_policy_swap` asserts success with membership and nonzero exit without it, naming the source, target, membership reason and `forbidden test refs`. | `tools/ci/test_asmdef_deps.py` | Candidate-root policy lookup and diagnostic contract |
| Invalid policy fails closed | `test_invalid_policy_fails` asserts nonzero exit, policy path and specific reason independently for missing, unreadable and malformed policy. | `tools/ci/test_asmdef_deps.py` | Required policy input and diagnostics |
| All seven listed edges pass | `test_listed_dag` asserts exit 0 with seven actual direct edges to resolved, listed targets in an acyclic fixture. | `tools/ci/test_asmdef_deps.py` | Membership acceptance above the old test edge limits |
| Membership governs same-count replacements | `test_membership_with_same_edge_count` asserts a passing baseline and nonzero exit after swapping one listed edge for a resolved unlisted edge, with source, target and membership reason. | `tools/ci/test_asmdef_deps.py` | Direct internal test edge rejection |
| Foundation and Contracts require membership | `test_foundation_and_contracts_require_membership` asserts success with both listed and rejection naming the omitted target and membership reason after each independent policy removal with edges fixed. | `tools/ci/test_asmdef_deps.py` | Test edges to Foundation and Contracts |
| Legacy EditMode path is scanned | `test_legacy_editmode_path` asserts nonzero exit and a diagnostic containing the fixture-relative asmdef path and missing internal target. It fails when legacy directory discovery is disabled. | `tools/ci/test_asmdef_deps.py` and local mutation run | Legacy EditMode discovery and missing reference diagnostics |
| Reference resolution and engine flags | `test_names_and_guids` asserts acceptance by name and internal GUID. `test_missing_and_engine_flag` asserts nonzero exit with missing-name and engine-flag diagnostics, plus an unresolved-GUID diagnostic in a separate invocation. `test_package_guid` asserts acceptance of an external package GUID. `test_ambiguous_guid` asserts the ambiguity diagnostic. | `tools/ci/test_asmdef_deps.py` | Internal names, external packages, engine flags and GUID resolution |
| Production graph protections | `test_cycles_and_forbidden` checks the cycle and forbidden production edge diagnostics and independently asserts rejection of a resolved production-to-test edge. `test_ceiling` retains the Runs diagnostic for seven counted internal references against its limit of six. | `tools/ci/test_asmdef_deps.py` | Production dependency graph and numeric ceiling |
| Baseline edges and change boundary are preserved | `test_test_assembly_targets` and `test_playmode_and_editor_targets` retain their fixture assertions accepting listed edges and rejecting unlisted targets. Verify the five live edges against the first slice and limit the candidate diff to the test file and this spec. | `tools/ci/test_asmdef_deps.py`, `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta`, candidate checker and fingerprint results, candidate diff | Core, PlayMode and Editor assembly contracts, Unity assets and GUIDs, project configuration |

## Tests

Run from the candidate root.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` on the live candidate graph. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0. Every existing test and the four new regressions pass. |
| `python -m unittest discover -s tools/ci -p test_asmdef_deps.py -v` | Exit 0. Every exact name cited in Acceptance is discovered and passes with the candidate checker. Inspect the actual assertions and fixtures against every pointer. |
| `python tools/ci/check_generated.py` | Exit 0 and `generated: PASS` with matching fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and its explicit analyzer stages. |

- Give every temporary root a complete, self-contained fixture-owned C# 9 block-scoped policy. Never copy or extend the live policy. Preserve `test_candidate_policy_swap` with a fixed graph and `test_invalid_policy_fails` with a complete starting fixture for each invalid case and a deterministic unreadable case.
- In `test_listed_dag`, create all seven target assemblies and reference each from the covered test source. Include Foundation, Contracts and five other distinct targets. List each actual edge in the fixture policy and assert exit 0.
- In `test_membership_with_same_edge_count`, start from a passing listed graph, then replace one reference with a resolved unlisted target at the same edge count. Keep the fixture policy fixed and assert nonzero exit plus source, target and missing membership reason.
- In `test_foundation_and_contracts_require_membership`, start with both edges present and listed. Omit each entry in an independent case, with both references still present. Assert nonzero exit and diagnostics naming the source, omitted target and membership reason.
- In `test_legacy_editmode_path`, place `Sandspire.Tests.EditMode.asmdef` in `Assets/Tests/EditMode` with assembly name `Sandspire.Tests.EditMode` and a missing internal reference. Assert nonzero exit and a diagnostic with both `Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef` and the missing target. Run the same test against a temporary checker copy that excludes only `Assets/Tests/EditMode` from the recursive discovery. Leave other discovery and validation intact. Record its assertion failure and confirm that the same test passes with the candidate checker. Keep the temporary checker and its changes out of the diff.
- Preserve `test_names_and_guids`, `test_missing_and_engine_flag`, `test_ceiling`, `test_test_assembly_targets`, `test_playmode_and_editor_targets`, `test_package_guid` and `test_ambiguous_guid` with every existing assertion. In `test_cycles_and_forbidden`, retain the cycle and forbidden-reference assertions and add an independent production-to-test case with a resolved test target and a diagnostic identifying the rejected edge.
- Compare the candidate diff with the pre-row base, including added and deleted paths. Confirm only `tools/ci/test_asmdef_deps.py` and this spec are in scope. Check actual graph edges and existing GUIDs against the pre-row base. Verify the live policy and its companion against PR-006EAAA. The five baseline edges are Core to Foundation, PlayMode to Foundation and Gameplay.Unity, and Editor tests to Foundation and Editor.

Under Architecture §10.1, automate silent failures and essential gameplay cases. This tooling row covers silent graph-check failures. Require human visual acceptance for changes to appearance or feel, using `pending human playtest` in both proof columns for those criteria. Visual acceptance and Android evidence are inapplicable to this row.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

Record the commands, actual outputs and exit codes, test counts and results, durations, additions and deletions per file, and remaining issues. The controller inserts Evidence after this step and owns Unity EditMode execution and evidence, reviews, reviewed SHAs and merging.

## Limits

| Path | Line budget |
| --- | --- |
| `tools/ci/test_asmdef_deps.py` | 55 changed test lines |
| `docs/tasks/PR-006EAAC.md` | 745 changed spec lines |

Plan estimates are 0 code lines and 55 test lines. The cap is 800 changed lines across code, tests and the spec, counting additions and deletions together. Follow Architecture §1 for applicable code limits, including 40 lines and 4 parameters per function, nesting depth 3, cyclomatic complexity 10 and cognitive complexity 15. The file-type ceilings for C# logic, Editor tools and tests apply to their respective Unity files. This row edits Python tests and the task spec. Stop and report `needs slicing` if the reservation is insufficient.

Use the locked toolchain and the library restrictions in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the test file to its pre-row version and remove this row's spec. Verify the restored graph and fingerprints with the four candidate-root checks above and compare existing GUIDs with the pre-row base.
