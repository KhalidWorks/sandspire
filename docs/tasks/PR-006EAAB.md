# PR-006EAAB — Foundation

<!-- Controller spec SHA-256: 80ece5f79dc8d948975e35eba8e29d0cb4ed417e93b43be0b6b578ebce07bc7b -->

## Scope

Activate explicit test assembly edge membership in the Python checker and migrate its temporary test roots in the same change. This is the Foundation phase (`foundation`), plan row PR-006EAAB, with Terra 6.2 as implementation writer and Fast Checks as the gate. The controller owns Unity EditMode and its evidence.

GDD §§14.4, 14.9 and 14.12 (ARCH-01 and ARCH-08) govern assembly dependencies and checks. Architecture §§3, 9 and 10.1 govern graph rules, delivery and regression coverage. The [unified contracts](../CONTRACTS.md) (ADR-0001) allow production assemblies to reference Foundation under the existing graph rules. The accepted [test assembly references ADR](../ADR/ADR-test-assembly-references.md) requires explicit membership for the three covered test assemblies, including their edges to Foundation and Contracts. The [C# 9 namespace ADR](../ADR/ADR-csharp9-block-namespaces.md) governs the block-scoped policy format.

Read `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` as UTF-8 from the specified candidate root using the Python standard library. Require a valid policy on every root, even for graphs with no test edges, with no fallback. Consume the PR-006EAAA `Entries` tuple format and use case-sensitive membership keyed by source and target. The consuming row, quota and baseline row are attribution metadata. Reject missing, unreadable or malformed policy with nonzero status and a diagnostic naming the policy path and reason.

Replace the old rules for `Sandspire.Tests.Core`, `Sandspire.Tests.PlayMode` and `Sandspire.Tests.Editor` with membership for every resolved internal direct edge. Include the source, target, reason for missing membership and existing `forbidden test refs` text in each rejection. Preserve cycle checks, production dependency rules and ceilings, production-to-test rejection, name and GUID resolution including external references, and discovery under `Assets/Tests/EditMode`. Keep the legacy `Sandspire.Tests.EditMode` to `Sandspire.Core` edge under existing graph checks, consistent with the five-edge ADR baseline.

Record internal test assembly edges and their line quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Consumers that add edges own their policy entries, quotas, generated outputs and fingerprints in their own rows. External references remain in `FoundationLayout.cs`. PR-006EAAB consumes the five existing policy entries and budgets zero policy edits or new graph edges.

Preserve all actual graph edges, asmdefs, asmrefs, generated outputs and fingerprints, existing GUIDs, `FoundationLayout.cs`, `FoundationChecks.CheckGraph`, the runner, packages, Unity settings and workflows. Generated additions, modifications and deletions are zero, including companions. Cloud CI and changes to assets, scenes, save formats, gameplay, appearance and feel are excluded.

## Dependencies

- PR-006EAAA

## Allowed paths
- `tools/ci/check_asmdef_deps.py`
- `tools/ci/test_asmdef_deps.py`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Candidate policy controls membership | `test_candidate_policy_swap` asserts that an identical graph passes with the edge listed and fails with it omitted, with source, target, membership reason and `forbidden test refs` in the diagnostic. | `tools/ci/test_asmdef_deps.py` | Candidate-root edge policy contract |
| Invalid policy fails closed | `test_invalid_policy_fails` independently asserts nonzero status, policy path and reason for missing, unreadable and malformed policy. | `tools/ci/test_asmdef_deps.py` | Required policy input and failure diagnostics |
| Atomic fixture migration | `test_test_assembly_targets` and `test_playmode_and_editor_targets` retain their passing and failing assertions with complete fixture-owned policies that explicitly list passing edges. Inspect setup and every temporary root for migration in the checker activation diff. | `tools/ci/test_asmdef_deps.py` discovery, fixture setup and assertions | Isolated candidate-root fixture contract |
| Existing graph protections | `test_names_and_guids`, `test_missing_and_engine_flag`, `test_cycles_and_forbidden`, `test_ceiling`, `test_package_guid` and `test_ambiguous_guid` preserve their existing assertions. Inspect unchanged production-to-test handling and legacy discovery. | `tools/ci/test_asmdef_deps.py` and checker diff | Production limits, cycles, engine flags and reference resolution |
| Baseline and delivery boundary | Inspect the five baseline edges and the legacy EditMode edge against the unchanged graph. Confirm the diff contains only the two implementation paths and this spec. | Candidate checker and generated-output results, policy source and candidate diff | Assembly graph, generated assets and fingerprints, GUIDs, scenes, save formats and project configuration |

## Tests

Run from the candidate root.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0 and `asmdef_deps: PASS` for the baseline graph and candidate policy. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0. All existing tests and both new tests pass, including each invalid-policy case. |
| `python tools/ci/check_generated.py` | Exit 0. Generated outputs match recorded fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list and its explicit analyzer stages. |
| `python -m unittest discover -s tools/ci -p test_asmdef_deps.py -v` | Exit 0. Every exact test name cited in Acceptance is discovered and passes. Inspect its actual assertions and fixture setup against the criterion. |

- Keep every existing test and assertion, including `test_test_assembly_targets`, `test_playmode_and_editor_targets`, `test_names_and_guids`, `test_missing_and_engine_flag`, `test_cycles_and_forbidden`, `test_ceiling`, `test_package_guid` and `test_ambiguous_guid`. Every temporary root starts with a complete, fixture-owned C# 9 block-scoped policy containing explicit membership for all its intended passing test edges. Never copy or extend the live policy. Land fixture migration with checker activation.
- In `test_candidate_policy_swap`, keep the asmdefs and references fixed and change only the fixture policy between runs. Inspect both exit statuses and the rejection diagnostic.
- In `test_invalid_policy_fails`, start each case from a complete fixture and independently make its policy missing, unreadable or malformed. Cause a deterministic read error even when chmod permissions would be bypassed. Assert nonzero status and the policy path and corresponding reason in each case.

Architecture §10.1 requires automated coverage of silent failures and focused coverage of essential gameplay cases. This checker slice covers silent policy failures. Require human visual acceptance for appearance and feel changes, with `pending human playtest` in both proof columns whenever required. Visual acceptance and Android evidence are inapplicable to this tooling-only row.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

Record the candidate diff paths, commands, actual outputs and exit statuses, test counts, durations, additions and deletions per file, and remaining issues. The controller inserts Evidence after this step and owns Unity EditMode execution and evidence, reviews, reviewed SHAs and merging.

## Limits

| Path | Line budget |
| --- | --- |
| `tools/ci/check_asmdef_deps.py` | 60 changed implementation lines |
| `tools/ci/test_asmdef_deps.py` | 60 changed test lines |
| `docs/tasks/PR-006EAAB.md` | 680 changed spec lines |

Plan estimates are 60 code and 60 test lines. The PR cap is 800 changed lines across code, tests and spec, counting additions and deletions together. Follow Architecture §1's applicable limits for modified code, including 40 lines and 4 parameters per function, nesting depth 3, cyclomatic complexity 10 and cognitive complexity 15. The row edits only Python tools and the spec. The C# file limits apply to their respective Unity file types.

Use the locked toolchain and the library restrictions in Dependencies §§3 and 7. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need. If the change exceeds the reserved budget, report `needs slicing`.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the two Python files and this spec to their pre-row state together so fixture setup and checker requirements stay aligned. Verify the graph, fingerprints and existing GUIDs against the pre-row state. Rerun the four candidate checks from the restored root.
