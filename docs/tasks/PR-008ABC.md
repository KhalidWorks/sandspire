# PR-008ABC — Unity

<!-- Controller spec SHA-256: 115aba7d972da2e3f297188cc0663c4c6f8e6f67c5991d9f5bb5044f32ddb2cd -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Implementation writer Sol 6.2. Complete the five-case Built-in 0.2 Ascent reference capture before frame-entry extraction or URP conversion. Apply GDD §§4.1–4.3, 4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7 for charges, swipe, collision, kill, hit-stop and acceptance. Apply Architecture §§1, 3, 6, 9 and 10.1 and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 for replay timing, state ownership and event order. Preserve legacy 0.2 timing, including release before scaled-time admission, 120 Hz steps, the 12-step cap and accumulator discard.

- Reuse PR-008ABB's `BuiltInTraceScenario.Preflight()`, pinned input recipe, isolated replay and pinned oracle observations. Audit Built-in before replay setup. Feed the five cases in recipe order and preserve observation order. The later comparator must use the same recipe and reference in isolation independent of the candidate scene and renderer.
- Expose public static `Sandspire.Editor.BuiltInTraceCapture.Capture()` for `-executeMethod` with mandatory `-tracePath`, and public static synchronous `void Capture(string)` through the same capture path. Require a valid output path outside the tracked tree, including after path resolution. The CLI must return a nonzero process exit on missing or invalid path or capture failure. Publish only complete JSON and remove staging and partial output on failure. The synchronous overload propagates failure without terminating Unity.
- Serialize ordered cases, frames, completed steps, swipes and observations, with position, velocity, movement state, charges, logical target liveness, contact and response, kill and refund, hit-stop boundaries, swipe acceptance and exit boundaries. Preserve stable identities and the original contact and response sequence. Include the pinned source and observed reference commit SHAs, exact tested SHA, Unity version and revision, Windows x64 headless mode, platform, scripting backend and graphics API, screen and physics settings, initial state and ordered inputs. Keep metrics, host timings and temporary paths outside the deterministic payload.
- Preserve scenes, assets, settings, lock, oracle, recipe, existing tests, generated outputs and GUIDs. Exclude runtime behavior and balance changes, frame extraction, URP, comparator implementation, tracked trace artifacts, save format changes, asmdef changes, Android, cloud CI and workflows. Visual acceptance, control feel and Android belong to later gates. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008ABB is the direct plan dependency. Use its preflight, input recipe and isolated scenario driver.
- Inherited pins come from the PR-008ABA observation proof, PR-008AAD historical rebuild proof and PR-008AAA input lock. The Built-in source commit is `9bc343cb2188ec8f12c741071185ba9054ded79b`.

## Allowed paths
- `Assets/Editor/BuiltInTraceScenario.cs`

- `Assets/Editor/BuiltInTraceCapture.cs`
- `Assets/Editor/BuiltInTraceCapture.cs.meta`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pinned Built-in baseline | `Baseline_MatchesPinnedBuiltIn` passes the read-only preflight against the pinned source, reference, recipe and settings before replay. | Controller UNITY preflight log and EditMode XML | Ascent, DashSettings, physics and provenance |
| Complete ordered trace | `Capture_WritesCompleteTrace` parses the JSON and checks required metadata and fields, all five ordered cases, and frame, step and observation ordering against the recipe and oracle. | EditMode XML and CLI JSON artifact | Trace format and observation contract |
| Charge spend | `ChargeSpend_ConsumesOne` observes one charge spent on accepted release. | EditMode XML | DashModel charge and input contract |
| Contact and response | `Contact_ChangesMotion` observes the swept contact before its response and the resulting change in motion. | EditMode XML | Collider identity, position and velocity |
| Kill | `Kill_ChangesLivenessOnce` observes exactly one alive-to-dead transition for the target. | EditMode XML | Logical target liveness |
| Refund ceiling | `Refund_ClampsAtCap` sees the refund reach the cap and a further refund attempt leave it there. | EditMode XML | Kill refund and charge cap |
| Swipe during hit-stop | `StoppedSwipe_PreservesLegacyOrder` observes an accepted swipe during hit-stop, legacy release and time-admission order, and stop expiry and exit. | EditMode XML | Swipe, frame order and hit-stop contract |
| Deterministic replay | `Capture_ReplaysDeterministically` compares deterministic payload bytes from two independent isolated captures using distinct paths. | EditMode XML and controller artifact digests | Trace reproducibility |
| Failure recovery | `Capture_RestoresStateOnFailure` induces failure after replay setup and verifies restored scene setup, active scene, time, random state and physics, disposal of replay objects and subscriptions, and removal of partial output. | EditMode XML | Editor state and filesystem |
| Exact Editor entry points | `Capture_UsesExactEditorEntryPoint` resolves the exact Editor assembly, type and overload signatures. CLI capture succeeds with `-tracePath` and fails without it. | EditMode XML, CLI logs and exit statuses | Editor API and command-line contract |
| Closed test graph | Writer verifies zero new assembly edges and unchanged asmdefs. | Static diff and dependency checks | Test assembly graph |
| Appearance and feel in PR-007A and PR-008B | pending human playtest | pending human playtest | Built-in appearance and control feel |

## Tests

- Writer runs `python tools/ci/run_all.py` and expects exit zero and `ALL: PASS`. Derive check counts from the runner's checks list and explicit analyzer stages. Run `git diff --check`, `git diff --numstat`, `git status --short` and `wc -l` on the reserved files. Expect a clean diff check, only reserved paths plus the spec, paired Unity companions, stable existing GUIDs and unchanged asmdefs and pins. Count untracked additions. Audit deterministic serialization, path enforcement and failure cleanup statically. If the runner's checks change in a separately authorized slot, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- With the exact clean candidate SHA, the controller runs UNITY on Windows x64 headless with Unity 6000.6.10f1 (40e81493c67d) and locked UTF 1.8.0. In the following commands, `Unity.exe` is the pinned executable, `<project>` is that checkout and XML, logs and trace paths are fresh and outside the tree.
- First run `Unity.exe -batchmode -nographics -quit -projectPath "<project>" -executeMethod Sandspire.Editor.BuiltInTraceScenario.Preflight -logFile "<audit.log>"`. Require exit zero, effective Built-in pipeline and successful pin and settings audit before running capture or EditMode.
- Run `Unity.exe -batchmode -nographics -projectPath "<project>" -runTests -testPlatform EditMode -testResults "<results.xml>" -logFile "<tests.log>"`. Require exit zero, successful compile and fresh XML showing each exact NUnit test passed without skipping, including `Baseline_MatchesPinnedBuiltIn`, `Capture_WritesCompleteTrace`, `ChargeSpend_ConsumesOne`, `Contact_ChangesMotion`, `Kill_ChangesLivenessOnce`, `Refund_ClampsAtCap`, `StoppedSwipe_PreservesLegacyOrder`, `Capture_ReplaysDeterministically`, `Capture_RestoresStateOnFailure` and `Capture_UsesExactEditorEntryPoint`. Preserve the existing suite. Resolve `Sandspire.Editor.BuiltInTraceCapture` in `Assembly-CSharp-Editor` by exact assembly and type name, and bind public static void `Capture(string)` by its exact parameter and return types. Verify the zero-argument CLI overload and unchanged asmdefs.
- Run `Unity.exe -batchmode -nographics -quit -projectPath "<project>" -executeMethod Sandspire.Editor.BuiltInTraceCapture.Capture -tracePath "<trace.json>" -logFile "<capture.log>"` twice in separate processes with distinct outputs. Expect exit zero, complete JSON and matching deterministic payloads. Repeat with `-tracePath` and its value omitted and a fresh log. Require a diagnostic, nonzero exit and no output. Verify the candidate checkout stays clean.
- Architecture §10.1 limits automated coverage to silent failures and essential gameplay. Keep NUnit discoverable and unconditional. Use an induced failure and observable assertions without fixed sleeps. Implement named tests exactly as written per lesson 15. Require human visual acceptance of appearance and feel with screenshots or video for visual changes and Android evidence in the later gates.
- Writer reports files, actual commands and results, added and deleted lines and remaining issues. Controller inserts Evidence with the exact tested SHA, toolchain, preflight and CLI logs and exit statuses, fresh XML, test counts and duration, and trace digests. Controller owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Editor/BuiltInTraceCapture.cs` — 335 changed lines, within the 350-line final Editor tool limit.
- `Assets/Tests/EditMode/BuiltInTraceTests.cs` — 345 changed lines, within the 400-line final test limit.
- `Assets/Editor/BuiltInTraceCapture.cs.meta` — 5 changed lines. `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta` — 5 changed lines. Combined companion budget 10.
- `docs/tasks/PR-008ABC.md` — 100 changed lines including controller Evidence. Plan estimate 0 code and 690 tests. Total allocation 790 under the 800 changed-line PR cap counting additions and deletions across code, tests and full spec. Report needs slicing if the work exceeds its allocation.
- Architecture §1 caps functions at 40 lines and four parameters, top-level types at one public and up to three nonpublic per file, fields at 12 per class or 20 for logic-free DTOs, constructor dependencies at five, public methods at ten, implemented interfaces and nesting at three each, and cyclomatic and cognitive complexity at 10 and 15.
- New internal test edges and generated changes have quota 0. Under Architecture §3 and PR-006E, put direct internal test assembly references and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. For any discovered need, report the consumer, target and quota to the controller for plan coordination before any graph change.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Controller reverts the capture and test files with their companions and the corresponding spec change. Keep trace and gate evidence outside the tree. Verify the pinned recipe, proof, oracle, scenes, settings and assembly graph against the predecessor. Run `git diff --check` and `python tools/ci/run_all.py` and require exit zero and `ALL: PASS`. Coordinate with dependent PR-008AC.
