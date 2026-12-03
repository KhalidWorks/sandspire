# PR-006EAA — Foundation

<!-- Controller spec SHA-256: 29b407f9c26d5a78bf3fcde80d5abb875dffed8c713438a3eca41613c23df820 -->

Phase Foundation, workstream `foundation`. Writer Terra 6.2. Plan estimate 70 code lines and 60 test lines. Gates `phase.contracts` and `test-assembly-adr`.

## Scope

- Establish the shared direct internal test-reference policy and enforce it through the existing Python checker entry point. GDD §§14.2, 14.4, 14.9 and 14.12 (ARCH-01 and ARCH-08) govern assembly boundaries and verification. Apply Architecture §§1, 3, 9 and 10.1 and the assembly and testing decisions in `docs/CONTRACTS.md` (Owner decisions 2–3, ADR-0001). Use the accepted `docs/ADR/ADR-test-assembly-references.md` and its recorded decision of 2026-12-02.
- Record the baseline entries below and the consuming row's line quota in `TestAssemblyReferenceAllowlist.cs`. The 35-line source allocation is shared across these entries. Each future consumer records its own assembly, target, row and quota in that source, including edges discovered during preparation or implementation. Coordinate any reservation change with the controller before implementation. An authorized consumer that changes edges records all generated additions, modifications and removals with their metadata and updates fingerprints in the same PR while preserving existing GUIDs.
- Read the C# policy from the candidate project root using the Python standard library. Require a well-defined, validated data format and fail with a diagnostic and nonzero exit on a missing, unreadable or malformed policy. Check membership for every actual direct internal edge from the three test assemblies after name or GUID resolution, including Foundation and Contracts. Keep the production graph rules, reference resolution, cycle detection and legacy EditMode path.
- External references stay in `FoundationLayout.cs`. Generator wiring and Unity graph enforcement are outside this slot. Exclude asmdef edge changes, generated outputs and their metadata, baseline fingerprints, existing GUIDs, package and lock changes, gameplay, assets beyond the new editor source and its metadata, scenes, save formats, runner changes, cloud CI and workflows. Generated-output inventory for this row has zero additions, modifications and removals.

| Test assembly | Direct internal target | Consuming row |
| --- | --- | --- |
| Sandspire.Tests.Core | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Gameplay.Unity | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Editor | PR-006EAA |

## Dependencies

- PR-004A
- PR-006DB

## Allowed paths
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta`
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
| Baseline policy | `BaselinePolicyMatchesCurrentEdges` confirms all five current edges, consuming row and source quota | C# policy and candidate checker output | Three test assembly reference contracts |
| Candidate source | `CandidatePolicyControlsMembership` changes only the fixture root's C# policy and observes the verdict change for the same graph | `tools/ci/test_asmdef_deps.py` | Candidate-root checker contract |
| Corrupt policy | `InvalidPolicyFailsClosed` requires a nonzero exit and a policy diagnostic for missing or corrupt input | `tools/ci/test_asmdef_deps.py` | Checker failure and diagnostic contract |
| Test-edge membership | `MembershipGovernsDag` accepts a DAG with Foundation, Contracts and five other listed targets, then rejects a resolved unlisted replacement with the same edge count and diagnoses the source assembly, target assembly and missing membership | `tools/ci/test_asmdef_deps.py` | Direct internal test reference contract |
| Foundation and Contracts | `FoundationAndContractsRequireMembership` removes each target separately from policy while retaining its resolved graph edge and checks rejection | `tools/ci/test_asmdef_deps.py` | Foundation and Contracts test reference contract |
| Graph regressions | `ExistingGraphRulesHold` covers production dependency limits, production-to-test prohibition, pure assembly flags, cycles, name and GUID resolution, missing or ambiguous references and the legacy EditMode assembly path | `tools/ci/test_asmdef_deps.py` and candidate checker output | Production graph and legacy test assembly contracts |
| Output stability | `GeneratedOutputsUnchanged` requires generated checks to pass and the candidate diff to contain only reserved files | `check_generated.py` and candidate diff against base | Generated asmdefs, metadata, fingerprints and GUIDs |
| Controller Unity gate | Candidate compiles and existing Unity EditMode tests pass | Controller Unity EditMode result | Editor source and existing EditMode suite |

## Tests

From the candidate root, run each command directly and record its result.

- `python tools/ci/check_asmdef_deps.py .` exits 0 and prints `asmdef_deps: PASS`.
- `python tools/ci/test_asmdef_deps.py` exits 0 with all existing and new cases passing. Use isolated candidate-root fixtures and run them unconditionally. Reuse existing regression coverage. Test silent policy and graph failures under Architecture §10.1. For gameplay changes, cover essential cases and one or two edge cases. This tooling slot has no gameplay changes.
- `python tools/ci/check_generated.py` exits 0 and prints `generated: PASS`. Inspect the candidate diff against base for the reserved implementation paths and task spec only.
- `python tools/ci/run_all.py` exits 0 and prints `ALL: PASS`. In an authorized change to the runner's checks, update both aggregate tests and run `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally, expecting exit 0 from both. Derive expected check counts from the runner's checks list. Runner edits are excluded from this slot.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

The controller alone runs Unity EditMode and records the compile and test results. Require human visual acceptance for appearance and feel changes, with a screenshot or video for a visual change. Visual acceptance, human playtest and Android evidence are inapplicable to this tooling-only slot.

## Limits

- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` — 35 changed code lines and a 350-line Editor tool file cap.
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta` — 5 changed lines.
- `tools/ci/check_asmdef_deps.py` — 30 changed code lines.
- `tools/ci/test_asmdef_deps.py` — 60 changed test lines.
- `docs/tasks/PR-006EAA.md` — 100 lines for the task spec before controller Evidence.
- Architecture §1 caps functions at 40 lines and 4 parameters, nesting at 3, cyclomatic complexity at 10 and cognitive complexity at 15. For C#, allow 1 public top-level type and up to 3 nonpublic top-level types per file, 12 fields per class (20 for a logic-free DTO or record), 10 public methods, 3 implemented interfaces and 5 constructor dependencies.
- The PR cap is 800 changed lines, counting additions and deletions across code, tests and the task spec. If the scope exceeds the cap, stop and report `needs slicing`.
- If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need.
- Report changed files, commands and actual results, test counts and duration, added and deleted lines, and remaining issues. The controller inserts Evidence after spec preparation and owns reviews, reviewed SHAs and merging.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation as a unit to its pre-slot base, restoring the Python checker and tests and removing the new C# policy and its .meta companion together. Rerun the four candidate-root commands in Tests and expect the restored baseline to pass. Verify that the generated outputs, fingerprints and existing GUIDs match the base.
