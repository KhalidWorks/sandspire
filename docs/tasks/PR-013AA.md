# PR-013AA — Contracts

<!-- Controller spec SHA-256: 2619461910635d88e0e7f1b9342b0a4370c24022df0f1a29a115ae69e754dced -->

## Scope

P0 (Gate 0, GDD §15.7), plan gate `phase.foundation`. Writer Sol 6.2. Estimate 185 code and 0 tests.

- Apply GDD §§4.1–4.2, 4.7–4.8 and 14.2, CONTRACTS §§1–2 and 4, Architecture §§1–4 and ADR-0007. Declare immutable, copied simulation commands for walk, aim start/update/cancel/release, pause/resume and re-center. Carry walk as `WalkIntent` with signed values −1/0/+1 and neutral as the default. Give commands explicit discriminants and preserve both signed 16-bit aim components in 1/4096 safe-area widths. Quantization belongs to the input adapter.
- Document FIFO submission through `ISimCommandSink` at the input boundary before movement. Promotion submits neutral walk before aim start in the same sample. Keep transitions distinct, including aim release with its sampled displacement, across zero-step frames and hit-stop. Cancel clears intent without synthesizing release. The host handles admission and cleanup per CONTRACTS §1 and ADR-0007, including pause control, lifecycle drops and explicit rejection or overflow. PR-013AE adds diagnostic sample identity.
- Declare synchronous step participation with explicit fixed-step time in seconds and ordered registration phases for movement and training hit resolution. Input precedes movement and swept collision, which precede training hits and their synchronous consequences. The host owns execution, stable registration order within each phase and the final event flush.
- Declare `IHitStopRequester` with duration in seconds and `IRunPauseView` with getter-only pause state. The host applies hit-stop after the current step and uses the longest remaining duration for overlapping requests. RunManager owns pause state. Declare `IEntityIdAllocator` for deterministic, non-reused spawn IDs scoped to the current room attempt. Declare `RunStartRequest` with the explicit, unchanged recorded `ulong` seed. Runs records it at creation for save and replay.
- Declare injected `IIdGenerator` for opaque unique tokens at the application boundary and `IUtcClock` for recorded UTC ledger timestamps. Reuse the Foundation value types in `EntityId.cs` and `RoomAttemptId.cs` for entity identity and attempt scope. Callers wrap opaque tokens using the existing Foundation types `RunId`, `RoomAttemptId`, `TransactionId`, `OperationId` and `SaveRequestId` in their same-named source files. Match the seed type of Foundation's `DeterministicRng.cs` (`DeterministicRng(ulong)`) and seconds convention of `FixedStepClock.cs` (`RequestHitStop`). These declarations invoke neither runtime service.
- Use C# 9 interfaces, enums, readonly structs and primitive numerics. Use Unity's .NET BCL `System.DateTimeOffset` as the UTC value type and standard argument exceptions for any constructor validation. Use the existing local checks and Unity's built-in script import and compiler for verification.
- Exclude host, queue, allocator and clock implementations, input adapters, participant wiring, training damage, replay encoding, persistence and migrations, tuning, scenes, assets for presentation, package changes, cloud CI and workflows. Host behavior belongs to PR-013AB and PR-013AC, application adapters to PR-013AD, and movement and training implementations to PR-018B and PR-023D.

## Dependencies

- PR-010C — attempt and durable operation identities.
- PR-012B — hit-stop, pause and fixed-step clock boundaries.
- PR-013D — event payloads and out-of-step delivery boundary.
- PR-008D — walk and dash input ordering, lifecycle and device acceptance.

## Allowed paths

- `Assets/_Sandspire/Runtime/Contracts/SimCommand.cs`
- `Assets/_Sandspire/Runtime/Contracts/SimCommand.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/SimCommandKind.cs`
- `Assets/_Sandspire/Runtime/Contracts/SimCommandKind.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/WalkIntent.cs`
- `Assets/_Sandspire/Runtime/Contracts/WalkIntent.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/ISimCommandSink.cs`
- `Assets/_Sandspire/Runtime/Contracts/ISimCommandSink.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IHitStopRequester.cs`
- `Assets/_Sandspire/Runtime/Contracts/IHitStopRequester.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IEntityIdAllocator.cs`
- `Assets/_Sandspire/Runtime/Contracts/IEntityIdAllocator.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IRunPauseView.cs`
- `Assets/_Sandspire/Runtime/Contracts/IRunPauseView.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/RunStartRequest.cs`
- `Assets/_Sandspire/Runtime/Contracts/RunStartRequest.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IUtcClock.cs`
- `Assets/_Sandspire/Runtime/Contracts/IUtcClock.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/ISimulationStepParticipant.cs`
- `Assets/_Sandspire/Runtime/Contracts/ISimulationStepParticipant.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IIdGenerator.cs`
- `Assets/_Sandspire/Runtime/Contracts/IIdGenerator.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Walk and aim commands | Inspect the command kind and payload mapping for neutral default, all three walk values, both quantized aim components and separate cancel and release transitions. Check the documented neutral-before-aim FIFO sequence against ADR-0007. | GATE contract source inspection | Input boundary and future replay contract |
| Step participation | Inspect explicit step time and phase order. Movement precedes the synchronous training-hit phase at the fixed-step boundary. | GATE contract source inspection against GDD §4.7 | SimulationHost and participant contracts |
| Hit-stop and pause | Inspect the seconds-based request and getter-only pause state against the existing clock and ownership rules. | GATE contract source inspection against CONTRACTS §§1–2 | Hit-stop and pause interfaces |
| Entity identity | Inspect that the allocator returns Foundation's attempt-scoped entity type and specifies deterministic allocation with no ID reuse. | GATE contract source inspection against CONTRACTS §2 | Spawn identity contract |
| Recorded run inputs | Inspect full-width seed storage, injected opaque ID generation and UTC ledger clock declarations. | GATE contract source inspection and Unity compile | Run start, replay inputs, save inputs and ledger contracts |
| Assembly and import | Contracts compiles with no engine reference and the existing Foundation dependency. New scripts have unique metadata GUIDs and the test assembly graph matches the base. | Graph check, generated check and GATE Unity import and compile log | Contracts assembly and script metadata |
| Appearance and feel when integrated | pending human playtest | pending human playtest | Gate 0 playtest for walk-to-aim promotion and training hit-stop once wired. The slice changes no scenes or presentation assets. |

## Tests

- Architecture §10.1 and LESSONS item 15 apply. Use the source assertions above for declaration-level risks and run inherited checks. The zero-test estimate reserves FIFO promotion, pause, hit-stop and fixed-step ordering behavior tests for PR-013AB, attempt identity and seed replay behavior for PR-013AC, and training hit behavior for PR-023D. Preserve all inherited cases.
- Writer runs applicable sandbox checks from the candidate root. Run `python tools/ci/dependency_gate.py`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check`. Expect exit 0 for each, all configured stages passing, `ALL: PASS` and clean whitespace. Derive the expected check count from the checks list. Compare the assembly reference inventory and generated fingerprints against the base and expect identical results.
- The controller owns GATE verification and required Unity acceptance. Run the pinned candidate through `"$UNITY_EDITOR" -batchmode -projectPath "$CANDIDATE" -runTests -testPlatform EditMode -testResults "$EVIDENCE_DIR/editmode.xml" -logFile "$EVIDENCE_DIR/editmode.log"`. Expect clean script import and compilation, all inherited cases discovered and passing, no skips and no new warnings.
- Require human visual acceptance for changes to appearance or feel in the integrated Gate 0 build. Capture a screenshot or video for visual changes and record device playtest results for walk-to-aim and training hit-stop under ADR-0007. No device build is required for these declarations.

## Limits

- `Assets/_Sandspire/Runtime/Contracts/SimCommand.cs` | +47 -0 | budget 47
- `Assets/_Sandspire/Runtime/Contracts/SimCommand.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/SimCommandKind.cs` | +15 -0 | budget 15
- `Assets/_Sandspire/Runtime/Contracts/SimCommandKind.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/WalkIntent.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/WalkIntent.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ISimCommandSink.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/ISimCommandSink.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IHitStopRequester.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IHitStopRequester.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IEntityIdAllocator.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IEntityIdAllocator.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IRunPauseView.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IRunPauseView.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/RunStartRequest.cs` | +16 -0 | budget 16
- `Assets/_Sandspire/Runtime/Contracts/RunStartRequest.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IUtcClock.cs` | +9 -0 | budget 9
- `Assets/_Sandspire/Runtime/Contracts/IUtcClock.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ISimulationStepParticipant.cs` | +12 -0 | budget 12
- `Assets/_Sandspire/Runtime/Contracts/ISimulationStepParticipant.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IIdGenerator.cs` | +14 -0 | budget 14
- `Assets/_Sandspire/Runtime/Contracts/IIdGenerator.cs.meta` | +2 -0 | budget 2

- Implementation allowance totals 185 changed lines including metadata, with 0 test lines. There are no migrations or generated-output changes. Count additions plus deletions and count binary or mode-only changes as zero lines. The controller calculates the rendered task spec's contribution. The verified controller-rendered task spec counts toward the overall 600-changed-line cap for code, tests and task spec. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report needs slicing if the work cannot fit.
- Architecture §1 limits pure C# to 350 lines per file, contract docs to 300 and functions to 40. Use at most four parameters per function, one public and three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs, five constructor dependencies, ten public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces.
- Keep `noEngineReferences`. Use the built-in C# and .NET BCL facilities in the pinned Unity 6000.6.10f1 runtime subject to CONTRACTS §1 determinism restrictions. Unity engine and Editor APIs are outside runtime scope. Keep existing GUIDs and supply each new script's Unity `.meta`. CLI parsing, serialization, structural validation, source parsing and file I/O remain with existing tooling where applicable. Add no generic helpers or dependencies.
- New test edges and edge quota for this slice are zero. Keep internal direct test assembly references and quotas, including newly discovered edges, in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. Keep external references in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If an internal edge is discovered, coordinate the consuming row, source, target, quota and PR-006E dependency with the controller before implementation. An authorized revision must list the policy, exact generated asmdefs and companions, and `tools/ci/generated_baseline.json` with budgets. Regenerate outputs and fingerprints together while preserving GUIDs.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the pinned base by removing the new contract scripts and companions together. Rerun the dependency, graph, generated and aggregate checks and have the controller verify the baseline Unity compile and EditMode suite. Report changed files, additions and deletions, actual commands and results, test counts and durations, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.
