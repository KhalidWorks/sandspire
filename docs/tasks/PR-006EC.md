# PR-006EC — Foundation

<!-- Controller spec SHA-256: cb2d654f0d870cea66736836e4197632bc17825e761352f6cdde878b76c6231e -->

## Scope

Plan row PR-006EC. Phase Foundation, gate `foundation`. Writer Terra 6.2. Activate the three Foundation test assemblies using the existing package lock under GDD §§14.4, 14.9 and 14.12 (ARCH-01, ARCH-07, ARCH-08), Architecture §§1, 3, 6, 9 and 10.1, and Dependencies §§3, 6 and 7. Apply the assembly graph, deterministic generation and stable identity rules from `docs/CONTRACTS.md` (ADR-0001), the accepted `docs/ADR/ADR-test-assembly-references.md`, and the controller's `foundation-test-asmdefs` contract.

- Make FoundationLayout consume the internal grants from TestAssemblyReferenceAllowlist. Preserve the five seed grants and their provenance (consuming row PR-006EAAA, shared quota 35, baseline row PR-006EAA): Tests.Core → Foundation, Tests.Editor → Foundation and Editor, Tests.PlayMode → Foundation and Gameplay.Unity. All assembly names have the Sandspire prefix.
- Record each necessary additional internal edge, including edges discovered during implementation, in TestAssemblyReferenceAllowlist with the exact consumer, target, consuming row and shared row quota. Charge this row's additions to its 5 changed-line reservation and keep the source table within its original 30-line allowance. Regenerate outputs and fingerprints in the same change. Refer any grant requiring a plan revision to the controller under Architecture §9.
- Keep external reference policy in FoundationLayout. Activate a reference only for a present, authorized consumer, in the authorized asmdef field, when the approved package is available from the locked package inputs. Apply the existing policy to the UTF runner assemblies, NUnit and approved performance testing references. Preserve Core and Editor as Editor-only and constrain PlayMode with `UNITY_INCLUDE_TESTS`, excluding the Editor runner from PlayMode and keeping test assemblies out of ordinary player builds.
- Regenerate the three existing test asmdefs and refresh their fingerprints atomically. Generated inventory relative to the pinned base is three modified, zero added and zero deleted. The three companion files and their GUIDs must match that base byte for byte. Only the three corresponding digest values may change in the generation manifest.
- Preserve production membership and ceilings, the production-to-test ban, cycle and unknown-reference rejection, and the approved legacy EditMode baseline. Exclude gameplay, balance, runtime and save contracts, scenes, prefabs, packages and locks, project settings, runner and checker source changes, cloud CI, and workflows.

## Dependencies

- PR-006EBBB supplies the shared graph regression matrix and C#/Python verdict evidence.
- PR-006EBC supplies the independent policy renderer.
- PR-006EBDA supplies the pinned detached renderer entry point and digest emission.
- Complete PR-006EC before any later expansion of test assembly references.

## Allowed paths

- `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs`
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef`
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef.meta`
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`
- `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef.meta`
- `Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef`
- `Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef.meta`
- `tools/ci/generated_baseline.json`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| EC-01 Reference policy | `CheckGraph` enforces exact authorized membership and preserves production and legacy graph rules. | FoundationChecks.Run and candidate Python dependency checks, with edge and quota inventory against the pinned base. | Internal edge allowlist, FoundationLayout external policy, assembly graph contract |
| EC-02 UTF settings | `TestAssemblies_UseLockedUtfSettings` verifies platform and build guards, UTF reference fields and package availability for all three consumers. | FoundationChecks.cs through `FoundationChecks_RunPasses`, EditMode XML and compilation evidence. | Core, Editor and PlayMode test asmdefs, test-build contract |
| EC-03 Controller proof | The pinned renderer's `main` reproduces all four candidate endpoints byte for byte in two fresh scratch renders before pinned fast checks. `Generation_PreservesBytesAndGuids` retains both Unity scratch passes. | Controller foundation-test-asmdefs proof and base companion comparison, plus `FoundationChecks_RunPasses` in EditMode XML. | Three generated test asmdefs, three .meta companions, generated baseline and controller generation contract |
| EC-04 Local verification | `CheckProjectOutputs` validates all 21 Foundation definitions. `FoundationChecks_RunPasses` and both Unity test modes complete successfully under the pinned Editor. | Separate EditMode and PlayMode results and logs, discovery and compilation inventory, candidate Python and aggregate check transcripts. | Foundation assembly inventory and local verification contract |

## Tests

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

1. **Controller generation proof.** Use the supervisor-supplied `state/plan/generators/PR-006EC.json`, bound to the configured owner, re-pinned base, task PR-006EC and SHA-256 of the reviewed `tools/ci/regenerate_test_asmdefs.py`. Under the controller contract, run the pinned renderer's `main` with `python3 -I -B tools/ci/regenerate_test_asmdefs.py /tmp/test-results --base-manifest /tmp/pinned-generated-baseline.json` in each of two fresh controller-managed scratch renders with private empty results directories. The pinned renderer independently reads candidate policy and locked package inputs and uses the pinned base manifest. Require exit zero, the exact four-file scratch inventory, raw-byte equality between renders and raw-byte equality to the exact candidate at all four endpoints before pinned fast checks. Record both output inventories and digests and verify all three companion bytes and GUIDs against the pinned base. This proof replaces the standalone Unity generator invocation as the generated-output gate.
2. **Candidate checks.** Run `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/test_asmdef_deps.py`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py` at the candidate root. Require exit zero, a passing graph and fixture suite, matching generated fingerprints and aggregate `ALL: PASS`. Derive expected aggregate check counts from the configured checks list and explicit aggregate stages. If runner checks change in a separately authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
3. **Unity.** Use the pinned Editor to run `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE/editmode.xml" -logFile "$EVIDENCE/editmode.log"` and separately `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform PlayMode -testResults "$EVIDENCE/playmode.xml" -logFile "$EVIDENCE/playmode.log"`. Keep the public parameterless `FoundationChecks.Run` and the existing bridge `FoundationChecks_RunPasses`. Through that bridge run `CheckGraph`, `CheckProjectOutputs`, the new `TestAssemblies_UseLockedUtfSettings`, and `Generation_PreservesBytesAndGuids` with both inherited Unity scratch generation passes and the existing inventory, byte and GUID assertions. The new method checks silent configuration failures using independently specified consumer/platform/field expectations and self-contained fixture inputs for policy cases. Preserve all inherited graph and legacy EditMode cases, without skips or environment gates. Require clean compilation with zero new warnings and no failed tests. For any assembly without cases, retain its Unity discovery or eligibility record and successful compilation evidence in the applicable mode, with an explicit zero-case count. Treat missing results or omitted assemblies as incomplete evidence.
4. **Acceptance and reporting.** Architecture §10.1 limits new automation to silent configuration and generation failures here. Retain existing essential gameplay cases. Visual acceptance is required for any appearance or feel change, with human playtest and a screenshot or video. Appearance, feel and Android runtime verification do not apply to this Foundation-only scope. Report actual commands, exit codes, per-mode test and discovery counts, check counts, results, durations, generated and companion inventory, changed-line counts and remaining issues.

## Limits

Budgets count added plus deleted lines against the task base. The per-file budgets below were raised on 2026-12-09 by a supervisor ruling made under Khalid's delegation, based on a measured reference implementation (FoundationLayout 119, FoundationChecks 52, test asmdefs 20-21 each, baseline 6). They replace the original plan reservations (50, 20 and 15), which the plan estimate of 125 code and 20 test lines could not cover. The ruling is recorded in the claim's spec amendments.

| File | Changed lines |
| --- | ---: |
| `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` | 130 |
| `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | 5 |
| `Assets/_Sandspire/Tests/Editor/FoundationChecks.cs` | 60 |
| `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef` | 25 |
| `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef.meta` | 0 |
| `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` | 25 |
| `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef.meta` | 0 |
| `Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef` | 25 |
| `Assets/_Sandspire/Tests/PlayMode/Sandspire.Tests.PlayMode.asmdef.meta` | 0 |
| `tools/ci/generated_baseline.json` | 25 |
| `docs/tasks/PR-006EC.md` | within the full PR cap |

- The full PR cap is 800 changed lines across code, tests and task spec. Architecture §1 caps Editor tools at 350 lines per file, C# tests at 400, and functions at 40. Also apply four parameters per function, one public and up to three internal top-level types per file, 12 fields per type (20 for logic-free DTOs or records), five constructor dependencies, ten public methods per type, nesting depth three, cyclomatic complexity ten, cognitive complexity fifteen and three implemented interfaces per type. Stop and report `needs slicing` if the work exceeds its reservation.
- Use UE and UTF at the project's pinned Editor and locked package versions for Foundation generation and tests. Use Python for the existing local checks and pinned renderer, and the locked .NET and CodeAnalysis toolchain for static analysis. Unity built-ins and the .NET BCL are available within project rules. If these are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.
- Implement or preserve every named test, check and method under its exact spelling and casing, per Lessons item 15. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.
## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore both policy sources, the Foundation check changes, and the three generated asmdefs with their fingerprint manifest as one unit to the pinned base state. Verify companion bytes and GUIDs against that base. Run the candidate Python checks and `python tools/ci/run_all.py` on the restored tree, then rerun the Foundation bridge and both Unity modes. Require the pinned-base output inventory and fingerprints and record the restored validation results.
