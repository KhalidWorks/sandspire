# PR-008ACA — Unity

<!-- Controller spec SHA-256: c7e3ec0ad144c5180c348c6ab7da1a8b2ad9a2a7a1fe064fcfd89eddf73d2954 -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Writer Sol 6.2. Extract a single frame entry in `Assembly-CSharp` for live `HeroController.Update` and injected frames. Both callers use the same release admission, fixed-step simulation and frame exit. Supply read-only observation hooks for ordered steps, events and exits for PR-008ACB.
- Apply GDD §§4.1–4.3, 4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7, Architecture §§1, 3, 6–7, 9 and 10.1, and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 for deterministic input and timing, state ownership and event order. Use the pinned Built-in 0.2 behavior for this extraction, including its 12-step cap and full accumulator discard. Keep the existing DashModel and combat outcomes authoritative.
- Feed ordered touch and mouse releases, scaled delta, unscaled clock reads and scale at their original sampling points. Admit releases before reading and accumulating scaled delta. Keep live input and metrics live. Preserve the global `HeroController` identity and the exact PR-006DB/ADR-0005 Input System exception for `OnEnable` and `ReadInput`.
- Preserve 120 Hz stepping, swept contact and response including slide and landing, target order, kill and capped charge refund. Observe actual results in order using the original queries. Preserve hit-stop start and expiry relative to releases, stepping and frame exit. Confine global `Time.timeScale` access in the extracted path to the live adapter. Inject replay clocks and scale with isolated state and side effects.
- Preserve previous/current simulation positions and interpolation, presentation, scheduling of render-latency measurement and its end-of-frame clock read, and fall-triggered reset in legacy order. Isolate replay from live input, presentation and metric side effects while exposing deterministic exit and reset observations.
- Preserve the audit, recipe, oracle, Capture, balance, existing asset identities, scenes, prefabs, save formats, packages, asmdefs, generated outputs and workflows. Sealing and comparing recorded traces belong to PR-008ACB. No cloud CI or workflow changes. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008AAD supplies the pinned 0.2 rebuild proof.
- PR-008ABC supplies the Built-in capture entry and reference provenance ahead of the extraction.

## Allowed paths
- `Assets/Scripts/HeroController.cs`
- `Assets/Scripts/HeroFrame.cs`
- `Assets/Scripts/HeroFrame.cs.meta`
- `Assets/Scripts/HitStopRunner.cs`
- `Assets/Scripts/HitStopRunner.cs.meta`
- `Assets/Scripts/LegacyMovementTrace.cs`
- `Assets/Scripts/LegacyMovementTrace.cs.meta`
- `Assets/Tests/EditMode/HeroFrameTests.cs`
- `Assets/Tests/EditMode/HeroFrameTests.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Shared entry and release order | `OrderedSwipes_AdmittedBeforeScaledDelta` drives the actual entry and verifies release order, acceptance or rejection, and release processing before the delta read. | Fresh EditMode XML and live adapter source inspection | Input admission and charge spend contract |
| Fixed-step overload | `OversizedFrame_DiscardsAccumulatorAtTwelveSteps` verifies twelve ordered 120 Hz steps and a following frame whose delta would step only if remainder leaked. | Fresh EditMode XML | Simulation clock and step observation contract |
| Contact and combat | Swept contact precedes response and completed step observation. Preserve target iteration, one kill per live target and capped refund using the original state transitions. | Writer inspection of movement, target and observation diff against pinned 0.2 | Collision, logical target life, kill and refund contracts |
| Hit-stop | `HitStop_PreservesStoppedSwipeAndExpiryOrder` verifies start, ordered swipe admission during stop, scaled delta admission and expiry relative to frame exit using injected clocks and scale. | Fresh EditMode XML and live runner ordering inspection | Hit-stop and input timing contract |
| Deterministic exit and reset | `RepeatedFrames_ProduceDeterministicExitAndReset` compares ordered observations from independent fixtures and checks spawn position, interpolation endpoints, accumulator, model, target revival and room reset. | Fresh EditMode XML | Frame-exit and reset contracts |
| Live presentation and metrics | Preserve interpolation and presentation order, latency scheduling before fall reset and latency measurement at end of render frame. | Writer inspection of live Update, frame exit, reset and render coroutine | Ascent presentation and latency metrics contracts |
| Identity and assembly graph | Resolve the global controller and exact shared entry signature in `Assembly-CSharp` from the existing EditMode assembly. Preserve the Input System exception and zero new edges. | Reflection setup in HeroFrameTests and writer assembly, GUID and dependency checks | Serialized HeroController identity and assembly contract |
| Dash regressions | `EachDashCostsOneCharge`, `SecondSwipeAcceptedDuringSlash`, `SecondSwipeAcceptedMidDash`, `HitRefundsChargeCappedAtMax`, `LandingRestoresCharges`, `GravityPullsDownAfterDash`, `UnlimitedModeNeverRunsOut`, `ZeroSwipeIsRejected` all pass. | Fresh UNITY EditMode XML | DashModel movement and charge contracts |
| Appearance and feel | pending human playtest | pending human playtest | Ascent appearance and control feel in PR-007A and PR-008B |

## Tests

- Implement `OrderedSwipes_AdmittedBeforeScaledDelta`, `OversizedFrame_DiscardsAccumulatorAtTwelveSteps`, `HitStop_PreservesStoppedSwipeAndExpiryOrder` and `RepeatedFrames_ProduceDeterministicExitAndReset` in `HeroFrameTests` with exactly these names per Lessons item 15. Scope automation to silent timing, state and ordering failures and essential gameplay per Architecture §10.1.
- Resolve the assembly by exact name and each reflected type, member, return type and parameter list by exact signature from `Sandspire.Tests.EditMode`. Use the shared runtime entry with self-contained fixtures and scripted clock and scale reads. Assert legacy ordering at each sampling boundary, including across a stopped frame and expiry. Tear down owned objects and subscriptions and restore touched scene and global state on success and failure. Avoid wall-clock waits, skips and environment-gated tests. Keep all existing cases, including reference-only cases, intact and discoverable.
- Writer runs `python tools/ci/run_all.py` for exit zero and `ALL: PASS`. Derive expected check counts from the checks list and analyzer stages. Run `git diff --check` for no whitespace errors, `git diff --numstat <base> HEAD` on the candidate for per-file additions and deletions, and `wc -l` for final file limits. Before committing, account for new files as additions too. Check exact paths, Unity companions and GUID uniqueness and stability. Verify no asmdef or generated-output drift and inspect assembly edges, live sampling, interpolation, reset and metrics ordering.
- Controller routes the exact clean candidate SHA through the local UNITY EditMode gate under `docs/ADR/hosted-unity-editmode.md` because this candidate changes executable code. Use pinned Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0 on Windows x64 headless. Run `& $exe -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode -testFilter "$filter" -testResults "$xml" -logFile "$log"` with a filter selecting the new fixture and all eight DashModelTests cases and fresh off-tree output paths. Require successful compilation, exit zero, a fresh Editor log and fresh XML proving each required case passed without skips. Keep reference-only cases discoverable for the historical reference run.
- Require human visual and control-feel acceptance in PR-007A and PR-008B, with a screenshot or video for visual changes. Android evidence belongs to those later gates.
- Writer reports files, actual commands and results, per-file added and deleted lines and totals, and remaining issues. Controller owns Unity and SHA-linked artifacts, records test counts and durations, inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Scripts/HeroController.cs` — 105 changed lines. Preserve the legacy 265 final lines and 16 fields.
- `Assets/Scripts/HeroFrame.cs` — 40 changed lines. `Assets/Scripts/HeroFrame.cs.meta` — 5 changed lines.
- `Assets/Scripts/HitStopRunner.cs` — 50 changed lines. `Assets/Scripts/HitStopRunner.cs.meta` — 5 changed lines.
- `Assets/Scripts/LegacyMovementTrace.cs` — 50 changed lines. `Assets/Scripts/LegacyMovementTrace.cs.meta` — 5 changed lines.
- `Assets/Tests/EditMode/HeroFrameTests.cs` — 130 changed lines. `Assets/Tests/EditMode/HeroFrameTests.cs.meta` — 5 changed lines.
- `docs/tasks/PR-008ACA.md` — 405 changed lines available including controller Evidence. Plan estimates are 260 code and 135 tests including companions. Hard cap 800 changed lines across the PR, including code, tests, companions and spec. Count additions plus deletions. Stop and report needs slicing if the work cannot fit.
- Architecture §1 final file caps are 350 lines for logic, 250 for MonoBehaviour and Unity adapters subject to the HeroController exception above, and 400 for tests. Per function allow 40 lines and four parameters. Per file allow one public and three nonpublic top-level types. Per class allow 12 fields, or 20 for logic-free DTOs, subject to the HeroController exception above, five constructor dependencies, ten public methods and three interfaces. Cap nesting at three and cyclomatic and cognitive complexity at 10 and 15.
- Zero new assembly edges and zero generated output changes. Under Architecture §3 and PR-006E, put internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. Both files are outside this reservation. If a new edge is required, report its consumer, target and quota to the controller for plan coordination before changing the graph.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Controller reverts the candidate scripts and tests together with their companions and the spec, and coordinates rollback of dependent PR-008ACB if present. Verify the predecessor HeroController, GUIDs, assembly graph, pinned capture inputs and scenes against the base. Run `git diff --check` and `python tools/ci/run_all.py`, require clean checks and `ALL: PASS`, and verify the restored DashModelTests on the local UNITY gate. Keep gate evidence outside the worktree.
