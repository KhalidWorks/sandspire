# PR-008ABC — Unity

<!-- Controller spec SHA-256: 62c4402e61f3c514383a2451e784d556fa699524535faf6dd1a3c8c4b1a75592 -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Writer Sol 6.2. Capture the five pinned Built-in 0.2 Ascent cases before PR-008AC extracts the frame entry point and PR-007A converts to URP. Apply GDD §§4.1–4.3, 4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7, Architecture §§1, 3, 6, 9, 10.1 and 11, and ADR-0001 and `docs/CONTRACTS.md` §§1–2 and 4 for replay timing, state ownership and event order. Capture the pinned historical behavior, including release before scaled time admission, 120 Hz steps, the 12-step cap and discard, and unscaled hit-stop expiry.
- Reuse PR-008ABB's read-only Built-in audit, pinned recipe and isolated replay with the original ordered observations. Run preflight before replay setup. PR-008AC will reuse the same recipe and reference in isolation from the candidate scene and renderer.
- Provide public static `Sandspire.Editor.BuiltInTraceCapture.Capture()` for `-executeMethod` and synchronous public static `void Capture(string)` through the same capture path. Require `-tracePath` on the CLI and a destination outside the Git worktree for both entry points. Require the exact tested 40-character hexadecimal commit SHA via CLI `-traceCommit` or `SANDSPIRE_SHA`. The one-argument overload reads `SANDSPIRE_SHA`. Validate before replay or output creation and identify missing or invalid arguments. Keep Git resolution out of the Editor tool.
- Write a temporary JSON reference with deterministic ordering of cases, frames, steps, swipes and observations. Include position, velocity, simulation states, charges, logical target IDs and liveness, contact and motion response, kill and refund, and hit-stop entry, accepted swipe and exit boundaries. Record source, observed reference and exact tested commit SHAs, Unity version and revision, Windows x64 headless mode, platform, scripting backend, graphics API, screen data, physics, initial state and inputs. Keep metrics and temporary paths outside the deterministic payload. Publish only complete JSON and clean up partial output on failure.
- Add a typed replay hook to `BuiltInTraceScenario` for failure injection without private-member reflection. Preserve the original exception if restoration also fails in the test-only `CaptureWithReplayHooks` finally path. Restore scene setup and active scene, time, random, physics and other touched state, and remove owned objects and subscriptions on success and failure. Keep scenario formatting edits to those needed for the 40-line function cap.
- Exclude frame-entry extraction, comparison implementation, URP, production behavior, balance, scenes and assets beyond the listed scripts and companions, save formats, oracle and recipe changes, package and asmdef changes, generated outputs, Android builds, cloud CI and workflows. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008ABB is the direct plan dependency and supplies the scenario, recipe and preflight. Inherited PR-008ABA supplies the observed reference SHA and digests, PR-008AAD the rebuild proof, and PR-008AAA the source input lock for `9bc343cb2188ec8f12c741071185ba9054ded79b`.

## Allowed paths
- `Assets/Editor/BuiltInTraceScenario.cs`

- `Assets/Editor/BuiltInTraceCapture.cs`
- `Assets/Editor/BuiltInTraceCapture.cs.meta`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta`
- `Assets/Editor/BuiltInTraceScenario.cs`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pinned baseline | `Baseline_MatchesPinnedBuiltIn` audits the effective Built-in pipeline, Ascent, DashSettings, recipe, input lock and pinned references before replay. | First UNITY gate stage and fresh EditMode XML | Ascent, DashSettings and provenance contract |
| Complete artifact | `Capture_WritesCompleteTrace` validates required metadata and observations, the exact tested SHA, and ordered case, frame, step, swipe and event records. | EditMode XML and CLI JSON | Reference JSON contract |
| Charge spend | `ChargeSpend_ConsumesOne` verifies one charge spent on accepted release. | EditMode XML | Dash charge contract |
| Contact | `Contact_ChangesMotion` verifies the swept contact precedes its motion response. | EditMode XML | Collision and motion contract |
| Kill | `Kill_ChangesLivenessOnce` verifies the target's single alive-to-dead transition and kill observation. | EditMode XML | Logical target life and kill contract |
| Refund | `Refund_ClampsAtCap` verifies the refund reaches the cap and a subsequent attempt cannot exceed it. | EditMode XML | Charge refund contract |
| Stopped swipe | `StoppedSwipe_PreservesLegacyOrder` verifies an accepted swipe during hit-stop and the ordered stop, release, step and resume boundaries. | EditMode XML | Input and hit-stop contract |
| Repeatability | `Capture_ReplaysDeterministically` compares complete deterministic JSON from two independent isolated captures. | EditMode XML and replay artifacts | Reference determinism contract |
| Failure cleanup | `Capture_RestoresStateOnFailure` induces replay failure after mutation, checks the original diagnostic, state restoration and absence of partial output. | EditMode XML | Editor state and artifact contract |
| Entry point | `Capture_UsesExactEditorEntryPoint` resolves `Assembly-CSharp-Editor`, the exact type `Sandspire.Editor.BuiltInTraceCapture` and public static `void Capture(string)` signature. | EditMode XML and asmdef diff | Editor and test assembly contract |
| Required arguments | `Capture_RejectsMissingOrInvalidSha` verifies fail-fast SHA diagnostics and no artifact for missing and invalid values. The CLI invocation without `-tracePath` fails with a path diagnostic and no artifact. | EditMode XML and negative CLI log | Capture argument contract |
| Appearance and feel | pending human playtest | pending human playtest | Ascent presentation and control feel in PR-007A and PR-008B |

## Tests

- Writer runs `python tools/ci/run_all.py` and expects exit zero and `ALL: PASS`. Derive expected check counts from the runner's checks list and analyzer stages. Run `git diff --check`, `git diff --numstat` and `wc -l`, counting untracked additions, and verify the reserved paths, limits, Unity companions and stable GUIDs. Compare asmdefs, pinned oracle, recipe, source settings and lock against the predecessor with Git diff and raw blob digest checks. Expect no drift. Statically inspect the entry points, typed hook, failure cleanup and exact NUnit names.
- Controller runs the UNITY gate on the exact clean tested SHA using Unity 6000.6.10f1 (40e81493c67d) and pinned UTF 1.8.0 on Windows x64 headless. Set `SANDSPIRE_SHA` in the test process environment to that SHA and use fresh off-tree logs, XML and trace paths. First run the baseline-only audit with `& $exe -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode -testFilter 'Sandspire.Tests.BuiltInTraceTests.Baseline_MatchesPinnedBuiltIn' -testResults "$baselineXml" -logFile "$baselineLog"`. Require exit zero and a fresh passing named result before running capture or the full suite. Implement the fixture under that exact qualified name.
- Run `& $exe -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode -testResults "$xml" -logFile "$testLog"`. Require successful compilation, exit zero and fresh XML with individual passing results for `Baseline_MatchesPinnedBuiltIn`, `Capture_WritesCompleteTrace`, `ChargeSpend_ConsumesOne`, `Contact_ChangesMotion`, `Kill_ChangesLivenessOnce`, `Refund_ClampsAtCap`, `StoppedSwipe_PreservesLegacyOrder`, `Capture_ReplaysDeterministically`, `Capture_RestoresStateOnFailure`, `Capture_UsesExactEditorEntryPoint` and `Capture_RejectsMissingOrInvalidSha`, plus the existing suite. Use discoverable NUnit cases and require zero skips. Resolve the Editor entry point by exact assembly, fully qualified type and parameter types without adding any assembly edge. The SHA rejection test controls and restores its SHA input for both cases and always runs. Exercise simultaneous replay and cleanup failures in `Capture_RestoresStateOnFailure` to verify the original exception remains primary.
- Run `& $exe -batchmode -nographics -quit -projectPath "$project" -executeMethod Sandspire.Editor.BuiltInTraceCapture.Capture -tracePath "$trace" -traceCommit "$sha" -logFile "$captureLog"`. Both the path and exact tested SHA are mandatory. Require exit zero, a fresh complete JSON with matching provenance and tested SHA, and no tracked writes. Repeat in a separate Unity process and fresh destination and compare deterministic payloads. Repeat with a fresh log and omit `-tracePath` while supplying `-traceCommit "$sha"`. Require nonzero exit, an explicit path diagnostic and no artifact.
- Architecture §10.1 limits automation to silent failures and essential gameplay cases. Preserve existing tests and the existing `Assembly-CSharp-Editor` lookup and verify zero asmdef changes. Require later human visual acceptance for appearance and playtest acceptance for control feel, with screenshot or video for visual changes and Android evidence in the later gates.
- Report changed files, actual commands and outputs, counts, results, durations, additions and deletions, artifact paths and digests, and remaining issues. Controller records SHA-linked gate proof, inserts Evidence, and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Editor/BuiltInTraceCapture.cs` — 335 changed lines. `Assets/Tests/EditMode/BuiltInTraceTests.cs` — 345 changed lines.
- `Assets/Editor/BuiltInTraceCapture.cs.meta` — 5 changed lines. `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta` — 5 changed lines. Preserve existing GUIDs.
- `docs/tasks/PR-008ABC.md` — 100 changed lines including controller Evidence. Plan estimates are 0 code and 690 test lines, with 790 total including the spec. `Assets/Editor/BuiltInTraceScenario.cs` — up to 10 changed lines from remaining headroom for the supervisor-approved hook. Hard cap 800 changed lines across code, tests, companions and spec, counting additions and deletions. Report needs slicing if the work cannot fit.
- Architecture §1 final file caps are 350 lines per Editor tool and 400 per test file. Per function allow 40 lines and four parameters. Per file allow one public and three nonpublic top-level types. Per class allow 12 fields or 20 for logic-free DTOs, five constructor dependencies, ten public methods and three interfaces. Cap nesting at three and cyclomatic and cognitive complexity at 10 and 15.
- This slot has zero new assembly reference and generated-output quota. Under Architecture §3 and PR-006E, put internal test assembly references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. Report any newly required consumer, target and quota to the controller for plan coordination before changing the graph.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Controller reverts the capture and test scripts with their companions, the scenario hook and the spec, and coordinates with dependent PR-008AC. Retain gate evidence outside the worktree. Verify predecessor scenario, recipe, oracle, scenes, settings and asmdefs against their pins, then run `git diff --check` and `python tools/ci/run_all.py`. Require clean checks and `ALL: PASS`.
