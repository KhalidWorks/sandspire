# PR-008ABB — Unity

<!-- Controller spec SHA-256: ac9b89c0ca9f928ae68c2957ab71138d4773f2c75857ad7727d515c969d1f8d1 -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Implementation writer Sol 6.2. Pin a five-scenario, inputs-only recipe for the Built-in 0.2 Ascent reference and an Editor-only preflight and scenario driver for PR-008ABC. GDD §§4.1–4.3, 4.5, 4.7–4.8 cover charges, swipe, collision, kill and hit-stop. GDD §§14.1–14.2, 14.4, 14.9, 14.12 and 15.6–15.7 govern fixed stepping, presentation separation, dependencies and acceptance. Apply Architecture §§1, 3, 6, 9, 10.1 and 11 and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 for replay inputs, state ownership and event order. Use the historical 0.2 timing, including its 12-step cap and accumulator discard, for this baseline.

- Pin source commit `9bc343cb2188ec8f12c741071185ba9054ded79b`, the PR-008AAA 16-input lock, the PR-008AAD historical rebuild proof, and the observed reference SHA and source and companion SHA-256 values from the completed PR-008ABA proof. Use the tested and merged blob equivalence recorded there. Require the completed evidence before filling the pins. Keep the historical and observed digests distinct and derive provenance from raw pinned Git blobs.
- In order, record charge spend, swept contact and response, kill, refund at the charge cap with an attempt to exceed it, and a swipe during hit-stop. Record Ascent collider geometry and traversal and creation order, transforms, layers, enabled and trigger flags, stable collider and target identities, target traversal and processing order, initial logical life, radii and per-frame poses. Include the relevant physics and time settings, DashSettings tuning, swept-query and transient state inputs, hero start and spawn, initial model and hit-stop state, and reset boundaries and inputs. Pin virtual screen dimensions, ordered swipe samples with release timestamps, and per-frame scaled delta, unscaled time, scale and realtime samples at the original read boundaries. Record units and order. Exclude observed snapshots, expected outputs, tolerances and captured traces from the recipe.
- Implement an Editor-only, read-only preflight in `Sandspire.Editor.BuiltInTraceScenario` and require it before the first capture and before setting up a replay. Verify the effective Built-in pipeline, complete recipe schema and provenance, Ascent and referenced DashSettings, and pinned physics, time and layer settings. Reuse the PR-008AAA validator in original mode. Reject missing, ambiguous, malformed or drifting data with the offending input identified. Use serialized source data for inspection and close any read-only preview opened for that purpose. Complete preflight before replay objects are created or simulation state is changed.
- Use the pinned oracle and its isolated Ascent path. Construct or verify the isolated geometry and ordered target mapping against the recipe, then drive each case from recipe inputs with fresh or explicitly reset state. Keep the candidate scene, renderer, live controller and host clock out of the replay. Apply recorded target poses and input at the legacy boundaries. Preserve release processing before scaled time admission, whole 120 Hz steps and the cap and discard at 12, plus hero, hit-stop runner and end-of-frame order and unscaled stop expiry. Forward the pinned event, completed-step and contact-response observations in their original order using copied values. Preserve the original SphereCast, target processing and response path.
- Preserve and restore the loaded scene setup and active scene, time and random state, physics settings and any other touched global state on success and failure. Close owned preview scenes and remove every owned object and subscription in failure-safe cleanup. Preserve existing scenes, oracle sources and companions, proof and input lock. Exclude production behavior, balance edits, saves, project settings, packages, asmdefs, generated outputs, capture or comparison entry points, trace baselines, Android builds, cloud CI and workflow changes. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008ABA is the direct plan dependency. Its completed `docs/tasks/PR-008ABA-oracle-observation-proof.md` supplies observed reference provenance, callbacks and the isolated Ascent path.
- Inherited through PR-008ABA, PR-008AAD supplies the historical recipe in `docs/tasks/PR-008AAB-oracle-replay.md`. PR-008AAA supplies `docs/tasks/PR-008AAA-input-lock.md` and the preflight validator.

## Allowed paths

- `Assets/Editor/BuiltInTraceScenario.cs`
- `Assets/Editor/BuiltInTraceScenario.cs.meta`
- `Assets/Tests/EditMode/BuiltInTraceInputs.json`
- `Assets/Tests/EditMode/BuiltInTraceInputs.json.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Recipe and provenance | `Recipe_PinsOrderedInputs` checks the five ordered cases and input fields, input-only payload, and byte-level pins for source, lock, historical proof and observed reference. | Writer's Git and Python static transcript | Ascent, DashSettings, oracle provenance and JSON input contract |
| Read-only preflight | `Preflight_RejectsDriftBeforeReplay` checks that the driver validates Built-in, recipe, lock, scene, tuning and settings before replay and reports the offending input. | Writer's static call-path audit | Built-in pipeline, scene and settings contract |
| Legacy scenario drive | `Scenario_PreservesLegacyFrameOrder` checks recipe-fed state and ordered swipe and clock reads, legacy step cap and discard, hit-stop sequencing and forwarding of pinned observations. | Writer's static audit against the pinned oracle | DashModel, target life, charge, contact and hit-stop contracts |
| Isolation and cleanup | `Scenario_RestoresReplayState` checks isolated physics ownership and unconditional cleanup and restoration, including exceptions during setup or replay. | Writer's static ownership and cleanup audit | Loaded and active scenes, Editor globals and temporary objects |
| UNITY regression gate | `OracleInputs_RejectDrift`, `Observations_ReportCompletedStepsInOrder`, `Observations_ReportContactsAndResponsesInOrder`, `Observations_PreserveOracleBehavior` and `ObservationBoundary_IsEditorOnly` pass with the existing EditMode suite after Editor compilation. | Controller UNITY log and fresh EditMode XML | Editor assembly, input lock and observation contracts |
| Appearance and feel | pending human playtest | pending human playtest | Built-in 0.2 presentation and control feel in PR-007A and PR-008B |

## Tests

- Writer runs `git cat-file -e '9bc343cb2188ec8f12c741071185ba9054ded79b^{commit}'`, then uses `git show <sha>:<path>` and Python `hashlib.sha256` on raw blobs for `Recipe_PinsOrderedInputs`. Require both proof stages to resolve at their own SHAs, every pin to match, and protected scene, settings, lock and oracle bytes to match their respective pins. Run `python -m json.tool Assets/Tests/EditMode/BuiltInTraceInputs.json` for syntax, and an inline Python check outside tracked files for required fields, ordering, complete input coverage and absence of output fields. Expect exit zero and no discrepancies.
- Record `Preflight_RejectsDriftBeforeReplay`, `Scenario_PreservesLegacyFrameOrder` and `Scenario_RestoresReplayState` as named static checks in the writer transcript. Inspect validation and failure paths, input consumption and observation order, scene ownership and cleanup against the pinned sources. Expect no mutable setup ahead of preflight, no unrecorded clock or renderer inputs, and cleanup on every exit. These checks inspect source without executing replay.
- Run `git diff --check`, `git diff --numstat` and `wc -l` on the new files and spec. Include untracked additions in churn accounting and verify exactly the reserved implementation paths plus the controller spec and stable existing GUIDs. Run `python tools/ci/run_all.py` and expect exit zero and `ALL: PASS`. Derive expected check counts from the runner's checks list and explicit analyzer stages.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` at the exact clean candidate SHA on Windows x64 headless with Unity 6000.6.10f1 (40e81493c67d) and locked UTF 1.8.0. Require exit zero, successful Editor compilation and fresh nonempty EditMode XML with all existing tests passing, including `OracleInputs_RejectDrift`, `Observations_ReportCompletedStepsInOrder`, `Observations_ReportContactsAndResponsesInOrder`, `Observations_PreserveOracleBehavior` and `ObservationBoundary_IsEditorOnly`, without skips.
- Architecture §10.1 targets silent provenance, timing, collision and cleanup failures and the five essential gameplay cases. Preserve existing tests. PR-008ABC owns the new NUnit `Baseline_MatchesPinnedBuiltIn` and capture and replay tests, including determinism and restoration on induced failure. This slot uses static writer verification and the existing UNITY suite. Require human visual acceptance for appearance and feel in PR-007A and PR-008B, with screenshot or video for visual changes.
- Deliver changed files, actual commands and outputs, test counts, results and durations when run, added and deleted lines, artifact digests and remaining issues. The controller inserts Evidence after spec preparation and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/Editor/BuiltInTraceScenario.cs` — 345 changed lines and 345 final lines within the 350-line Editor ceiling. `Assets/Tests/EditMode/BuiltInTraceInputs.json` — 215 changed lines for the scenario input recipe.
- `Assets/Editor/BuiltInTraceScenario.cs.meta` — 5 changed lines. `Assets/Tests/EditMode/BuiltInTraceInputs.json.meta` — 5 changed lines. Combined companion budget 10. Generated outputs and fingerprint updates have a budget of 0 for this slot.
- `docs/tasks/PR-008ABB.md` — 20 lines reserved in the plan. Reconcile the full spec and later Evidence with the controller under Architecture §9. Plan estimates are 0 code and 570 test lines. The PR cap is 800 changed lines, additions plus deletions across code, tests and the full task spec including Evidence. Report needs slicing if the work exceeds the cap.
- Architecture §1 sets a maximum of 40 lines and four parameters per function, one public and three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs, five constructor dependencies, ten public methods, three implemented interfaces, three nesting levels and cyclomatic and cognitive complexity of 10 and 15.
- New test reference quota 0. Under Architecture §3 and PR-006E, put direct internal test assembly references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. Report any needed consumer, target and quota to the controller for plan coordination before changing the graph.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the scenario tool and recipe with their companions, and the spec if included in the reverted change. Verify scenes, settings, locks, proof and observed oracle blobs against the pre-slot pins. Run `git diff --check` and `python tools/ci/run_all.py` and require a clean diff check and `ALL: PASS`. Coordinate rollback with dependent PR-008ABC and retain evidence artifacts outside the tree.
