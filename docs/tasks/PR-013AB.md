# PR-013AB — Runs

<!-- Controller spec SHA-256: d3949531a74b15c3e3bf1dd7b329a444753144cc0572d9f53aac864700911814 -->

## Scope

Plan phase `p0`, gate key `phase.foundation`. This is a Gate 0 simulation prerequisite. Writer **Sol 6.2**. Plan estimate **395 implementation / 210 test changed lines**.

- Implement the pure Runs `SimulationHost` under GDD §§4.1, 4.7–4.8 and 14.2, CONTRACTS §§1–2 (ADR-0001), and Architecture §§3–4 and 7. The host owns one `FixedStepClock` and implements `IHitStopRequester` and `ISimCommandSink`. `Tick(elapsed)` receives explicit unscaled seconds. Drain the bus's out-of-step queue before reading the current run, durable-save wait and pause conditions, even on inactive, paused, save-wait or zero-step frames. Process pause/resume at the control boundary so resume is possible without a simulation step. RunManager alone mutates pause state and exposes it through `IRunPauseView`. Recheck eligibility between steps.
- Preserve 120 Hz, 50 ms frame admission, the six-executed-step cap, fractional carry and observable `simulation_overrun`. A hit-stop requested inside a step takes effect after that step and its flush. Freeze during pause, retain pending whole steps and fractional carry during hit-stop, and consume the maximum outstanding stop using unclamped elapsed time. On expiry run retained steps first and admit only the post-expiry slice under normal rules. Apply the cap across retained and newly admitted work. Keep the clock's admitted-time conversion seam for PR-020.
- Apply the bounded FIFO at the input boundary before movement. Route quantized walk, aim start/update/cancel/release and re-center to their injected consumers. Preserve exact payloads and same-step order, including neutral walk before aim start on promotion (ADR-0007, `docs/ADR/0007-ground-walk-and-dash-input.md`). Retain accepted gameplay input across zero-step frames and hit-stop. Reject gameplay input while paused, inactive or waiting for durable save. Clear queued commands at room exit/restart, run end and durable-save wait through the host boundary. Report overflow through the false submission result and capacity diagnostic. Use the supplied attempt identity and step index for bus scope. Execute Movement (including swept collision) then TrainingHits (including synchronous hit consequences) in registration order within each phase, then flush in-step events. These are the PR-013AA participant phases. Preserve their positions in the full CONTRACTS §1 order.
- Reuse `Runtime/Foundation/FixedStepClock.cs` (`FixedStepClock.Advance`, `RequestHitStop`, `StepSeconds` and the admission policy), `FixedBuffer.cs` (`FixedBuffer<T>.TryEnqueue`, `TryDequeue`, `Clear`) and `ISimulationLog.cs` (capacity and overrun reporting) under `Assets/_Sandspire/`. Extend the clock locally for interruptible execution if needed, preserving existing callers and tests. Reuse `Runtime/Contracts/TypedEventBus.cs` (`BeginStep`, `DrainOutOfStep`, `Flush`), `SimCommand.cs`, `ISimCommandSink.cs`, `IHitStopRequester.cs`, `IRunPauseView.cs` and `ISimulationStepParticipant.cs` at their existing contracts. Reuse `Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`Entries`), `FoundationLayout.cs` and `tools/ci/regenerate_test_asmdefs.py` for the existing generated assembly pipeline.
- Use approved BCL arrays and `System.Array.Clear` for preallocated participant storage, `System.Math` and standard argument exceptions as needed, and `System.GC.GetAllocatedBytesForCurrentThread` in tests for byte assertions. Use UTF's NUnit attributes and `Assert.That`, and PERF's `Measure.Method(...).GC().Run()` for sampling. Unity built-ins are permitted within the documented assembly boundaries. This pure host needs no UnityEngine calls. Reuse the existing Unity CLI and repo tools for discovery, structural checks, source parsing, serialization and file I/O. No new generic tooling.
- Exclude Unity frame driver and Composition wiring, touch classification, player motion, combat rules, aim slow-motion policy (PR-020), replay and telemetry, full RunManager (PR-048), and PR-013AC room lifecycle, RNG, allocation and reset orchestration. No asset, scene, save format, balance, package, cloud CI or workflow changes. Use injected control/command routes for this slice.

## Dependencies

- PR-013AA — command, pause view, hit-stop and participant contracts.
- PR-011A — fixed-capacity buffers and locked performance test support.
- PR-006EC — operational test-assembly generator and allowlist prerequisite under the accepted test-assembly ADR. Coordinate its plan dependency and the concrete path/quota reservation with the controller under Architecture §9. The controller renders any plan revision.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs.meta`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs.meta`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationParticipants.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationParticipants.cs.meta`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs.meta`
- `Assets/_Sandspire/Runtime/Foundation/FixedStepClock.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef`
- `Assets/_Sandspire/Tests/Core/SimulationHostTests.cs`
- `Assets/_Sandspire/Tests/Core/SimulationHostTests.cs.meta`
- `tools/ci/generated_baseline.json`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework
- PERF — Performance Testing API

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Ordered step | Input, Movement in registration order, TrainingHits in registration order, then event flush. | `Tick_ExecutesParticipantsAndFlushInOrder` in SimulationHostTests.cs | Participant and event bus contracts |
| Ordered walk and aim | FIFO preserves neutral walk, aim transitions and the release payload until the next executed step, including across hit-stop and zero-step frames. | `Tick_PreservesWalkAndAimOrderAcrossStoppedFrames` in SimulationHostTests.cs | Command sink and walk/aim payload contracts |
| Input rejection and cleanup | Full queue rejects visibly and preserves accepted entries. Inactive/save-wait input is rejected, with stale work cleared at lifecycle boundaries. | `TrySubmit_RejectsOverflowAndClearsAtLifecycleBoundaries` in SimulationHostTests.cs | Queue and capacity diagnostic contracts |
| Injected timing | Fractional carry, 120 Hz cadence and the 50 ms and six-step caps follow explicit elapsed input. Discarded time is reported. | `Tick_UsesInjectedTimeAndReportsOverrun` in SimulationHostTests.cs | Clock and simulation log contracts |
| Hit-stop | Current step completes. Maximum overlapping stop consumes raw elapsed time. Retained work precedes newly admitted time on expiry and shares the frame cap. | `Tick_PreservesPendingStepsThroughHitStop` in SimulationHostTests.cs | Clock and hit-stop requester contracts |
| Pause and progress gate | Drain external events before checking eligibility. Pause freezes the clock and remaining stop, rejects gameplay input and permits resume through the control boundary. Inactive/save-wait frames run no steps. | `Tick_DrainsExternalEventsBeforeCheckingRunState`, `Tick_PauseFreezesTimeAndAllowsResume` in SimulationHostTests.cs | RunManager read view and external event contracts |
| Stable allocations | Warmed step with commands, participants and event dispatch allocates exactly 0 B. | `Tick_SteadyStepAllocatesZeroBytes` in SimulationHostTests.cs | Runs hot path |
| Test graph and generation | Tests.Core has the authorized Runs edge, existing external references and byte-stable generated outputs with unchanged GUIDs. | GATE graph check, generation proof and EditMode compilation | Test policy, Core asmdef and fingerprint manifest |
| Appearance and feel | pending human playtest | pending human playtest | Gate 0 integrated build, walk-to-aim and hit-stop recovery |

## Tests

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

- In `Assets/_Sandspire/Tests/Core/SimulationHostTests.cs` implement `Tick_ExecutesParticipantsAndFlushInOrder`, `Tick_PreservesWalkAndAimOrderAcrossStoppedFrames`, `TrySubmit_RejectsOverflowAndClearsAtLifecycleBoundaries`, `Tick_UsesInjectedTimeAndReportsOverrun`, `Tick_PreservesPendingStepsThroughHitStop`, `Tick_DrainsExternalEventsBeforeCheckingRunState`, `Tick_PauseFreezesTimeAndAllowsResume` and `Tick_SteadyStepAllocatesZeroBytes`. Use self-contained fixtures and explicit elapsed inputs. Include a stop expiring mid-frame, a frame hitting the combined cap and an external callback changing eligibility before admission. Warm up all participants, command paths and event subscriptions before the byte measurement. Keep assertions and test fixture allocations outside the measured interval. Keep every existing test and named evidence method. Apply Lessons items 1–3 and 13–15, including exact spelling and casing with no skips, renames, merges or splits.
- Writer runs `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check` locally in the sandbox. Expect exit zero, valid graph, matching fingerprints, aggregate `ALL: PASS` and no whitespace errors. Derive expected check counts from the runner's checks list and aggregate stages. If changing runner checks in a separately authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- Controller runs the pinned test-asmdef renderer twice in fresh scratch directories under the PR-006EC generation contract and compares bytes to the candidate. Bind the generation proof to PR-013AB, the pinned base, the configured owner and the reviewed renderer SHA-256. Use `python3 -I -B tools/ci/regenerate_test_asmdefs.py /tmp/test-results --base-manifest /tmp/pinned-generated-baseline.json` in the controller's isolated render environment. Expect exit zero and byte-identical results across renders and candidate. Compare every test asmdef and companion to the pinned base. Only Core asmdef bytes and its fingerprint should differ.
- Controller owns GATE and Unity acceptance. The pinned Editor command is `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE/editmode.xml" -logFile "$EVIDENCE/editmode.log"`. Expect successful compilation, zero new warnings, discovery of all named cases, no failures or skips and the warmed 0 B assertion. Use Architecture §10.1 for silent timing, ordering, lifecycle and allocation failures and essential gameplay cases.
- Require human visual acceptance for appearance and feel on the integrated Gate 0 build when the driver, movement and training hit wiring are available. Exercise walk-to-aim promotion, release during hit-stop and pause/resume. Attach a screenshot or video for any visual change and record the APK identity and device when applicable, per ADR-0007. The pure host has no standalone scene or APK deliverable.
- Report files, commands, exit codes, test counts, durations, additions/deletions, generated inventory and outstanding issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

Use C# 9 block-scoped namespaces. Unity is pinned to 6000.6.10f1 (40e81493c67d). In Tests.Core use `com.unity.test-framework` 1.8.0, its locked `com.unity.ext.nunit` 2.1.0 and `com.unity.test-framework.performance` 6.6.0 via the existing asmdef references. BCL use follows CONTRACTS §1. No new dependencies, hot-path allocations or Unity engine references in Runs. Use existing tools for regeneration and validation. CLI parsing, serialization, validation, source parsing and file I/O need no new implementation.

In `TestAssemblyReferenceAllowlist.cs`, grant `Sandspire.Tests.Core` → `Sandspire.Runs` with consuming row PR-013AB, shared source quota 35 (the one quota that every `Sandspire.Tests.Core` grant must share) and baseline provenance PR-013AB. Preserve existing grants. Record any further necessary internal edge discovered during implementation in the same source with the real assemblies, PR-013AB and its shared quota. Coordinate any additional affected paths or quota changes with the controller before editing them. External references stay in `FoundationLayout.cs`. Regenerate atomically, preserving all existing GUIDs and companion bytes. Generated inventory is one modified `Sandspire.Tests.Core.asmdef`, zero added or deleted outputs, zero changed generated companions, and the single corresponding digest update. New handwritten Unity sources receive fresh .meta GUIDs. No migrations, new folders or binary changes.

Architecture §1 caps logic and Editor tools at 350 lines per file, Unity adapters and MonoBehaviours at 250, Composition at 300, tests at 400, generated C# at 600 and contracts at 300. Functions are capped at 40 lines, four parameters and nesting depth three. Keep cyclomatic/cognitive complexity at 10/15 or less, one public and at most three nonpublic top-level types, 12 fields (20 for logic-free DTOs/records), five constructor dependencies, ten public methods and three implemented interfaces.

File estimates count additions and deletions. Each budget caps their sum. The 395/210 subtotals include metadata and generated output. The **1,000-changed-line delivery cap** also includes the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Escalate for slicing if the delivery would exceed the cap.

- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs` | +150 -0 | budget 150
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs` | +60 -0 | budget 60
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationParticipants.cs` | +55 -0 | budget 55
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationParticipants.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs` | +55 -0 | budget 55
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Foundation/FixedStepClock.cs` | +33 -9 | budget 42
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | +1 -0 | budget 5
- `Assets/_Sandspire/Tests/Core/Sandspire.Tests.Core.asmdef` | +1 -0 | budget 10
- `tools/ci/generated_baseline.json` | +1 -1 | budget 10
- `Assets/_Sandspire/Tests/Core/SimulationHostTests.cs` | +208 -0 | budget 208
- `Assets/_Sandspire/Tests/Core/SimulationHostTests.cs.meta` | +2 -0 | budget 2
## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the pinned base clock, allowlist, generated Core asmdef and digest together. Remove the four new Runs sources and the test source with their .meta companions. Verify the restored GUIDs and output bytes against the base. Rerun `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py`, then have the controller verify the restored EditMode suite. Expect clean checks and the base test inventory.
