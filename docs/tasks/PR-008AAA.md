# PR-008AAA — Unity

<!-- Controller spec SHA-256: a2fa97b9ccc3c08d28595d0daa2e81b2e6fd5407916838cfce6f0d317b0f9294 -->

## Scope

Foundation, `phase.contracts`. Sol 6.2 implements the Editor-only input lock for the 0.2 Built-in oracle at `9bc343cb2188ec8f12c741071185ba9054ded79b`. Apply GDD §§4.2, 14.1–14.2, 14.4, 14.9, 14.12 and 15.7, Architecture §§1, 3, 6, 9, 10.1 and 11, and ADR-0001 in `docs/CONTRACTS.md` (simulation and time, state ownership). Record observed 0.2 contracts for type identity and shape, state and ownership, release and simulation order, 120 Hz stepping, collision geometry and queries, serialized bindings, physics, time, tags/layers and Editor version.
Exclude gameplay, existing assets, scenes, save formats, Unity settings, packages, assemblies, CI and workflows, generated outputs and fingerprints. Oracle extraction belongs to PR-008AAB and the atomic production move belongs to PR-008B. Android evidence is outside this Editor-only slot. Use UE and UTF 1.8.0 in their permitted roles. If those libraries, Unity built-ins and permitted .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` followed by the unmet need.

## Dependencies

- PR-007CC provides the trusted local Unity Tests entry point. PR-008B supplies the forward relocation contract, with PR-008AAA feeding PR-008AAB.

## Allowed paths

- `Assets/Editor/BuiltInOracleInputs.cs`
- `Assets/Editor/BuiltInOracleInputs.cs.meta`
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs`
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta`
- `docs/tasks/PR-008AAA-input-lock.md`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pinned inventory | `PinnedInputs_MatchGitBlobs` compares 16 distinct repository paths and SHA-256 values across raw pinned Git blobs, the lock table and validator constants. Include `Assets/Scripts/HeroController.cs`, `Assets/Scripts/Core/DashModel.cs`, `Assets/Scripts/Target.cs`, `Assets/Scripts/DashSettings.cs`, `Assets/Scenes/Ascent.unity`, `Assets/Settings/DashSettings.asset` and each of their six `.meta` companions, plus `ProjectSettings/DynamicsManager.asset`, `ProjectSettings/TimeManager.asset`, `ProjectSettings/TagManager.asset` and `ProjectSettings/ProjectVersion.txt`. | Lock document inventory and Git/Python transcript | Source contracts, Ascent, DashSettings asset, GUIDs and Unity settings |
| Validation boundary | One Editor validator has explicit original and relocated modes and validates the complete inventory before extraction, simulation or any state mutation. After extraction, HeroController comes from the pinned blob as the source of the oracle copy, all consumed dependencies stay locked, and the oracle may neither call the live controller nor regenerate hashes from candidate inputs. Each failure identifies the input and reason. | `OracleInputs_RejectDrift`, validator entry point and documented preflight contract for PR-008AAB | Reference provenance, type identity, state and execution order |
| Relocation | Reverse only the exact PR-008B path, symbol and assembly-identifier map, including `DashSettings` to `LegacyDashSettings`, scoped to the mapped source tokens and designated YAML `m_EditorClassIdentifier` fields. Cover the actual `Assembly-CSharp::` identifiers for CameraTarget, HeroController, HeroVisual, HudOverlay, Metrics, SwordTrail and Target in Ascent, and DashSettings in the settings asset, plus their exact relocated equivalents. Preserve GUIDs and all other bytes. Validate normalized bytes and contracts, rejecting missing inputs, ambiguous mappings, unauthorized paths, mixed layouts and other drift. | `OracleInputs_RejectDrift` relocation cases and lock document mapping | Ascent and DashSettings YAML, script and assembly identities, GUIDs |
| EditMode discovery | NUnit in the existing `Sandspire.Tests.EditMode` assembly resolves the specific Editor type and method signature, invokes the same validator and fails if either is absent. Zero new assembly edges. Under Architecture §3 and PR-006E policy, internal test references and quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`; external references belong in `FoundationLayout.cs`. Escalate any needed edge to the controller for a plan revision because this slot reserves zero lines for either file. | `Assets/Tests/EditMode/BuiltInOracleInputTests.cs`, fresh EditMode XML and assembly diff | Test discovery and assembly dependency contract |
| Appearance and feel in the downstream visual gates PR-007A and PR-008B | pending human playtest | pending human playtest | 0.2 appearance and feel |

## Tests

- Writer runs `git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b` and expects `commit`. Run Python with `subprocess.check_output(["git", "show", f"{sha}:{path}"])` in binary mode and `hashlib.sha256(raw).hexdigest()` for each inventory path. Require exact path and hash equality with both the table and constants, including line endings. Failure exits nonzero. Put reproducible commands and actual writer output in the lock document and keep raw logs outside the tree.
- Under Architecture §10.1, use `OracleInputs_RejectDrift` in temporary directories for accepted original, missing input, behavior drift, same-name contract drift, accepted documented relocation and rejected unauthorized relocation. Assert actionable input diagnostics before simulation in each rejection, and exercise preservation of unrelated content, ambiguous mappings and mixed layouts. Clean up fixtures on success and failure. Keep automated coverage on silent drift and essential movement contracts. Require human visual acceptance for appearance and feel in the downstream gates, with a capture if a visual change is made there.
- Writer runs `python tools/ci/run_all.py` and records actual exit zero and `ALL: PASS`, plus `git diff --check` and the path and changed-line report. Derive any expected check count from the runner's checks list. If the runner's checks change in an authorized future scope, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- Controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` before review on the exact clean candidate HEAD in Unity 6000.6.10f1 (40e81493c67d) with UTF 1.8.0. Require compilation and a fresh, nonempty EditMode XML with passing named cases, counts and durations, plus the tested SHA and artifact location. Report files, actual commands and results, additions/deletions and open issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

The required spec structure exceeds the 20-line controller reservation. The controller must reconcile that reservation before dispatch.

- Slot budgets in lines are `Assets/Editor/BuiltInOracleInputs.cs` 250, `Assets/Editor/BuiltInOracleInputs.cs.meta` 5, `Assets/Tests/EditMode/BuiltInOracleInputTests.cs` 130, `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta` 5, `docs/tasks/PR-008AAA-input-lock.md` 230 and `docs/tasks/PR-008AAA.md` 20 (controller spec reservation). Plan estimates are 0 code and 620 tests. Count additions and deletions across code, tests and task spec toward the 800-changed-line PR cap. Report needs slicing if implementation cannot fit.
- Architecture §1 ceilings are 350 lines per Editor tool or pure logic file, 250 per MonoBehaviour or Unity adapter, 400 per C# test file and 300 per contract document. Per function use at most 40 lines and four parameters. Per file allow one public and up to three nonpublic top-level types. Per class allow 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods and three implemented interfaces. Nesting at most three, cyclomatic complexity at most 10 and cognitive complexity at most 15. Apply the tighter slot budgets.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

The controller reverts the scoped additions together, including both Unity companions and the lock documentation. Recheck paths and GUIDs, rerun `python tools/ci/run_all.py` and run `pwsh -File tools/build/build.ps1 -Mode Tests` on the clean rollback head. Coordinate with the controller if a downstream oracle already depends on the validator.
