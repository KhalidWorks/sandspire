# PR-008ABA — Unity

<!-- Controller spec SHA-256: 3df21dba2353e81c50bf6b10c86a92738c0f621cb952571a95e90753a8ddb542 -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Implementation writer Sol 6.2. Add opt-in, read-only observation to the pinned Built-in 0.2 Editor oracle for later trace capture. GDD §§4.1–4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.7 cover movement, charges, combat, step order, presentation separation and verification. Apply ADR-0001 and `docs/CONTRACTS.md` §§1–2 and 4 for time, state ownership and event order, and Architecture §§1, 3, 6–7, 9 and 10.1. The pinned 0.2 source remains authoritative for behavior and constants.

Emit a typed value snapshot after each completed simulation step of the existing `Update(Frame)` call, including step order, pose, velocity, model state and charge state. Record swept movement contacts from the original `SphereCast` hit, with collider identity within the isolated replay, hit point and raw normal. Pair each contact with its actual response in order, including landing or projected slide remainder and resulting velocity. Use copied values with no mutable simulation or Unity object references. Keep the observation types in their dedicated file.

Preserve all existing signatures and event semantics, including swipe admission and release order, clock reads, 120 Hz accumulation and cap, interpolation, reset, movement, target order, kills, capped charge refunds, and hit-stop and restoration. Keep one frame invocation and the original physics queries and movement implementation. Run the existing input-lock validator before creating replay objects or mutating state.

This row grants a narrow exception to the original reference edit prohibition for Hero oracle observation wiring only. Preserve Ascent, all existing asset GUIDs, gameplay, settings, package lock, save formats, assemblies, generated outputs, the hit-stop oracle and the historical PR-008AAD evidence. Trace capture and comparison belong to later rows. Exclude Android builds, cloud CI and workflow changes. Use the pinned Unity and UTF revisions below and the limits in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and the .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008AAD supplies the historical rebuild proof in `docs/tasks/PR-008AAB-oracle-replay.md`. Its predecessors PR-008AAC and PR-008AAA supply the pinned oracle and 16-input lock.

## Allowed paths

- `Assets/Editor/BuiltInHeroOracle.cs`
- `Assets/Editor/BuiltInOracleObservations.cs`
- `Assets/Editor/BuiltInOracleObservations.cs.meta`
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs`
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta`
- `docs/tasks/PR-008ABA-oracle-observation-proof.md`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Completed steps | `Observations_ReportCompletedStepsInOrder` checks zero-step silence, multiple ordered post-step values in a single frame, the 12-step cap and accumulator clearing before the next frame. | Observation test source and UNITY EditMode XML | Frame timing and snapshot contract |
| Contact and response | `Observations_ReportContactsAndResponsesInOrder` checks collider identity, hit point, raw normal, contact-to-response sequence and the slide result on a controlled swept collision. Audit the original hit and response capture sites for query reuse. | Observation test source, wiring diff and UNITY EditMode XML | Swept collision and response contract |
| Behavioral parity | `Observations_PreserveOracleBehavior` compares isolated runs with observation disabled and enabled using the same inputs. Compare movement, interpolation, swipe and clock reads, ordered kills and target liveness, capped refunds, and hit-stop and scale restoration. | Observation test source and UNITY EditMode XML | Ascent replay and movement, combat, input and timing contracts |
| Assembly boundary | `ObservationBoundary_IsEditorOnly` verifies exact assembly, type and member signatures through reflection and zero new assembly edges. | Observation test source, asmdef diff audit and UNITY compile log | Editor oracle and existing EditMode assembly |
| Rebuild and provenance | `ObservedOracle_ReplaysFromPinnedSource` passes both reconstruction stages with exact Git blob equality and matching SHA-256 fingerprints for the sources and companions. | Supplemental proof and raw replay transcript | Historical oracle, observed oracle and Unity GUIDs |
| Candidate verification | Fast checks pass and UNITY compiles and passes the new assertions and existing EditMode tests. | Fast gate output and controller log and fresh XML tied to the tested SHA | Foundation gate and EditMode regression coverage |
| Appearance and feel in PR-007A and PR-008B | pending human playtest | pending human playtest | Built-in 0.2 appearance and feel |

## Tests

- Follow Architecture §10.1. Cover silent failures in timing, collision and event order and the essential gameplay cases in the table. Use NUnit in `Sandspire.Tests.EditMode`, resolving `Sandspire.Editor.BuiltInHeroOracle` in `Assembly-CSharp-Editor` and binding the observation types and members by exact name, parameter types and return or delegate type. Fail on missing or mismatched members. Use explicit frame inputs and clocks, isolated physics and fresh state for each run. Restore global state and close scenes on success and failure. No test skips or wall-clock waits.
- Writer runs the PR-008AAD recipe from its pinned proof, checking the locked 16 inputs first. Reconstruct the historical Hero and HitStop oracle sources in temporary isolation and compare them byte-for-byte with raw `git show <historical-sha>:<path>` blobs at the SHA pinned by that proof. Check the historical companions against the same SHA. Require zero and empty output from `git diff --no-index --exit-code` for the reconstructed sources.
- Writer documents and runs the supplemental recipe in temporary isolation. Record the exact historical and tested SHAs, patch derivation command, patch SHA-256 and per-path SHA-256. Derive the scoped unified diff for the tested commit from the verified historical baseline, including the new observation source and its companion. Apply it with `git apply --check <patch>` and `git apply <patch>` in the isolated reconstruction. Compare the resulting sources and companions, including unchanged reference files, to raw Git blobs at the tested SHA with byte equality, matching SHA-256 and exit zero with empty diff output. Record new test source and companion fingerprints at the tested SHA as well. Use the historical hashes only for the historical reconstruction. Preserve raw output outside the tree and clean temporary files on success and failure.
- Writer verifies the final Hero length with `wc -l Assets/Editor/BuiltInHeroOracle.cs` and the additions and deletions with `git diff --numstat <slot-base> <candidate>` on the implementation candidate. Expect at most 350 final lines, at most 45 changed lines and at most 30 lines of net growth from 320. Verify all other changes against the budget and path list.
- Writer runs `git diff --check` and `python tools/ci/run_all.py`. Expect exit zero for both and `ALL: PASS` from the runner. Derive expected check counts from the checks list and explicit analyzer stages. If a separately revised slot changes the runner's checks, update both aggregate tests and run `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally with exit zero.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` on the exact clean candidate in Unity 6000.6.10f1 (40e81493c67d), UTF 1.8.0, Windows x64 headless. Require exit zero, successful compilation and fresh nonempty EditMode XML showing all named NUnit cases and existing tests passing without skips. Record the tested SHA, mode, command, counts, durations and artifact references. The controller pins the merged SHA and UNITY evidence in the supplemental proof and owns Evidence insertion, reviews, reviewed SHAs and merging.
- Require human visual acceptance for appearance and feel in PR-007A and PR-008B, with a screenshot or video for any visual change there. Report the changed files, commands and actual results, test counts and durations, additions and deletions, artifact paths and digests, and remaining issues.

## Limits

- `Assets/Editor/BuiltInHeroOracle.cs` — 45 changed lines, 350 final lines, maximum net growth 30 from the 320-line baseline.
- `Assets/Editor/BuiltInOracleObservations.cs` — 120 changed lines. `Assets/Editor/BuiltInOracleObservations.cs.meta` — 5 changed lines. Combined budget 125.
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs` — 150 changed lines. `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta` — 5 changed lines. Combined budget 155.
- `docs/tasks/PR-008ABA-oracle-observation-proof.md` — 145 changed lines, including the controller's provenance and UNITY entries.
- `docs/tasks/PR-008ABA.md` — 100 changed lines for the complete spec including controller Evidence. The plan estimates 0 code and 470 test lines. The PR cap is 800 changed lines across code, tests and the full spec including proof. Count additions plus deletions. Report needs slicing if the work exceeds its reservation.
- Architecture §1 ceilings are 350 lines per logic or Editor tool file, 400 per C# test file and 300 per contract document. Functions have at most 40 lines and four parameters. Each file has at most one public and three nonpublic top-level types. Each class has at most 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods and three implemented interfaces. Nesting is at most three, cyclomatic complexity 10 and cognitive complexity 15.
- New direct test edge quota is 0 for every test assembly, including legacy EditMode. Under Architecture §3 and PR-006E, put internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. Both files have a 0-line change budget in this slot. If an edge is required, report the consumer assembly, target and requested quota to the controller for a plan revision before implementing it. Generated outputs and fingerprint updates have a 0-line budget.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the slot, restoring the pre-slot Hero source and removing the observation and test sources with their companions and supplemental proof. Verify the restored reference sources and companions, Ascent and input lock against pre-slot Git blobs. Rerun the historical replay and the fast gate from Tests, retain the external evidence and coordinate with PR-008ABB if it already consumes the observation contract.
