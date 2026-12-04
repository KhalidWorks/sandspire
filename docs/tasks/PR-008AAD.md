# PR-008AAD — Unity

<!-- Controller spec SHA-256: 900bf0e57a1f655d721a509862453e6c42bc0e6ee4b876c565c048713186ee7a -->

## Scope

Foundation, `phase.contracts`, UNITY gate. Implementation writer Sol 6.2. Record the deterministic rebuild of the merged PR-008AAC Editor-only Built-in 0.2 oracle in `docs/tasks/PR-008AAB-oracle-replay.md`. Pin both the merged oracle HEAD and the original Built-in commit `9bc343cb2188ec8f12c741071185ba9054ded79b`. Review the prior row's artifacts and embed the full literal unified diff with a source location and mechanical rationale for each change.
Apply GDD §§4.1–4.5, 4.7–4.8, 14.1–14.2, 14.4, 14.9, 14.12 and 15.7, Architecture §§1, 3, 6–7, 9, 10.1 and 11, and ADR-0001 in `docs/CONTRACTS.md` §§1–2 and 4 for simulation, time, state ownership and event order. Record the original spec's contracts, the PR-008AAA input lock, the documented PR-008B relocation mapping and the PR-006E policy in `docs/ADR/ADR-test-assembly-references.md`. Preserve the pinned 0.2 behavior and constants as the replay baseline.
The reference files and their Unity companions, gameplay, assets, scenes, save formats, packages, settings, assemblies, CI, workflows, generated outputs and fingerprints are excluded from edits. PR-008AB owns capture of the five scenarios. PR-007A and PR-008B own visual and human acceptance. Android builds are outside this slot.
Use the pinned Unity and UTF versions in Tests within the boundaries in `docs/DEPENDENCIES.md`. If the allowed libraries plus Unity built-ins and the .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-008AAC supplies the merged oracle and external replay artifacts. Its dependency PR-008AAA supplies the 16-input inventory, shared validator and existing EditMode drift cases.

## Allowed paths

- `docs/tasks/PR-008AAB-oracle-replay.md`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pinned inputs | Verify all 16 path and SHA-256 pairs against the inventory and validator using raw bytes at the original SHA. The shared validator runs before object creation or state mutation. | Replay document inventory, Git and Python transcript, validator call site and `OracleInputs_RejectDrift` XML | Source lock, Ascent, DashSettings asset, GUIDs and project settings |
| Extraction and patch | `OraclePatch_ReplaysFromPinnedSource` rebuilds HeroController, HitStop, HitStopRunner and required surrounding declarations using the documented Git and Python recipe with explicit order, encoding and extraction boundaries. The readable literal patch is complete and explains each change at its original line or excerpt. | Replay document, recorded prior artifacts and applied patch digest | Oracle source provenance |
| Exact replay | Execute the recipe from the document itself with `git apply` in a temporary directory. Read the two merged reference files solely as comparison targets. Each rebuilt file matches byte-for-byte and yields exit zero and an empty diff. | Actual `OraclePatch_ReplaysFromPinnedSource` transcript outside the tree, linked to merged oracle HEAD, candidate HEAD and patch digest | Both Editor reference files |
| Input and frame order | `OracleSequence_MatchesBuiltInSource` verifies internal drag acceptance, release before frame-time admission, injection of screen dimensions, scaled and unscaled time and time scale at the original read boundaries, 120 Hz, the 12-step cap, accumulation and clearing at the cap, and hero and runner timing. | Recorded PR-008AAC source audit and patch hunk locations | Input, time and step contracts |
| Movement and combat | `OracleSequence_MatchesBuiltInSource` verifies model calls, movement, swept collision, target order, kills, capped charge refund, hit-stop and scale restoration, interpolation and reset. | Recorded source audit and existing movement cases in fresh XML | DashModel, Target and combat ordering |
| Editor boundary and cleanup | `OracleBoundary_IsEditorOnly` confirms Editor placement, isolation of hero, room, runner and targets, no live controller call and zero new test edges. Verify restoration of global state and cleanup of objects and temporary files on success and failure. | Recorded boundary audit, cleanup paths and controller compile log | Editor boundary, assembly graph and global state |
| Candidate verification | Git and Python checks and the full fast gate pass. UNITY compiles both reference files and passes input lock, EditMode, movement and build SHA cases on the clean candidate. | Actual command output, candidate HEAD, Unity log and fresh XML with cases, counts and durations | Foundation gate and build SHA contract |
| Appearance and feel in PR-007A and PR-008B | pending human playtest | pending human playtest | Built-in 0.2 appearance and feel |

## Tests

- Writer runs `git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b` and expects `commit`. Verify the recorded merged PR-008AAC HEAD and review its external artifacts. Before extraction, read binary `git show <pinned-sha>:<path>` output and compute SHA-256 with Python `hashlib`. Require exact agreement with `docs/tasks/PR-008AAA-input-lock.md` and `Assets/Editor/BuiltInOracleInputs.cs` for all 16 entries. Reject missing, extra or changed entries.
- Writer executes `OraclePatch_ReplaysFromPinnedSource` using the document's recipe and literal patch in a disposable directory. Run `git apply <patch>`, compare raw bytes with Python and run `git diff --no-index --exit-code <rebuilt-file> <merged-file>` for each of `Assets/Editor/BuiltInHeroOracle.cs` and `Assets/Editor/BuiltInHitStopOracle.cs`. Require exit zero and empty comparison output from Git for each file. Clean temporary inputs and outputs on success or failure. Retain the actual raw transcript outside the tree and record its location and SHA-256 with the recipe, patch, merged oracle HEAD and tested candidate.
- Record the results of `OracleSequence_MatchesBuiltInSource` and `OracleBoundary_IsEditorOnly` from the prior source audit and replay evidence. Follow Architecture §10.1 by exercising silent drift and essential gameplay through existing EditMode cases. Require visual acceptance of appearance and feel in PR-007A and PR-008B, with a screenshot or video for visual changes.
- Writer runs `git diff --check` and `python tools/ci/run_all.py`. Expect exit zero and `ALL: PASS` from the runner. Derive expected counts from the runner's checks list and explicit analyzer stages.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` before review on the exact clean candidate HEAD using Unity 6000.6.10f1 (40e81493c67d) and UTF 1.8.0. Require exit zero, both oracle files compiled and fresh, nonempty EditMode XML proving successful input-lock, movement and SHA cases. Record the tested HEAD, actual case names, counts, durations, command output and artifact locations.
- Record changed files, actual additions and deletions, commands and raw output, results, counts, durations, artifact paths and digests, and remaining issues for the same candidate. Preserve the complete controller spec as a SHA-256-addressed snapshot and count its actual lines including the controller's Evidence. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `docs/tasks/PR-008AAB-oracle-replay.md` has a 650-changed-line budget. Plan estimates are 650 code lines for the replay document and 0 test lines.
- `docs/tasks/PR-008AAD.md` has a fixed 20-line plan reservation and a 100-line target for the complete spec. Record the actual complete count and coordinate the reservation discrepancy with the controller. The PR cap is 800 changed lines, including additions and deletions across implementation, tests and the full task spec. Report needs slicing if the work exceeds the cap.
- Apply Architecture §1 to the replayed source. Pure logic and Editor tools have a 350-line file ceiling, MonoBehaviours and Unity adapters 250, and C# tests 400. Functions have at most 40 lines and four parameters. Each file has at most one public and three nonpublic top-level types. Each class has at most 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods and three implemented interfaces. Nesting is at most three, cyclomatic complexity 10 and cognitive complexity 15.
- The test edge quota is 0 for each test assembly. Under PR-006E and Architecture §3, record internal direct test references and per-assembly quotas, including newly discovered edges, in TestAssemblyReferenceAllowlist.cs. Keep external references in FoundationLayout.cs. If a new edge is required, report its consumer, target and requested quota to the controller for a plan revision before proceeding. Generated changes and Unity companions have a budget of 0.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the replay document and the task spec if included in the reverted change. Verify the merged oracle files, companions and lock match their pre-slot bytes and rerun `git diff --check` and `python tools/ci/run_all.py` on the rollback candidate. Retain the external evidence and coordinate with PR-008AB if it already consumes the recipe.
