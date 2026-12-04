# PR-008AAC — Unity

<!-- Controller spec SHA-256: f48be9dfa23a7b74f4bb239392dedf9b61cb746b1073fc8232df937dbd138250 -->

## Scope

Foundation, `phase.contracts`, UNITY gate, implementation writer Sol 6.2. Create an executable Editor-only reference for Built-in 0.2 at merge SHA `9bc343cb2188ec8f12c741071185ba9054ded79b`. Extract the actual `HeroController`, `HitStop` and `HitStopRunner` bodies from that revision's `Assets/Scripts/HeroController.cs`. Use the locked original `DashModel`, `Target` and Ascent data through the PR-008AAA input contract. Calling the live `HeroController` is prohibited.
Preserve the original order, algorithms and constants. Permitted mechanical edits are renaming, state isolation, injecting ordered drag samples, screen dimensions and scaled time, unscaled time and time scale at the original engine read boundaries, observing events, and replacing isolated presentation and metrics outputs with observers. Drag acceptance stays inside the reference.
Apply GDD §§4.1–4.4, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.7, Architecture §§1, 3, 6–7, 9, 10.1 and 11, and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 (simulation and time, state ownership, event order). Document the original 0.2 contracts for release, time admission, the 12-step cap, swept collision, damage, charge refund, hit-stop and reset. The pinned 0.2 behavior governs the reference constants, including where the later production contract differs. Apply the accepted `docs/ADR/ADR-test-assembly-references.md` and the PR-008AAA input lock and PR-008B relocation contracts.
Gameplay, existing assets, scenes, save formats, packages, Unity settings, assembly boundaries, CI, workflows, generated outputs and their fingerprints are outside this slot. Five-scenario capture is downstream after PR-008AAD documents replay. Android and visual acceptance belong to PR-007A and PR-008B. If the allowed libraries, Unity built-ins and permitted .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008AAA provides the 16-input inventory, `BuiltInOracleInputs.Validate` and its EditMode verification. PR-008AAD consumes the replay evidence from this slot.

## Allowed paths

- `Assets/Editor/BuiltInHeroOracle.cs`
- `Assets/Editor/BuiltInHeroOracle.cs.meta`
- `Assets/Editor/BuiltInHitStopOracle.cs`
- `Assets/Editor/BuiltInHitStopOracle.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pinned inputs | Before extraction, match all 16 path and SHA-256 pairs from raw pinned Git blobs against both the PR-008AAA inventory and validator constants. Invoke the shared validator before creating any objects or changing state. Keep dependencies pinned and fail on drift, allowing only the explicit documented PR-008B path, symbol and assembly-identifier mapping with original GUIDs and normalized bytes and contracts. | Git and Python preflight transcript, validator call site and existing `OracleInputs_RejectDrift` in fresh EditMode XML | Source provenance, Ascent, DashSettings asset, GUIDs and Unity settings |
| Reproducible extraction | `OraclePatch_ReplaysFromPinnedSource` applies a full readable unified diff to deterministic extraction in a temporary directory and matches both candidate C# files byte-for-byte. Each hunk has its location and mechanical rationale recorded. | Extraction recipe, unified diff, raw comparison output and SHA-256 manifest tied to candidate HEAD | Oracle source provenance |
| Input and frame order | `OracleSequence_MatchesBuiltInSource` verifies drag acceptance, release before frame-time admission, original screen and clock sampling boundaries, 120 Hz, the 12-step cap, accumulator behavior and clearing at the cap, and hero versus runner timing. | Pinned line-to-line source audit, replay diff and controller Unity evidence | Input, clock and stepping contracts |
| Movement and combat | `OracleSequence_MatchesBuiltInSource` verifies model calls, movement, swept collision, target order, kills, capped charge refunds, hit-stop and scale restoration, interpolation and reset against pinned source. | Source audit and existing movement cases in fresh EditMode XML | DashModel, Target, Ascent and simulation order |
| Isolation and Editor boundary | `OracleBoundary_IsEditorOnly` confirms Editor placement, compilation of both files, absence of live controller calls, and zero new assembly edges. Isolate hero, room, runner and targets. Restore global state and clean objects and temporary files on success and failure. | Boundary audit, scoped path report, controller Unity log and cleanup paths | Editor assembly, runtime dependency boundary and global state |
| Candidate verification | Local Git and Python checks and the full fast gate pass. UNITY confirms the input lock, EditMode, movement and SHA cases on the same clean candidate. | Actual gate output, Unity log, tested HEAD and fresh XML with cases, counts and durations | Foundation verification and build SHA contract |
| Appearance and feel at PR-007A and PR-008B | pending human playtest | pending human playtest | 0.2 appearance and feel |

## Tests

- Writer runs `git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b` and expects `commit`. Before extracting, read all 16 inputs in binary mode with `git show <pinned-sha>:<path>` and compute `hashlib.sha256(raw).hexdigest()` in Python. Require exact path and hash agreement with `docs/tasks/PR-008AAA-input-lock.md` and `Assets/Editor/BuiltInOracleInputs.cs`; fail on missing, extra or mismatched entries. Use the shared Editor validator for execution preflight and reject drift before side effects.
- Writer runs `OraclePatch_ReplaysFromPinnedSource` outside the tree. Extract both baselines from the pinned blob in a deterministic recipe, apply the full unified diff, then compare each rebuilt file to the same candidate HEAD's file using raw bytes and `git diff --no-index --exit-code <rebuilt-file> <candidate-file>`. Both comparisons must succeed for each file, with Git exit zero and no diff. Clean the temporary workspace even on failure. Preserve the recipe, patch, source audit with hunk locations and reasons, raw outputs and their SHA-256 digests outside the tree for the controller, reviewers and PR-008AAD.
- Record `OracleSequence_MatchesBuiltInSource` and `OracleBoundary_IsEditorOnly` as named source checks. Under Architecture §10.1, use the existing EditMode cases for silent input drift and essential movement, and keep the slot's zero added test lines. Require downstream visual acceptance of appearance and feel, with a capture for any visual change there.
- Writer runs `git diff --check` and `python tools/ci/run_all.py` and expects exit zero, with `ALL: PASS` from the runner. Derive expected check counts from the runner's checks list and explicit analyzer stages. If the runner checks change in an authorized future scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` before review on the exact clean candidate HEAD in Unity 6000.6.10f1 (40e81493c67d) with UTF 1.8.0. Require compilation of both oracle files, successful input lock and passing EditMode, movement and SHA cases evidenced by fresh, nonempty XML with actual case names, counts and durations. Record tested HEAD, command, exit status and log and XML locations.
- Deliver the actual commands and raw output, changed files, additions and deletions, check and test results, counts and durations, remaining issues, and artifact paths and hashes for the same candidate. Record the complete controller spec as a SHA-256-addressed snapshot and count its actual lines, including controller-inserted Evidence, in the cap. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- Slot budgets in lines are `Assets/Editor/BuiltInHeroOracle.cs` 320, `Assets/Editor/BuiltInHeroOracle.cs.meta` 5, `Assets/Editor/BuiltInHitStopOracle.cs` 75 and `Assets/Editor/BuiltInHitStopOracle.cs.meta` 5. Plan estimate is 405 code and 0 tests.
- `docs/tasks/PR-008AAC.md` has a fixed plan reservation of 20 lines and a complete spec target of 100 lines. The complete spec exceeds the reservation. Record the actual count and coordinate the discrepancy with the controller before dispatch. The PR cap is 800 changed lines, counting additions and deletions across code, tests and the complete task spec. Report needs slicing if the work cannot fit.
- Architecture §1 ceilings apply alongside the tighter slot budgets. Editor tools and pure logic files have a 350-line ceiling, MonoBehaviours and Unity adapters 250, and C# tests 400. Each function has at most 40 lines and four parameters. Each file has at most one public and three nonpublic top-level types. Each class has at most 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods and three implemented interfaces. Nesting is at most three, cyclomatic complexity 10 and cognitive complexity 15.
- Test assembly edge quota is zero. Under PR-006E and Architecture §3, internal direct test references and their per-assembly quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`. External references remain in `FoundationLayout.cs`. Report any required edge and its consumer, target and quota to the controller for a plan revision before proceeding. Generated outputs have zero changes in this slot.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the scoped additions together, including both Unity companions and the task spec if in the reverted commit. Verify that the existing lock, GUIDs and assembly graph are intact. Run `git diff --check`, `python tools/ci/run_all.py` and the controller's Unity Tests command on the clean rollback candidate. Retain the external evidence and coordinate rollback with PR-008AAD if it already consumes this reference.
