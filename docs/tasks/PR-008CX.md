# PR-008CX — Unity

<!-- Controller spec SHA-256: e6fe077e76d7d113463aa3e1bafcee57b16ba4007b2c915c385fb951fc5e6508 -->

## Scope

Foundation, plan row PR-008CX, gate `phase.contracts`, writer Sol 6.2. Plan estimates are 850 changed implementation lines and 0 test lines. Apply GDD §§12.1, 14.1–14.2 and 14.9 for URP Forward, the pinned Android toolchain, separation of simulation and presentation, and build verification. Apply GDD §§15.4 and 15.6 for device acceptance and release blockers, Architecture §§1, 3, 6, 9 and 10.1, ADR-0002 for Android min SDK 26, and `docs/ADR/hosted-unity-editmode.md` for the hosted gate. The simulation, ownership, content and event contracts in `docs/CONTRACTS.md` §§1–4 remain in force.

Replace the two listed assets byte for byte with the supervisor's reviewed Android-build outputs from Unity 6000.6.10f1 (40e81493c67d). Obtain both reviewed inputs and verify them before copying. Preserve LF and Git mode 100644. Exclude editing, reformatting, manual YAML serialization, changes to metadata or GUIDs, renderer assets, scenes, saves, package inputs, project settings, code, tests, cloud CI and workflows.

Reuse the existing Android entry point `BuildScript.BuildTrustedAndroid` in `Assets/_Sandspire/Editor/BuildTools/BuildScript.cs` and the existing hosted `Find-TrackedChanges` check in `.github/workflows/unity-android.yml`. The pinned Editor owns serialization and the existing build entry point uses the built-in `UnityEditor.BuildPipeline.BuildPlayer`. No new UnityEngine or .NET BCL calls are needed. Use existing `cp` and Git commands for byte copying and repository checks, and Python 3.12 standard-library `pathlib.Path.read_bytes` and `hashlib.sha256` for file verification. CLI parsing, structural validation and source parsing require no new implementation.

## Dependencies

- PR-008CW supplies the existing hosted Android workflow used for the post-merge diagnosis.

## Allowed paths

- `Assets/Settings/AscentURP.asset`
- `Assets/Settings/AscentURPGlobalSettings.asset`

## Allowed libraries
- UE — UnityEngine

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Pipeline asset bytes | The committed LF bytes match the reviewed file and the pinned SHA-256 in Tests. Mode is 100644. | Sandbox and GATE digest, EOL and tree-mode output | `Assets/Settings/AscentURP.asset` |
| Global settings bytes | The committed LF bytes match the reviewed file and the pinned SHA-256 in Tests. Mode is 100644. | Sandbox and GATE digest, EOL and tree-mode output | `Assets/Settings/AscentURPGlobalSettings.asset` |
| Slot scope | The diff against the exact base contains two asset content modifications plus the controller-rendered task spec. | GATE exact-base diff | Meta files, GUIDs, renderer, scenes, saves, packages, code and workflow contracts |
| Pre-merge verification | The sandbox aggregate passes and ordinary hosted EditMode passes on both the exact head and the exact base. | Sandbox aggregate log and controller's SHA-bound hosted EditMode receipts, XML and Editor logs | Foundation gate and existing EditMode suite |
| Android build cleanliness | On the exact merged commit, Android diagnosis finishes with Editor exit 0 and an empty tracked-change list. | Hosted Android `diagnostic.json` and Editor log for the merged SHA | Both URP assets and the tracked tree |
| Appearance and feel on Android | pending human playtest | pending human playtest | Ascent rendering and movement feel |

## Tests

- Run the following against the reviewed inputs before copying (use their paths in the argument list), then against the workspace assets. Expect `LF` and the matching digest for each asset. Use `cp` for the copies after verification.

  ```sh
  python -c 'from pathlib import Path; from hashlib import sha256; import sys
  for name in sys.argv[1:]:
      data = Path(name).read_bytes()
      assert b"\r" not in data and data.endswith(b"\n"), name
      print(sha256(data).hexdigest(), "LF", name)' Assets/Settings/AscentURP.asset Assets/Settings/AscentURPGlobalSettings.asset
  ```

  - `AscentURP.asset` must match `cbab09cc4d312e92aa13b33d02d18a8913598e1f4f20a398becafa14438c4dad`.
  - `AscentURPGlobalSettings.asset` must match `0b27b8fd94b1bd89f9090c559f1ed952bafccaa59c4282c34d6856cc85f61ea5`.

- In the writer sandbox, run `git diff --raw` and `git diff --numstat` and check the two modified asset paths, mode 100644 on both sides and actual additions and deletions. In GATE, run `git diff --raw "$base" "$head"` and `git diff --numstat "$base" "$head"` with the exact base and head SHAs. Expect the same two modified assets plus the pinned spec. Run `git ls-tree "$head" -- Assets/Settings/AscentURP.asset Assets/Settings/AscentURPGlobalSettings.asset` and `git show "$head:Assets/Settings/AscentURP.asset"` and `git show "$head:Assets/Settings/AscentURPGlobalSettings.asset"`. Expect both tree modes to be 100644 and verify the raw blob bytes from `git show` with the same LF and digest checks.
- Run `python tools/ci/run_all.py` in the writer sandbox. Expect exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list. Any runner check-list change requires separate scope and updates and local runs of both aggregates, `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py`.
- The controller requires full ordinary hosted EditMode passes on both exact SHAs before merging, using the pinned Editor. Keep existing test discovery and essential gameplay cases active. Under Architecture §10.1, verify byte and mode drift with the checks above and the silent build rewrite failure with the existing Android diagnosis. Add zero tests and carry every named check as written under Lessons item 15.
- After merge, the controller runs the existing hosted Android workflow with purpose `diagnose` on the exact merged SHA. Expect `diagnostic.json` to identify that SHA in `source`, with `editor_exit` equal to 0 and `tracked_changes` empty. Retain the diagnostic and Editor log. Use the existing Android APK path for human acceptance of appearance and feel. Compare Ascent rendering with the baseline, including materials and lighting, and exercise basic movement and dash on a phone. Capture a screenshot or video for any observed visual change.
- The writer runs applicable sandbox checks and reports files, line counts, commands, actual results, test counts and duration where available, and remaining issues. The controller owns GATE verification, Unity acceptance, Evidence insertion, reviews, reviewed SHAs and merging. Open P0/P1 findings block merge.

## Limits

- `Assets/Settings/AscentURP.asset` | +75 -75 | budget 150
- `Assets/Settings/AscentURPGlobalSettings.asset` | +350 -350 | budget 700

These are planning estimates for the two text assets. Count actual additions and deletions, with zero line counts for binary or mode-only changes. The 1000-changed-line PR cap includes code, tests and the verified controller-rendered spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report `needs slicing` if the delivery exceeds the cap. Architecture §1 assigns no per-file size limit to these serialized settings assets. Its C# file limits and 40-line function limit have no consuming file or function in this slot.

Use the existing Unity build and serialization built-ins at the pinned Editor revision and the approved built-in tooling listed in Scope. .NET BCL is permitted under the project rules and unused here. Introduce zero dependencies, migrations, generator outputs or metadata changes. Do not hand-write generic functionality.

Internal test assembly references and quotas for this slot are zero. Internal direct test edges, including newly discovered edges, and their quotas belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. External references belong in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Both files are outside this slot. Refer any discovered edge to the controller for separate scope and quota authorization.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.
- Include Android build and device smoke evidence.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore both URP assets byte for byte from the exact pre-change base as a pair. The controller can use `git restore --source="$base" --worktree -- Assets/Settings/AscentURP.asset Assets/Settings/AscentURPGlobalSettings.asset` in the rollback checkout. Run `git diff --exit-code "$base" -- Assets/Settings/AscentURP.asset Assets/Settings/AscentURPGlobalSettings.asset` and `python tools/ci/run_all.py`. Expect no asset diff against the base and aggregate exit 0. The original Android rewrite may recur after rollback.
