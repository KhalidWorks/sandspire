# PR-008ABA — Unity

<!-- Controller spec SHA-256: 3ec90b8f7bb3cf1fee7b2eb2310b202e19cc5fae2bd34bb218618d48d9ba7ae6 -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Implementation writer Sol 6.2. Add opt-in, read-only observations to the Built-in 0.2 `BuiltInHeroOracle` for subsequent trace capture. Apply GDD §§4.1–4.3, 4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7, Architecture §§1, 3, 6–7, 9, 10.1 and 11, and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 for fixed steps, replay, state ownership and notification order. The pinned 0.2 oracle governs legacy timing, including its 12-step cap and accumulator clearing.
Capture a typed value snapshot at the end of each completed simulation step in the existing `Update(Frame)` loop. Capture ordered contact and response values from the original movement SphereCast hit and resolved response, including collider identity, hit point, original normal, landing or slide, and the slide outcome. Identify contacts and responses by their step and sequence. Use a collider identity that distinguishes colliders within the replay and expose only copied values without live object handles. Keep observation types in their dedicated Editor file. Preserve existing signatures, clock reads, swipe handling, movement, combat, hit-stop, interpolation and reset. Use the existing frame and query flow without subdividing frames, repeating queries or implementing a second movement path.
The controller's owner-delegated decision approves the narrow exception to the historical oracle edit restriction. The four prior `InvalidOperationException` failures originated in `RunAscent` calling the play-mode-only `SceneManager.CreateScene`. Replace scene creation and activation there with an EditMode-safe isolated scene using `EditorSceneManager.NewPreviewScene` or additive `EditorSceneManager.NewScene`. Close the isolated scenes in `finally`. Ascent changes are limited to placing replay objects in the isolated scene and scoping physics queries to it, with transform synchronization where required. Keep movement logic, constants, order and other Ascent behavior intact. The test harness may use the same EditMode-safe isolation and cleanup.
Exclude live gameplay, Ascent scene and other assets, saves, settings, packages, locks, existing GUIDs, assembly definitions, generated outputs, the historical PR-008AAD proof, cloud CI and workflows. Five-scenario capture and Android delivery belong to later slots. Use the locked versions in Tests and the dependency boundaries in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008AAD supplies the historical rebuild recipe and pinned PR-008AAC oracle SHA in `docs/tasks/PR-008AAB-oracle-replay.md`, with the PR-008AAA 16-input inventory and preflight validator inherited through PR-008AAC.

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
| Completed steps | `Observations_ReportCompletedStepsInOrder` verifies one post-step value snapshot per completed step in a multi-step frame, ordered indices and states, zero snapshots for a zero-step frame, and exactly 12 for an over-cap frame with no carryover into a zero-delta frame. | UNITY EditMode XML | Frame, accumulator and 120 Hz step contract |
| Contact and response | `Observations_ReportContactsAndResponsesInOrder` verifies the collider identity, point and original normal and the matching response sequence within the step, including slide and landing. | UNITY EditMode XML and original SphereCast call site | Ascent colliders and swept movement contract |
| Behavior parity | `Observations_PreserveOracleBehavior` compares identical isolated runs with observations disabled and enabled. Assert identical inputs and clock-read order, trajectory and interpolation, state and charges, target deaths and capped refunds, event order, hit-stop and restoration, and reset across the exercised frames. | UNITY EditMode XML and preservation audit in supplemental proof | Ascent replay, DashModel, Target, swipe and hit-stop contracts |
| Editor boundary and isolation | `ObservationBoundary_IsEditorOnly` verifies exact Editor assembly, types and signatures with zero new reference edges. Verify validation before replay setup, local physics ownership, and cleanup and restoration on success and failure. | UNITY EditMode XML, assembly graph check and exact isolation diff in supplemental proof | Editor and test assemblies, Ascent replay scene and physics state |
| Historical and observed rebuilds | `ObservedOracle_ReplaysFromPinnedSource` reproduces both stages against their respective Git SHAs, with exact source and companion bytes and digests. | Supplemental proof and hashed raw Git and Python transcript | Historical PR-008AAD proof, observed oracle sources and Unity GUIDs |
| Candidate gate | Static checks pass and UNITY compiles the reference and passes the named NUnit cases and existing EditMode suite. | Fast gate output, fresh Unity log and XML, tested SHA and controller-recorded merged SHA in supplemental proof | Foundation gate and input lock |
| Appearance and feel in PR-007A and PR-008B | pending human playtest | pending human playtest | Built-in 0.2 appearance and feel |

## Tests

- Use existing `Sandspire.Tests.EditMode` NUnit discovery. Reflect by exact assembly name `Assembly-CSharp-Editor`, full type names including `Sandspire.Editor.BuiltInHeroOracle`, and explicit member signatures, including `RunAscent(bool, Action<BuiltInHeroOracle>)` and `Update(Frame)`. Fail on missing or ambiguous members. Keep existing tests. Implement all named assertions exactly as written per Lessons item 15. Use synthetic frame and clock samples, with no waits, skips or environment gating.
- Implement `Observations_ReportCompletedStepsInOrder`, `Observations_ReportContactsAndResponsesInOrder`, `Observations_PreserveOracleBehavior` and `ObservationBoundary_IsEditorOnly` in `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs`. Exercise the table's cases, with an actual swept contact and resolved slide. Use EditMode-safe scenes and close them in `finally`. Check that isolated colliders belong to the queried scene and that cleanup also works after an induced replay failure. Cover silent timing, ordering, collision and provenance failures and essential gameplay under Architecture §10.1. Require human visual acceptance of appearance and feel in PR-007A and PR-008B, with screenshot or video for visual changes.
- Writer executes the supplemental proof's Git and Python recipe under the assertion name `ObservedOracle_ReplaysFromPinnedSource`. Begin with the PR-008AAD recipe, verifying the 16 raw input blobs and comparing its two rebuilt sources against raw `git show <historical-sha>:<path>` bytes from the pinned merged PR-008AAC SHA `ae89b07a10788d59454ecded8a4070501287006d`. Require the existing `OraclePatch_ReplaysFromPinnedSource` result to reproduce unchanged. Use that historical tree's companion blobs and verify their SHA-256 values. Keep the observed checkout out of all historical comparisons.
- Seed a disposable tree with the verified historical reconstruction and companions. In that tree, apply a complete, reproducible supplemental patch pinned to the tested commit with `git apply --check <patch>` then `git apply <patch>`. Include the exact isolation diff and its rationale in the proof. Verify both oracle sources, the observation source and their Unity companions against raw Git blobs at the tested SHA using Python byte equality and SHA-256 and `git diff --no-index --exit-code <rebuilt-file> <tested-file>`. Expect exit zero and empty diffs. Verify preserved lock, Ascent and settings bytes, and clean temporary files on success and failure. Preserve the patch and raw transcript outside the tree and record digests and both comparison SHAs in the proof.
- Writer runs `git diff --check`, `git diff --numstat`, `wc -l Assets/Editor/BuiltInHeroOracle.cs` and `python tools/ci/run_all.py`. Expect clean whitespace, reserved churn and final sizes, exit zero and `ALL: PASS`. Derive expected counts from the runner's checks list and explicit analyzer stages. Include untracked additions in the churn accounting. The writer's verification is static and the UNITY stage supplies EditMode evidence.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` on the exact clean tested SHA using Unity 6000.6.10f1 (40e81493c67d) and locked UTF 1.8.0 on Windows x64 headless. Require exit zero, successful Editor compilation and fresh nonempty `EditMode` XML with all four exact NUnit method names passing, alongside the existing input-lock, movement and build SHA cases. Record test counts, durations, results, Unity log and XML locations and digests, tested SHA and merged SHA in the supplemental proof. Tie the replay transcript to the tested SHA and verify the merged oracle blobs agree with the tested ones.
- Writer reports changed files, actual commands and output, additions and deletions, results, counts, durations, artifacts and remaining issues. The controller inserts Evidence into this spec after preparation and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Editor/BuiltInHeroOracle.cs` — 45 changed lines total for observation wiring and approved isolation combined. The 320-line baseline permits at most 30 lines of net growth and a final ceiling of 350 lines.
- `Assets/Editor/BuiltInOracleObservations.cs` — 120 changed lines. `Assets/Editor/BuiltInOracleObservations.cs.meta` — 5 changed lines. Combined budget 125.
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs` — 150 changed lines. `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta` — 5 changed lines. Combined budget 155.
- `docs/tasks/PR-008ABA-oracle-observation-proof.md` — 145 changed lines including controller entries.
- `docs/tasks/PR-008ABA.md` — 20 lines reserved in the plan. The prepared spec uses 61 lines before Evidence. Report the final count including controller Evidence and coordinate the reservation difference with the controller under Architecture §9. The 800-changed-line cap includes additions and deletions across code, tests, proof and full task spec. The plan estimates 0 code and 470 test lines. If scope exceeds the cap, report needs slicing.
- Architecture §1 ceilings apply to each file and function. Editor tools and pure logic have a 350-line limit, Unity adapters and MonoBehaviours 250 and C# tests 400. Functions have at most 40 lines and four parameters. Each file has at most one public and three nonpublic top-level types. Classes have at most 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods and three implemented interfaces. Nesting is at most three, cyclomatic complexity 10 and cognitive complexity 15.
- New test edge quota 0. Under Architecture §3, PR-006E and `docs/ADR/ADR-test-assembly-references.md`, put direct internal test references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. If an edge is required, report consumer, target and requested quota to the controller for a plan revision before changing the graph. Generated output and fingerprint changes have a budget of 0 for this slot.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the observation wiring, EditMode isolation edits, observation and test files with their new companions, and supplemental proof and spec if included in the reverted change. Verify the pre-slot oracle sources and existing companions, historical proof, input lock, Ascent and settings against the pre-slot Git blobs. Re-run the historical rebuild, `git diff --check` and `python tools/ci/run_all.py`. Retain external proof artifacts and coordinate with PR-008ABB if it consumes the observations.
