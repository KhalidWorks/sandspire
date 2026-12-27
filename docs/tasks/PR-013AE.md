# PR-013AE — Contracts

<!-- Controller spec SHA-256: 82a3a00ec4f013778d41602d26a40f85e2749cbbb66e18a06fce9969af0642c8 -->

## Scope

P0, Gate 0 (GDD §15.7), plan gate `phase.foundation`. Writer Sol 6.2. Plan estimate 455 code lines and 0 test lines. Apply GDD §§4.1–4.3, 4.6–4.9, 14.2, 14.4, 14.8–14.9 and 15.2, CONTRACTS §§1–2 and 4, Architecture §§1, 3–4, 9 and 10.1, and ADR-0007.

- Extend `SimCommand.cs` (`SimCommand`) and reuse `ISimCommandSink.cs` (`ISimCommandSink`). Preserve existing factories, command kinds, neutral default, aim quantization and FIFO. Give `InputSampleId` a default absence sentinel and value equality. Carry the sampled ID on every sampled command, including aim cancel and both commands in a walk-to-aim promotion. Identity is diagnostic and changes no gameplay decisions.
- Add copied read-only motor snapshots, previous/current render snapshots with interpolation fraction, and an aim preview with visibility, trajectory endpoints, landing and first collision. The aim view retains the last applied aim command ID, including cancellation, and the preview conveys that ID even while hidden. Motor snapshots carry the applied dash input sample ID across steps until the effect ends or reset clears it. The aim-time policy accepts admitted elapsed seconds and returns seconds to accumulate before fixed stepping.
- Define input source lifecycle and layout invalidation hooks for the later adapter. `IPointerOverUi` takes original touch-down screen coordinates. Specify fresh touch after reset or layout invalidation and clear capture and pending walk/aim without synthesizing release. Define the reset request, `ITrainingResetParticipant.ResetTraining(RoomAttemptId)` and completion notification. The host commits fall or button requests at a safe boundary, even after clear, drops stale commands with diagnostics, calls participants synchronously in stable registration order under a fresh attempt ID before its first step, then publishes completion. Specify movement, the injected aim policy, then training as the relative registration order, and expose the input participant hook for later wiring.
- Declare training target snapshots keyed by attempt and entity, with position and health/alive state, and read-only charge counts, capacity and unlimited mode. Reuse `TrainingHitConfirmed.cs` and `TrainingTargetKilled.cs` (same-named payloads), and `TypedEventBus.cs` (`TypedEventBus`) for event conventions. Training owns confirmed hit and kill notifications after synchronous hit consequences. Reuse Foundation's same-named types in `Vec2.cs`, `RoomAttemptId.cs`, `EntityId.cs` and `DashId.cs`, and follow `FixedStepClock.cs` (`FixedStepClock.Advance`) and `IHitStopRequester.cs` for seconds.
- Define probe marks for capture, actual application, rejection, replacement (identify the superseded sample), first actual presentation including visible cancellation effects, and actual step begin/end. Define `IMeasurementSummaryView` with copied read values and independent validity for input-to-simulation, input-to-render, step time, frame time and allocation. Specify seconds and bytes, distinguish absence from valid zero, and exclude rejected and replaced outcomes from success latency.
- Define `IFeelSettingsView` for camera framing, aim slowdown and training hit-stop options, effective selection and applied values. Expose selection requests separately. Define independent application ports taking copied values for movement (including walk speed, acceleration and braking/deceleration via `WalkConfig`), aim slowdown, camera framing, normal and killing training hit-stop, and a haptics service with enablement and pulse duration. Carry values with explicit units and preserve the consumer-specific application boundaries. Leave tuning data in its owning configuration.
- Use C# 9 readonly structs, interfaces, enums and primitive numerics, with .NET BCL `System.IEquatable<T>` and the primitive value's `GetHashCode` within the override for ID equality. Use Unity 6000.6.10f1 built-in script import and compilation for verification. Reuse the existing local gates for structural and source checks. CLI parsing, serialization, file I/O, Unity runtime APIs, input adapters, actual layout and reset wiring, measurement collection, gameplay behavior, scenes, presentation assets, Android builds, save and replay formats, package changes, cloud CI and workflows are outside scope.

## Dependencies

- PR-013AA — simulation command and step contracts.
- PR-010A — Foundation `Vec2`.

## Allowed paths

- `Assets/_Sandspire/Runtime/Contracts/`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Diagnostic command compatibility | Default means absent and neutral. Existing factories compile. Sampled cancellation and promotion can carry the original ID. | GATE contract source inspection and Unity compile log | Simulation command and input source contracts |
| Applied identity and timing | Hidden cancellation preview carries the applied aim ID. Motor pair carries the applied dash sample ID. Policy input is admitted seconds and output is accumulator seconds. | GATE contract source inspection | Motor, aim, preview and time policy contracts |
| Reset lifecycle | Request and completion carry their documented lifecycle semantics. Synchronous participants receive a fresh attempt ID in stable registration order, then completion precedes the first new step. Layout invalidation requires fresh input. | GATE contract source inspection against ADR-0007 | Input and training reset contracts |
| Training results | Capture attempt-scoped target state, charge state and existing distinct hit and kill notifications after consequences. | GATE contract source inspection | Training snapshot, charge and event contracts |
| Diagnostic validity | Inspect distinct actual-step and input outcome marks and independent validity for all five metrics, including exclusion of rejected and superseded samples from success latency. | GATE contract source inspection | Probe and measurement summary contracts |
| UI and settings boundaries | UI receives touch-down screen coordinates. Settings expose three option families, selection and applied values. Independent ports take copied values in explicit units. | GATE contract source inspection | UI, movement, timing, camera, training and haptics contracts |
| Graph and import | Contracts retains Foundation as its sole dependency and has no engine references. Existing edges, GUIDs and generated fingerprints match base, and each new script has a unique companion. | GATE dependency and generated checks and Unity import log | Contracts assembly and Unity script metadata |
| Appearance and feel in integrated Gate 0 | pending human playtest | pending human playtest | On-device preview and dash visibility, walk-to-aim feel, camera, hit-stop, haptics and reset. No scene or presentation asset changes in this slice. |

## Tests

- Follow Architecture §10.1 and LESSONS item 15. Verify declarations using the named criteria above and preserve the inherited suites. With 0 new test lines, exercise silent behavior failures and essential gameplay in consumer slices PR-013AC (reset order and stale input), PR-018A/B and PR-021 (applied ID retention, reset and hidden cancellation), PR-022 (touch isolation), PR-023D (hit and kill ordering), and PR-026A/B (measurement outcomes and validity).
- The writer runs applicable sandbox checks from the candidate root. Run `python tools/ci/run_all.py` and `git diff --check`. Expect exit 0, all configured checks passing with `ALL: PASS`, and clean whitespace. Derive expected check counts from the runner's checks list. Compare generated fingerprints and the assembly reference inventory to the base and expect no differences.
- The controller owns GATE and Unity acceptance. On the pinned candidate use `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect successful import and compile and all inherited cases discovered and passing with no skips or new warnings.
- Require human visual acceptance of appearance and feel once the contracts are wired in Gate 0. Record the phone playtest and attach a screenshot or video for visual changes. This declaration slice has no Android artifact.

## Limits

- `Assets/_Sandspire/Runtime/Contracts/InputSampleId.cs` | +22 -0 | budget 22
- `Assets/_Sandspire/Runtime/Contracts/InputSampleId.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/SimCommand.cs` | +25 -9 | budget 34
- `Assets/_Sandspire/Runtime/Contracts/MotorSnapshot.cs` | +22 -0 | budget 22
- `Assets/_Sandspire/Runtime/Contracts/MotorSnapshot.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/MotorRenderSnapshots.cs` | +14 -0 | budget 14
- `Assets/_Sandspire/Runtime/Contracts/MotorRenderSnapshots.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/AimPreviewSnapshot.cs` | +22 -0 | budget 22
- `Assets/_Sandspire/Runtime/Contracts/AimPreviewSnapshot.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IAimPreviewView.cs` | +8 -0 | budget 8
- `Assets/_Sandspire/Runtime/Contracts/IAimPreviewView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IAimStateView.cs` | +14 -0 | budget 14
- `Assets/_Sandspire/Runtime/Contracts/IAimStateView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IAimTimePolicy.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IAimTimePolicy.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IInputSource.cs` | +14 -0 | budget 14
- `Assets/_Sandspire/Runtime/Contracts/IInputSource.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ITrainingResetParticipant.cs` | +11 -0 | budget 11
- `Assets/_Sandspire/Runtime/Contracts/ITrainingResetParticipant.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ITrainingResetRequester.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/ITrainingResetRequester.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/TrainingResetCompleted.cs` | +11 -0 | budget 11
- `Assets/_Sandspire/Runtime/Contracts/TrainingResetCompleted.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/TrainingTargetSnapshot.cs` | +20 -0 | budget 20
- `Assets/_Sandspire/Runtime/Contracts/TrainingTargetSnapshot.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ITrainingTargetView.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/ITrainingTargetView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IChargeView.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/IChargeView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IMeasurementProbe.cs` | +23 -0 | budget 23
- `Assets/_Sandspire/Runtime/Contracts/IMeasurementProbe.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IMeasurementSummaryView.cs` | +8 -0 | budget 8
- `Assets/_Sandspire/Runtime/Contracts/IMeasurementSummaryView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/MeasurementSummary.cs` | +25 -0 | budget 25
- `Assets/_Sandspire/Runtime/Contracts/MeasurementSummary.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/MeasurementValue.cs` | +12 -0 | budget 12
- `Assets/_Sandspire/Runtime/Contracts/MeasurementValue.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IPointerOverUi.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/IPointerOverUi.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IFeelSettingsView.cs` | +19 -0 | budget 19
- `Assets/_Sandspire/Runtime/Contracts/IFeelSettingsView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IFeelSettingsSelection.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IFeelSettingsSelection.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/WalkConfig.cs` | +17 -0 | budget 17
- `Assets/_Sandspire/Runtime/Contracts/WalkConfig.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IMovementSettingsTarget.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IMovementSettingsTarget.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IAimSlowdownSettingsTarget.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/IAimSlowdownSettingsTarget.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ICameraFeelSettingsTarget.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/ICameraFeelSettingsTarget.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ITrainingHitStopSettingsTarget.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/ITrainingHitStopSettingsTarget.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IHapticsService.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IHapticsService.cs.meta` | +2 -0 | budget 2

- Concrete estimates total 455 changed implementation lines including metadata, with 0 test lines and no migrations or generated outputs. Count additions and deletions, and count binary or mode-only changes as zero. The controller calculates the rendered spec contribution. The verified controller-rendered spec counts toward the overall 600-changed-line cap for code, tests and task spec. GATE verifies pinned content and exempts it from the separate 20-changed-line plan allowance. Report needs slicing if the rendered delivery cannot fit.
- Architecture §1 limits pure C# to 350 lines per file, contract docs to 300 and functions to 40. Apply four parameters per function, one public and at most three nonpublic top-level types per file, 12 fields or 20 for logic-free DTOs, five constructor dependencies, ten public methods, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces. Keep existing GUIDs and add metadata for every new script. Use BCL only within CONTRACTS §1 determinism rules. Add no generic helpers or dependencies.
- This row needs zero new test edges and zero edge quota. Reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` as the authority for internal test references and quotas, including newly discovered edges. Keep external references in `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. For any newly required internal edge, coordinate the source, target, consuming row, numeric quota and PR-006E dependency with the controller before editing. The authorized revision must budget the allowlist, exact affected generated outputs and metadata, and `tools/ci/generated_baseline.json`. Regenerate and refresh fingerprints together, preserving GUIDs.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore `SimCommand.cs` from the pinned base and remove the new scripts with their companions. Rerun the aggregate and whitespace checks. The controller verifies baseline Unity import and EditMode. Report changed files, added and deleted lines, commands and actual results, test counts and durations, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.
