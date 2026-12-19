# PR-008ACA — Unity

<!-- Controller spec SHA-256: 9bbf871e1681accd00e22bf3b2680456bc803ce21c632c2f84d5f9b4c5debb68 -->

## Scope

Foundation track (`foundation`), plan gate `phase.contracts`, UNITY gate, implementation writer Sol 6.2. Extract one frame entry in `Assembly-CSharp` for live `Update` and injected frames. Apply GDD §§4.1–4.3, 4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7, Architecture §§1, 3, 6–7, 9 and 10.1, ADR-0001 and `docs/CONTRACTS.md` §§1–2 and 4 for time, state ownership and ordering. Preserve pinned Built-in 0.2 timing from `9bc343cb2188ec8f12c741071185ba9054ded79b` and the PR-008AAD replay recipe. The legacy 12-step cap and full accumulator discard apply to this extraction. The later SimulationHost admission and remainder rules are outside this slot.

Reuse `Assets/Scripts/HeroController.cs` symbols `ReadInput`, `Swipe`, `Move`, `CheckTargets`, `UpdateVisual`, `MeasureRender`, `ResetHero` and the legacy `HitStop.Do` and `HitStopRunner` timing. In `Assets/Scripts/Core/DashModel.cs`, reuse `DashModel.TryDash`, `Tick`, `OnTargetHit` and `ResetTo` calls in the production path. Reuse `Target.Kill` and `Target.Revive` from `Assets/Scripts/Target.cs` for live effects and `Metrics.AddLatency` from `Assets/Scripts/Metrics.cs` for live latency. Use UnityEngine `Time`, `Screen` and `WaitForEndOfFrame` in the live adapter, `Physics.SphereCast`, `Physics.CheckSphere`, `Vector3.Lerp` and `Mathf.Clamp01` for existing movement and interpolation, and `GameObject`, `ScriptableObject.CreateInstance` and `Object.DestroyImmediate` for isolated EditMode fixtures where needed. Use UTF's existing NUnit `Test`, `TearDown` and `Assert` APIs and BCL `System.Reflection` with explicit binding flags and parameter types for exact fixture binding.

Keep audit, recipe, oracle, Capture, existing assets and GUIDs, scenes, save formats, balance, packages, asmdefs, generated outputs and fingerprints, project settings, CI and workflows outside the edit scope. This slot consumes historical material for source inspection. ADR-0006 and the hosted Unity EditMode ADR govern acceptance with the post-retirement active suite. Android build and device evidence belong to the later foundation gate.

## Dependencies

- PR-008AAD supplies the pinned 0.2 oracle reconstruction and timing evidence.
- PR-008ABC supplies historical capture and recorded frame and step ordering.
- PR-008ACAA supplies ADR-0006 and the active EditMode inventory after retirement.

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
| Shared input | `OrderedSwipes_AreAdmittedBeforeScaledDelta` proves ordered attempts, admission and charge consumption before scaled delta is read. Live touch and mouse release sources stay live. | `HeroFrameTests.cs` and live adapter source inspection | Swipe and charge contracts |
| Fixed-step cap | `FixedSteps_CapAtTwelveAndDiscardRemainder` proves 120 Hz, the 12-step ceiling and zero carry after the cap, including on the next frame. | `HeroFrameTests.cs` | Simulation timing and interpolation contract |
| Hit-stop | `HitStop_PreservesOrderingAndStoppedSwipes` proves a swept kill and capped refund, hit-stop entry and expiry in legacy order, and release admission during stop with isolated scale. | `HeroFrameTests.cs` and hit-stop adapter inspection | Target response, charges and time scale |
| Exit and reset | `FrameExit_AndResetAreDeterministic` proves matching step and exit observations and reset state across independent runs. | `HeroFrameTests.cs` and live frame-exit inspection | Interpolation, presentation, reset and latency contracts |
| Runtime and assembly boundary | Both drivers call the same frame entry. Keep shared observation hooks, global `HeroController` identity and the exact Input System exception. Require zero new assembly edges and preserved GUIDs and bindings. | Candidate source, static checks and base-to-head diff | Assembly-CSharp, legacy EditMode and Ascent script binding |
| Hosted suite | Full post-retirement EditMode suite passes with all four new frame cases, all eight existing DashModel cases, remaining movement coverage and the foundation bridge. | Exact-head source inventory and aggregate workflow 436444862 receipt bound to head and base | Active EditMode discovery and foundation gate |
| Appearance and feel | pending human playtest | pending human playtest | Ascent appearance, swipe, dash, slide, landing and control recovery on Android |

## Tests

- In `Assets/Tests/EditMode/HeroFrameTests.cs`, implement exactly these named NUnit cases. Use the actual shared entry and its step and exit observation hooks from the existing `Sandspire.Tests.EditMode` assembly. Resolve the exact `Assembly-CSharp` assembly, global type names and member signatures, including parameter and return types. Use self-contained state, deterministic time providers and private scale per run. Tear down fixture objects and restore any touched scene, physics or static state even on failure. Replay must isolate hero, target, room, runner, presentation and metrics side effects from live state. Use no wall-clock waits, skips or environment filters.
  - `OrderedSwipes_AreAdmittedBeforeScaledDelta` feeds ordered releases with distinguishable outcomes and observes the accepted direction and charge state at scaled delta admission.
  - `FixedSteps_CapAtTwelveAndDiscardRemainder` supplies an over-cap delta with a fractional remainder, counts twelve 1/120 s steps and verifies a follow-up delta cannot spend discarded time.
  - `HitStop_PreservesOrderingAndStoppedSwipes` verifies swept contact and response, kill before capped refund, hit-stop start at the hit, expiry at the injected deadline in legacy runner order, and swipe admission under stopped scale. Observe scale and clock reads at the input, simulation and exit boundaries.
  - `FrameExit_AndResetAreDeterministic` compares independent runs through interpolation, frame exit and below-threshold reset. Observe position and model state, accumulator and interpolation endpoints, target revival and room clear reset. Verify the legacy observation and latency scheduling order with deterministic reads.
- Inspect live sampling against the pinned 0.2 source. Check ordered touch releases and mouse fallback, screen threshold, touch timestamp and separate mouse release and accepted-swipe realtime reads, scaled delta after releases, and hit-stop's unscaled deadline and short-circuited expiry reads at the original runner update boundary. Preserve step order from model tick through movement, swept response, kill and capped refund. Preserve interpolation and presentation, scheduling latency after the first movement step, sampling render latency at `WaitForEndOfFrame`, and fall reset after scheduling. Global `Time.timeScale` reads and writes in the extracted path belong exclusively to the live adapter. Verify live metrics and effects retain their original call order.
- Run `python tools/ci/run_all.py` in the sandbox and expect exit 0 and `ALL: PASS`. Derive expected check counts from the checks list and analyzer stages. Run `git diff --check`, `git diff --check <base> <head>`, `git diff --name-status --no-renames <base> <head>` and `git diff --numstat <base> <head>`. Expect no whitespace errors, only reserved paths plus the pinned spec, and per-file totals within Limits. Inspect new `.meta` files for unique GUIDs, existing GUIDs and bindings for stability, and asmdefs and source bindings for zero new edges. Verify static line, field, function and dependency checks, including the established PR-006DB exception.
- Controller owns GATE, Unity and artifacts. Run ordinary hosted Unity EditMode workflow 436444862 from protected main on the exact eligible candidate, using the pinned Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0. Require a passing full active EditMode run including all four `HeroFrameTests`, all eight `DashModelTests`, every remaining movement test and `FoundationGateTests`. The aggregate receipt records passing count, zero failures and zero skips for exact head and base, bound to the controller attempt and run, with the independent seat receipt per the hosted ADR. Establish membership from exact-head test sources. The archived Built-in cases are outside this gate. No sealed-reference comparison applies.
- Follow Architecture §10.1 by testing silent failures and essential gameplay. Require the single ADR-0006 human acceptance after the chain through PR-008C. Compare the pre-extraction 0.2 APK and SHA-stamped post-chain ARM64 APK on Khalid's phone for Ascent appearance and movement feel. Record APK identities, the verdict and a screenshot or video for any visual change.
- Writer reports files, commands and actual output, test results, counts and durations where available, per-file additions and deletions and their totals, and remaining issues. Controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Scripts/HeroController.cs` | +70 -103 | budget 173
- `Assets/Scripts/HeroFrame.cs` | +86 -0 | budget 86
- `Assets/Scripts/HeroFrame.cs.meta` | +5 -0 | budget 5
- `Assets/Scripts/HitStopRunner.cs` | +50 -0 | budget 50
- `Assets/Scripts/HitStopRunner.cs.meta` | +5 -0 | budget 5
- `Assets/Scripts/LegacyMovementTrace.cs` | +50 -0 | budget 50
- `Assets/Scripts/LegacyMovementTrace.cs.meta` | +5 -0 | budget 5
- `Assets/Tests/EditMode/HeroFrameTests.cs` | +164 -0 | budget 164
- `Assets/Tests/EditMode/HeroFrameTests.cs.meta` | +5 -0 | budget 5

Plan estimates are 374 code and 169 test changed lines including metadata. Migrations, generated outputs and their companions have zero changes. Count additions plus deletions across code, tests and the verified controller-rendered task spec toward the 800-changed-line PR cap. The controller calculates the rendered spec contribution, including Evidence. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop and report needs slicing if the cap cannot be met.

Architecture §1 limits are 350 lines for pure logic, 250 for MonoBehaviour and Unity adapters and 400 for tests. Preserve the legacy `HeroController` exception of 265 lines and 16 fields. Cap functions at 40 lines and four parameters, files at one public and three nonpublic top-level types, and classes at 12 fields (20 for logic-free DTOs), five constructor dependencies, ten public methods and three interfaces. Nesting is at most three, cyclomatic complexity 10 and cognitive complexity 15.

Use only pinned UE and UTF through the existing Unity project and EditMode assembly, Unity built-ins and the .NET BCL under `docs/DEPENDENCIES.md` and `docs/CONTRACTS.md`. Preserve PR-006DB and ADR-0005 exactly for `Assets/Scripts/HeroController.cs`, owner `Assembly-CSharp`, global `HeroController.OnEnable()` and `HeroController.ReadInput()`, with the existing two Input System imports, `ETouch` alias target and authorized symbol use sites. Keep reflection in EditMode. Use the approved APIs and existing project code for generic work. For any needed tooling with no approved importable library, use the standard library and explicit contract checks where sufficient. If the pinned runtime or contract cannot be satisfied within these allowances, stop before editing and report a standalone `NEEDS_LIBRARY: <name or name@version> <unmet capability and consuming runtime>` line.

The new assembly edge and internal test reference quotas are zero. Under Architecture §3 and PR-006E, put internal test assembly references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. If an edge is discovered, report the consumer, target, row and proposed quota for controller plan coordination before any graph change.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Controller reverts the extraction as a unit, restoring the pre-slot `HeroController.cs` and removing the added runtime and test scripts with their companions. Verify the restored runtime, original GUIDs, assembly graph and retained source inventory against the immediate base. Run `git diff --check` and `python tools/ci/run_all.py` and expect clean checks and `ALL: PASS`. For hosted rollback acceptance, use the rollback's own exact qualified head and base and full active EditMode suite. Coordinate with downstream foundation slots that consume the shared entry.
