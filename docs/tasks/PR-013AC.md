# PR-013AC — Runs

<!-- Controller spec SHA-256: 090e75aef5b9b2f4652d00acdf9ce08f4aef9cbf0b16e858aecec29f26747ebe -->

## Scope

P0, Gate 0 (GDD §15.7), plan gate `phase.foundation`. Writer Sol 6.2. Plan estimate 245 implementation and 215 test changed lines. Apply GDD §§4.7–4.9, 5.5, 14.2, 14.5–14.6 and 14.8–14.9, CONTRACTS §§1–2 and 4 (ADR-0001), ADR-0007 and Architecture §§1, 3–4, 9 and 10.1.

- Extend Runs to own room entry, clear, retry and exit. Accept `RunStartRequest.Seed` and request opaque tokens through injected `IIdGenerator.NewId` at live run creation and each attempt boundary. Accept recorded identities on restoration. Expose seed and identities to recording consumers before stepping. Derive the room instance from run ID and room index. Validate a supplied room seed before activation. Own the four independent room RNG instances and recreate them from the entry seed on retry. Expose streams only to their designated drawing consumers through the integration seam. Clear retains room ownership until exit or retry. Allocate entity IDs in spawn order within the active attempt and restart the sequence under the new ID.
- Route fall and button through `ITrainingResetRequester` to one pending reset. Commit outside the step and its flush, ahead of same-boundary input and eligibility checks, including with zero elapsed time and after clear. Stop old-attempt steps at the boundary. Discard old timing carry and hit-stop on attempt change. Clear stale queued input and applied walk intent on lifecycle invalidation. Establish the new attempt and streams, then call `ITrainingResetParticipant.ResetTraining` synchronously in registration order to restore entry state, including motion and both snapshots, clear capture and buffered aim/dash without release, and require a fresh touch. PR-023C wires movement, aim policy and training in that relative order. Enqueue `TrainingResetCompleted` once after callbacks and deliver out of step before the first new step. Scope registrations and pending requests to their owners.
- Use `IMeasurementProbe` to bracket real steps from ordered input through flush with matching attempt and step index. Mark host-owned commands applied at effect time, including control actions processed without a step. Reject ineligible and overflowing submissions and report each dropped queued command once through `MarkRejected` with original kind and sample ID. Keep capacity diagnostics. Route movement commands with their identity so DashModel owns application, rejection and replacement, including when a deferred dash takes effect. Preserve existing host entry points, ordered input, 120 Hz timing, pause, hit-stop and steady-step 0 B.
- Reuse base files under `Assets/_Sandspire/Runtime/`. In `Features/Runs/Core/`, reuse `SimulationHost.cs` (`Tick`, `TrySubmit`, `CommandRoutes`), `SimulationCommandQueue.cs` (bounded queues), `SimulationParticipants.cs` (step order) and `RunManager.cs` (`Attempt`, `AcceptsInput`). In `Foundation/`, reuse `FixedStepClock.cs` (`Advance`, `StepSeconds`), `FixedBuffer.cs` (`TryEnqueue`, `TryDequeue`) and `DeterministicRng.cs` (`DeriveRoomSeed`, `DeriveStreamSeed`). In `Contracts/`, reuse the same-named types in `RunStartRequest.cs`, `IIdGenerator.cs`, `IEntityIdAllocator.cs`, `IMeasurementProbe.cs`, `ITrainingResetRequester.cs`, `ITrainingResetParticipant.cs` and `TrainingResetCompleted.cs`. Reuse `TypedEventBus.cs` (`Prepare`, `BeginStep`, `Flush`, `EnqueueOutOfStep`, `DrainOutOfStep`). Keep the legacy movement implementation outside Runs and adapt the injected routes here.
- Use C# 9 arrays, checked integer arithmetic and BCL `System.Array.Clear`, `Action<T>`, `Func<T>` and standard argument/state exceptions for storage, dispatch and validation. Use UTF EditMode with `NUnit.Framework.TestAttribute`, `TestCaseAttribute` and `Assert.That`. Use Unity built-in script import and batch EditMode discovery for verification. Reuse existing gates and pinned tools for structural validation and source parsing. CLI parsing, serialization and file I/O need no new code.
- Exclude full RunManager flow (PR-048), Unity frame driver and Composition wiring (PR-023C), movement and collision rules, measurement storage, replay encoding and save formats, progression and rewards, balance, scenes, presentation assets, package changes, cloud CI and workflows.

## Dependencies

- PR-013AB — fixed-step host and ordered input.
- PR-013AD — application-boundary ID source and recorded inputs.
- PR-013AE — reset, sample identity and measurement contracts.
- PR-009 — pinned room seed and stream derivation.

## Allowed paths
- `Assets/_Sandspire/Runtime/Contracts/EventChannel.cs`

- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RoomAttemptLifecycle.cs`
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RoomAttemptLifecycle.cs.meta`
- `Assets/_Sandspire/Runtime/Foundation/FixedStepClock.cs`
- `Assets/_Sandspire/Tests/Core/RoomAttemptLifecycleTests.cs`
- `Assets/_Sandspire/Tests/Core/RoomAttemptLifecycleTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Reset ordering | `Tick_CommitsResetInRegistrationOrderBeforeStep` checks a request during a step. The old step and flush finish, reset wins over pending input, participants receive the fresh ID in registration order and one completion precedes the first fresh step. | RoomAttemptLifecycleTests.cs and Core EditMode XML | Training reset request, participant and event contracts |
| Retry after clear | `Tick_RetriesClearedRoomWithoutAnOldStep` exercises each reset source and duplicate requests. A zero-step Tick commits once after clear with the same room instance and a fresh attempt. | RoomAttemptLifecycleTests.cs and Core EditMode XML | RunManager and retry contracts |
| Recorded room state | `RoomAttempt_RestoresSeedStreamsAndEntitySequence` verifies seed and identity handoff before play, four reproducible independent streams, entity sequence restart without ID reuse, and mismatched room seed rejection before activation. | RoomAttemptLifecycleTests.cs and Core EditMode XML | Run start, RNG and entity allocation contracts |
| Stale input | `Lifecycle_ClearsWalkAndReportsDroppedCommands` checks neutral walk and one rejection per removed command with original kind and sample ID. Cover pause, exit, restart, run end and durable-save wait. Retry clears buffered aim/dash through participants without release. | RoomAttemptLifecycleTests.cs and Core EditMode XML | Walk intent and host queue contracts |
| Live command outcomes | `Commands_ReportHostOutcomesAndDelegateMovement` checks host effect-time application and rejected submissions, including overflow. Movement receives FIFO commands with original sample IDs and the host never duplicates its outcome marks. | RoomAttemptLifecycleTests.cs and Core EditMode XML | Command routes and probe contracts |
| Actual steps | `Tick_MarksOnlyExecutedSteps` checks matching begin/end around input through flush, step index reset on a new attempt and zero marks or command applications on a frame with no step. Accepted gameplay input survives that frame absent lifecycle cleanup. | RoomAttemptLifecycleTests.cs and Core EditMode XML | Clock, event bus and step measurement contracts |
| Graph and import | Reuse approved edges, preserve generated output and GUIDs, and import the new scripts with companions. | GATE graph and fingerprint checks and Unity import log | Runs and Core test assemblies and script metadata |
| Appearance and feel | pending human playtest | pending human playtest | Integrated Gate 0 training scene, retry feedback and movement on fresh touch |

## Tests

- In `Assets/_Sandspire/Tests/Core/RoomAttemptLifecycleTests.cs`, implement `Tick_CommitsResetInRegistrationOrderBeforeStep`, `Tick_RetriesClearedRoomWithoutAnOldStep`, `RoomAttempt_RestoresSeedStreamsAndEntitySequence`, `Lifecycle_ClearsWalkAndReportsDroppedCommands`, `Commands_ReportHostOutcomesAndDelegateMovement` and `Tick_MarksOnlyExecutedSteps`. Keep exact spelling and casing per LESSONS item 15. Use explicit elapsed time, injected tokens, fixed seeds and self-contained probes and participants. Preserve inherited tests and run without skips. Apply Architecture §10.1 to silent determinism, lifecycle and measurement failures and essential retry behavior.
- Writer runs `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check` in the candidate sandbox. Expect exit zero, a valid graph, matching fingerprints, `ALL: PASS` and clean whitespace. Derive expected check counts from the runner's checks list. If runner checks change in a separately authorized scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The controller owns GATE and Unity acceptance. Use `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect clean import and compilation, named and inherited cases discovered and passing, zero skips and the inherited steady-step allocation check passing.
- Require visual acceptance on the integrated Gate 0 Android build per ADR-0007. Exercise fall and button retry after clear, retry while holding walk or aim, and movement on fresh touch. Judge entry appearance and reset feel. Record phone and APK identity and attach a screenshot or video for any visual change. This pure Runs slice has no standalone Android artifact.
- Report files, additions and deletions, commands and actual results, test counts and durations, generated inventory and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

Use C# 9 block-scoped namespaces and the Unity BCL under CONTRACTS §1 determinism restrictions. Unity is pinned to 6000.6.10f1. Use locked `com.unity.test-framework` 1.8.0 and `com.unity.ext.nunit` 2.1.0 through the existing test assembly. Runs has `noEngineReferences`. Keep UnityEngine and UnityEditor calls outside the slice.

Reuse existing `Sandspire.Tests.Core` grants to Runs, Contracts and Foundation in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`Entries`, shared quota 35 per existing Core grant). This slice reserves zero new edges and zero policy or generation changes. For a newly discovered required direct internal edge, coordinate exact paths, quotas and the PR-006EC dependency with the controller before editing. Record source, target, consuming row, quota and provenance in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. In the authorized revision regenerate affected outputs and refresh `tools/ci/generated_baseline.json` together, inventorying additions, modifications and deletions including .meta and preserving GUIDs.

Architecture §1 caps logic and Editor tools at 350 lines per file, tests at 400, Unity adapters and MonoBehaviours at 250, Composition at 300, generated C# at 600 and contracts at 300. Cap functions at 40 lines and four parameters, nesting at three, cyclomatic and cognitive complexity at 10 and 15, and each class at 12 fields (20 for logic-free DTOs), five constructor dependencies, ten public methods and three implemented interfaces. Use one public and at most three nonpublic top-level types per file.

Count additions and deletions against each budget. Binary and mode-only changes count as zero. Include metadata for each new script and preserve existing GUIDs. Baseline scope has zero migrations and zero generated additions, modifications or deletions, including companions and fingerprints. The 1,000-changed-line cap covers code, tests and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies pinned content and exempts it from the separate 20-changed-line plan allowance. Report needs slicing if delivery would exceed the cap.

- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationHost.cs` | +72 -11 | budget 83
- `Assets/_Sandspire/Runtime/Features/Runs/Core/SimulationCommandQueue.cs` | +33 -8 | budget 41
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RunManager.cs` | +25 -4 | budget 29
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RoomAttemptLifecycle.cs` | +82 -0 | budget 82
- `Assets/_Sandspire/Runtime/Features/Runs/Core/RoomAttemptLifecycle.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Foundation/FixedStepClock.cs` | +8 -0 | budget 8
- `Assets/_Sandspire/Tests/Core/RoomAttemptLifecycleTests.cs` | +213 -0 | budget 213
- `Assets/_Sandspire/Tests/Core/RoomAttemptLifecycleTests.cs.meta` | +2 -0 | budget 2

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the modified Runs and Foundation files from the pinned base and remove the new runtime and test scripts with their .meta companions. Restore policy, generated outputs and fingerprints together if an authorized edge revision was used. Rerun graph, generated and aggregate sandbox checks and verify baseline GUIDs. The controller verifies baseline EditMode acceptance.
