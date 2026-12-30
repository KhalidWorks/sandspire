# PR-019AA — Contracts

<!-- Controller spec SHA-256: 65096ed72500392d7c1d8e0a744463c895da273f1f1d9f17bfe288dcf1b87cca -->

## Scope

Phase `p0` · gate `phase.foundation` · writer Sol 6.2 · plan estimate 52 code, 0 tests.

Declare the aim data boundaries for GDD §§4.1, 4.3, 4.7, 14.2, 14.4 and 14.5. Apply CONTRACTS §§1–2 for 120 Hz step ordering and attempt-scoped identity, ADR-0008 for step-start inputs and release-time revalidation, ADR-0007 for simulation input timing, the C# 9 block-namespace ADR, and Architecture §§1, 3, 9 and 10.1.

- Declare `IAimTargetSnapshot` as a read-only view of the current attempt at the start of the executed step, available before aim commands consume it. Copy every live, hittable target exactly once into bounded caller-owned storage, with a valid unique `EntityId` and its world-space `Vec2` position. Document a written prefix count and explicit completeness. A valid empty roster is complete. A stale attempt, unavailable snapshot or insufficient capacity is incomplete. The copy is allocation-free, the span is borrowed only for the call, and consumers discard the entire incomplete result.
- Declare `IFrozenAimGeometry` separately from `ICollisionWorld`. Provide a point segment query from player to aim point for occlusion and a body sweep over the entire requested dash displacement for arrival prediction. Both use the same current-attempt geometry frozen at step start, including the start poses of moving blockers. Apply execution barrier eligibility and first-contact rules to each query shape, including stable ID tie-breaking at equal contact times. Report the first blocking contact or a complete miss, with contact time normalized over the full query path. Distinguish incomplete or stale queries from misses and require consumers to discard incomplete outputs.
- Use C# 9 interfaces, readonly value types and primitive values, with .NET BCL `System.Span<T>` for the caller buffer. Reuse `Runtime/Foundation/EntityId.cs` (`EntityId`, `IsValid`, `CompareTo`), `Runtime/Foundation/RoomAttemptId.cs` (`RoomAttemptId`) and `Runtime/Foundation/Vec2.cs` (`Vec2`), under `Assets/_Sandspire/`. Reuse `Runtime/Contracts/CollisionBarrier.cs` (`CollisionBarrier`, `HasHit`) for contact data and `Runtime/Contracts/CollisionQuery.cs` (`CollisionQuery`) for the swept body bounds and displacement shape. The frozen sweep interprets displacement as the full prediction path. Preserve the existing one-step semantics of `Runtime/Contracts/ICollisionWorld.cs` (`ICollisionWorld`).
- Exclude snapshot capture, physics and query implementation, candidate ranking, preview publication, raw fallback and dwell implementation, execution collision changes, combat, wiring, balance changes, scenes, saves, migrations, generators, package or assembly changes, plan edits, cloud CI and workflows. PR-021 owns the consumer and PR-023D owns the training producers.

## Dependencies

- PR-019A supplies the collision query and barrier contracts and the existing execution sweep boundary.

## Allowed paths

- `Assets/_Sandspire/Runtime/Contracts/IAimTargetSnapshot.cs`
- `Assets/_Sandspire/Runtime/Contracts/IAimTargetSnapshot.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/IFrozenAimGeometry.cs`
- `Assets/_Sandspire/Runtime/Contracts/IFrozenAimGeometry.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Target roster | `IAimTargetSnapshot` declares a complete step-start roster of live hittable targets from the current attempt, each with a unique valid ID and world-space position. | GATE candidate API inspection | Aim target contract |
| Bounded copy | `IAimTargetSnapshot` declares allocation-free caller storage and an explicit incomplete outcome for stale attempt, unavailable data or insufficient capacity. The consumer must discard partial data. | GATE candidate API inspection | Aim target buffer contract |
| Frozen point occlusion | `IFrozenAimGeometry` queries the full point segment against frozen step-start blockers using execution eligibility and first-contact rules. | GATE candidate API inspection | Aim occlusion contract |
| Frozen body prediction | `IFrozenAimGeometry` queries the full swept-body path, exposes the earliest barrier and distinguishes incomplete results from a complete miss. The consumer must discard incomplete data. | GATE candidate API inspection | Aim arrival prediction and execution collision contracts |
| Assembly and import | Both contracts compile in engine-free `Sandspire.Contracts` using its existing Foundation reference. Both scripts have matching metadata with unique GUIDs. | GATE Fast Checks and Unity Compile/import | Contracts assembly and two script assets |
| Appearance and feel after integration | pending human playtest | pending human playtest | Aim line, arrival marker, first impact marker and release feel |

## Tests

- Writer sandbox runs `python tools/ci/run_all.py` and expects exit 0 with every configured check passing. Derive expected check counts from the runner's checks list. Run `git diff --check` and expect exit 0 with no diagnostics. Verify the delivery inventory against Allowed paths and report additions and deletions.
- Controller GATE inspects the declarations and their documented semantics, verifies pinned spec content, compiles and imports the exact candidate in the pinned Unity Editor, and runs applicable inherited EditMode checks. Expect clean import and compilation with all applicable checks passing. Apply Lessons item 15 to any named verification identifier.
- Architecture §10.1 assigns zero new test lines to this declaration-only row. PR-021 and PR-023D exercise silent failures and essential gameplay through fixtures and producers, including stale attempts, capacity exhaustion versus a complete empty roster, wall occlusion, a body obstruction beyond one execution step, geometry movement after capture and the consumer's rejection of incomplete results.
- Require human visual and feel acceptance on a phone after integration under ADR-0008, with a screenshot or video of the path, arrival and first impact indicators and playtest evidence for release timing. This row delivers declarations and script metadata.
- The writer reports actual commands and results, test counts and durations where available, file inventory, added and deleted lines and outstanding issues. The controller inserts Evidence and owns GATE verification, Unity acceptance where required, reviews, reviewed SHAs and merging.

## Limits

- Use the BCL span API under Unity 6000.6.10f1 and C# 9. Unity built-ins such as physics, vector and serialization APIs are outside the engine-free Contracts assembly. Generic CLI parsing, serialization, structural validation, source parsing and file I/O require no implementation here. Use the repository's existing tools for verification and apply CONTRACTS §1 and Lessons item 3 determinism restrictions.
- Internal direct test assembly edges and quotas are zero for Tests.Core, Tests.PlayMode and Tests.Editor. Refer any newly discovered required edge to the controller for an authorized plan revision or follow-up before changing the reserved scope. Record internal edges and quotas, including newly discovered edges, in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` under the approved policy, with PR-006E as a dependency where required. Keep external references in `FoundationLayout.cs`. This reservation has zero generated outputs or fingerprint changes. For authorized reference changes, regenerate affected outputs and metadata, preserve existing GUIDs and refresh fingerprints in the same delivery.
- Architecture §1 limits are 350 lines per pure C# file, 300 per contract document and 40 per function. Apply four parameters per function, one public and at most three nonpublic top-level types per file, 12 fields per type or 20 for logic-free DTOs, five constructor dependencies, ten public methods per type, nesting depth three, cyclomatic and cognitive complexity limits of 10 and 15, and at most three implemented interfaces.
- The implementation estimate is 52 additions including metadata, zero deletions and zero test lines. The 600-changed-line PR cap counts additions and deletions across code, tests and the verified controller-rendered task spec, including Evidence. GATE verifies the spec's pinned content and exempts it from the separate 20-changed-line plan allowance. The controller calculates the rendered spec contribution. Report needs slicing if the delivery exceeds the cap.

- `Assets/_Sandspire/Runtime/Contracts/IAimTargetSnapshot.cs` | +24 -0 | budget 24
- `Assets/_Sandspire/Runtime/Contracts/IAimTargetSnapshot.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/IFrozenAimGeometry.cs` | +24 -0 | budget 24
- `Assets/_Sandspire/Runtime/Contracts/IFrozenAimGeometry.cs.meta` | +2 -0 | budget 2

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Remove the two added contract scripts with their matching metadata to restore the base inventory. Coordinate with the controller if downstream consumers have adopted the APIs. Run `python tools/ci/run_all.py` and `git diff --check` and expect exit 0. The controller verifies restored Unity compilation where applicable.
