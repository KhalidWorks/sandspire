# PR-008AAA Built-in oracle input lock

The 0.2 Built-in reference is commit `9bc343cb2188ec8f12c741071185ba9054ded79b`.
These observations establish the replay baseline for GDD §§4.2, 14.1–14.2, 14.4, 14.9, 14.12 and 15.7.
Architecture §§1, 3, 6, 9, 10.1 and 11 and ADR-0001 in `docs/CONTRACTS.md` govern the Editor boundary and tests.

## Pinned inventory

| Repository path | SHA-256 of raw Git blob |
| --- | --- |
| `Assets/Scripts/HeroController.cs` | `048fbc060509a0923d880eea486d5a943f70fbc1a41a33bd11f750938476e49a` |
| `Assets/Scripts/HeroController.cs.meta` | `d3476a6bbd5d038ecdc5ed107be64bca13197c1c3a9b24bf05396367ca5be82c` |
| `Assets/Scripts/Core/DashModel.cs` | `8613cd9800e7d76b4307047187683c92941d51a1507d82e3f37adaca0ae94d0e` |
| `Assets/Scripts/Core/DashModel.cs.meta` | `ac3f3c6c75c7ec104134a5d92e4afe597ac15fb6d42940bb94340c08503d11a1` |
| `Assets/Scripts/Target.cs` | `f8958da6be54b00de036ae16a5026ab8cfa42bada57cad4674d94fcc93e2a0b0` |
| `Assets/Scripts/Target.cs.meta` | `990c470baaa66218ea3c2959d08dbc8a36d680d90b7f0c2720ecea9fba34bd8e` |
| `Assets/Scripts/DashSettings.cs` | `ddabc5e9cea36c8e8c2817ee9ada4e309e0373ccd364fcd40df010191a1ff6fe` |
| `Assets/Scripts/DashSettings.cs.meta` | `ab485841825f16d7f0b334dd0686b7549fe849adc39697da45bf44cd926ac358` |
| `Assets/Scenes/Ascent.unity` | `752beeb260d14e8eb34b19dae9b6d1f2845b7937d7bfcc2cffbe5f9ac69dc3bc` |
| `Assets/Scenes/Ascent.unity.meta` | `19549af40dfd7c8426f79ab8e7d043211a39563e734b6a5e489fdc1f0d18c850` |
| `Assets/Settings/DashSettings.asset` | `cc8c94eb60f0abbfb76ea0f410bc114dcbd40d3180a9a8bfd2ef729d62052619` |
| `Assets/Settings/DashSettings.asset.meta` | `d5fb1111a4be7a13937f120d568586523eaf7fc2d1da7b3cb6294b0692862d84` |
| `ProjectSettings/DynamicsManager.asset` | `785919ec02924b9125bd572087d9e3ceb1844b1cceb3ff6144c1c1f56cd79047` |
| `ProjectSettings/TimeManager.asset` | `3396f52fdc16d445024e01d7a2d99db6f0a37569d1d73c0302e9ffb857d90287` |
| `ProjectSettings/TagManager.asset` | `996628fdc904025b83606bbfbda4fe08c0bbe916475146110e77cdc2f22c2013` |
| `ProjectSettings/ProjectVersion.txt` | `506de9a75cce597f4b897deace2de3e4a1958bc71b788bec3630d82620d996c3` |

## Preflight for PR-008AAB

Call `Sandspire.Editor.BuiltInOracleInputs.Validate(string projectRoot, bool relocated)` before extraction,
simulation, loading the scene for replay, creating objects or changing state. Pass the repository root.
Use `relocated: false` on 0.2 layout and `relocated: true` for the PR-008B layout. Validation throws
`InvalidDataException` with the failing path and reason. Successful return certifies all 16 files.
Use a checkout containing the pinned line endings. Preserve the validated input snapshot through consumption.

Extract the oracle copy of HeroController, HitStop and HitStopRunner from the pinned HeroController Git blob.
Keep the copy Editor-only and bind it to the locked dependencies. Any additional consumed input must have
pinned provenance and a drift check before use. The oracle must never call the live HeroController,
learn hashes from a candidate or refresh the pinned hashes during validation.

## PR-008B reverse mapping

All four destinations below are relative to `Assets/_Sandspire/Runtime/Gameplay.Unity/Legacy/`.
Apply the path pairs to the scripts and their `.meta` companions. The remaining eight paths stay in place.

| Original script | Destination |
| --- | --- |
| `Assets/Scripts/HeroController.cs` | `HeroController.cs` |
| `Assets/Scripts/Core/DashModel.cs` | `DashModel.cs` |
| `Assets/Scripts/Target.cs` | `Target.cs` |
| `Assets/Scripts/DashSettings.cs` | `LegacyDashSettings.cs` |

Reverse `LegacyDashSettings` in the HeroController `settings` field type and in the settings class declaration.
Keep the global namespace of these types and the `Sandspire.Core` namespace of DashModel and its companions.
Each YAML pair applies to the complete scalar on the exact `m_EditorClassIdentifier` field line.

| File | Original identifier | Relocated identifier | Count |
| --- | --- | --- | --- |
| Ascent | `Assembly-CSharp::CameraTarget` | `Sandspire.Gameplay.Unity::CameraTarget` | 1 |
| Ascent | `Assembly-CSharp::HeroController` | `Sandspire.Gameplay.Unity::HeroController` | 1 |
| Ascent | `Assembly-CSharp::HeroVisual` | `Sandspire.Gameplay.Unity::HeroVisual` | 1 |
| Ascent | `Assembly-CSharp::HudOverlay` | `Sandspire.Gameplay.Unity::HudOverlay` | 1 |
| Ascent | `Assembly-CSharp::Metrics` | `Sandspire.Gameplay.Unity::Metrics` | 1 |
| Ascent | `Assembly-CSharp::SwordTrail` | `Sandspire.Gameplay.Unity::SwordTrail` | 1 |
| Ascent | `Assembly-CSharp::Target` | `Sandspire.Gameplay.Unity::Target` | 3 |
| DashSettings asset | `Assembly-CSharp::DashSettings` | `Sandspire.Gameplay.Unity::LegacyDashSettings` | 1 |

The inverse applies in memory. It preserves GUIDs, unmodified content and line endings. Exact blob hashes
after normalization also enforce the serialized and source contracts. A duplicate original/relocated path
is ambiguous. An input appearing only at the other layout's path is a layout error. An unauthorized move
leaves a required path missing. File names and identifiers outside this map receive no aliases.

## Observed 0.2 contracts

- Global `HeroController : MonoBehaviour` owns the accumulator, simulation poses, swipe and latency
  tracking, position updates, facing and spawn/reset. Its serialized fields are `DashSettings settings`,
  `HeroVisual visual` and `Vector3 spawnPoint`. Awake creates the model using asset tuning or defaults,
  resolves the zero spawn sentinel from the transform, and initializes both simulation poses.
- `Sandspire.Core.DashModel` is a plain C# class holding tuning, charges, `HeroState`, velocity, dash
  and slash timers, and dash count. `DashTuning` is serializable. The states are Grounded, Air and Dash.
  The model accepts a nonzero direction above its squared threshold with a charge, including mid-dash
  and mid-slash. Unlimited mode skips charge consumption. Kill refunds one up to the cap of two,
  landing restores the cap, and 0.2 has no timed recharge.
- Global `DashSettings : ScriptableObject` carries the tuning and hero/camera values.
  The asset has speed 26, duration 0.2, carry 0.25, gravity 35, max fall 20, slash time 0.22,
  swipe threshold 0.04 of the shorter screen edge, radius 0.45, height 1.8 and extra hit reach 0.35.
  Global `Target : MonoBehaviour` owns `Alive`, collider-independent target radius, enabled-target
  registry and bobbing transform. It supplies synchronous Kill and Revive plus presentation effects.
- Read input first. Process ended touches from their own start point and mouse release only without
  a touchscreen. A valid release calls TryDash immediately, before adding scaled frame delta.
  Each 1/120 s step captures the old position, ticks the model, moves, checks targets, captures the new
  position and spends accumulator time. After 12 steps the remainder is discarded. Render uses
  clamped interpolation, then visual updates and end-of-frame latency sampling. Y below −8 resets.
- Tick decrements slash and dash timers, applies carry at dash expiry and gravity in Air. Move casts
  the body sphere at height/2 above the hero, with 0.02 skin, all layers and ignored triggers.
  It permits three slide iterations and projects normals onto the XY plane. Ground requires
  normal Y > 0.6 and velocity Y ≤ 0.01. An additional downward cast at 0.95× radius verifies
  grounded support over height/2 minus radius plus 0.12. Z is forced to zero, and a 0.8× sphere
  overlap checks penetration for metrics. Ascent uses BoxColliders for solid geometry.
- Airborne target checks walk the enabled-target list backward, compare the squared distance to
  the swept body-center segment against summed radii plus reach, kill synchronously, refund and
  start the slash timer, then issue effects and hit-stop. A full clear sets global RoomState.Cleared.
  Reset restores position, poses, accumulator, model charges/timers, targets and clear state.
- Global HitStop lazily creates its runner. The asset requests 0.07 unscaled seconds at scale 0.05.
  A request replaces the runner deadline and scale. Its Update returns the scale to 1 when due.
  The current frame accepts scaled delta once and uses unscaled/realtime readings for hit-stop
  deadlines and release/render latency respectively.
- Ascent's Hero binds its script GUID `3a78f739f1818db41b524bc33443c795`, the DashSettings asset GUID
  `2b3f9dfacfa6b0442affc886d24d6978` with fileID 11400000, and the visual with fileID 1113462002.
  The transform and serialized spawn start at zero. Three Targets bind radius 0.6, body and burst fields.
  The settings asset binds script GUID `7f7eabc049db8dc4d9b200ad69fea412`.
- Physics manager v24 uses gravity (0, −9.81, 0), solver iterations 6/1, global trigger queries on,
  backface queries off, automatic transform sync off, simulation mode 0 and broadphase type 2.
  Its complete collision matrix is pinned. Movement's own casts explicitly ignore triggers.
- Time manager v2 uses fixed timestep 2822399 / 141120000 seconds (about 0.02 s), max timestep
  0.33333334 s, scale 1 and max particle timestep 0.03 s. The Hero loop owns its 120 Hz step.
- TagManager has no custom tags. Layer slots 0, 1, 2, 4 and 5 are Default, TransparentFX, Ignore Raycast,
  Water and UI respectively. Sorting and rendering layers contain Default. Ascent Hero is Untagged
  on layer 0. Editor version is Unity 6000.6.10f1 (40e81493c67d). UTF resolves to 1.8.0.

## Writer checks

Run from the repository root.

```sh
git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b
python - <<'PY'
import hashlib
from pathlib import Path
import re
import subprocess

sha = "9bc343cb2188ec8f12c741071185ba9054ded79b"
assets = ("Assets/Scripts/HeroController.cs", "Assets/Scripts/Core/DashModel.cs",
          "Assets/Scripts/Target.cs", "Assets/Scripts/DashSettings.cs",
          "Assets/Scenes/Ascent.unity", "Assets/Settings/DashSettings.asset")
paths = [p for asset in assets for p in (asset, asset + ".meta")]
paths += ["ProjectSettings/" + name for name in
          ("DynamicsManager.asset", "TimeManager.asset", "TagManager.asset", "ProjectVersion.txt")]
table = Path("docs/tasks/PR-008AAA-input-lock.md").read_text()
code = Path("Assets/Editor/BuiltInOracleInputs.cs").read_text()
rows = re.findall(r"^\| `([^\x60]+)` \| `([a-f0-9]{64})` \|$", table, re.M)
constants = re.findall(r'\("([^"]+)",\s*"([a-f0-9]{64})"\)', code)
actual = []
for path in paths:
    raw = subprocess.check_output(["git", "show", f"{sha}:{path}"])
    actual.append((path, hashlib.sha256(raw).hexdigest()))
if len(set(paths)) != 16 or actual != rows or actual != constants:
    raise SystemExit("PinnedInputs_MatchGitBlobs: inventory or SHA-256 mismatch")
print("PinnedInputs_MatchGitBlobs: PASS (16 distinct raw Git blobs, table and constants)")
PY
```

```text
commit
PinnedInputs_MatchGitBlobs: PASS (16 distinct raw Git blobs, table and constants)
```

`python tools/ci/run_all.py` exited 0. The runner lists 12 checks and also runs the analyzer
self-tests and analyzer. Its final output was `Analyzer: PASS (0 violations)` and `ALL: PASS`.
The locked restore used cached dependencies and emitted NU1900 because the NuGet advisory service was unreachable.
The raw runner log is `/tmp/PR-008AAA-run-all.log`.

`git diff --check` passed. The writer also checked each new file with
`git diff --no-index --check /dev/null <path>` to include untracked additions.
`git diff --name-only -- '*.asmdef' '*.asmref'` returned no paths.

The local .NET probe ran all 12 `OracleInputs_RejectDrift` cases using the staged NUnit DLL and
a shim for `Application.dataPath`. It passed in 123.3 ms. The raw transcript is
`/tmp/PR-008AAA-probe.log`. The probe exercises validator behavior and the exact reflection signature.
Unity compilation and EditMode discovery require the controller's Unity run.

## Change report and remaining evidence

| Added file | Added lines | Deleted lines |
| --- | ---: | ---: |
| `Assets/Editor/BuiltInOracleInputs.cs` | 168 | 0 |
| `Assets/Editor/BuiltInOracleInputs.cs.meta` | 2 | 0 |
| `Assets/Tests/EditMode/BuiltInOracleInputTests.cs` | 130 | 0 |
| `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta` | 2 | 0 |
| `docs/tasks/PR-008AAA-input-lock.md` | 187 | 0 |

Unity and PowerShell are unavailable in the writer environment. The controller runs
`pwsh -File tools/build/build.ps1 -Mode Tests` on the clean candidate HEAD and supplies fresh
EditMode XML, tested SHA, cases, counts and durations and artifact location. The spec reservation
reconciliation remains controller-owned. Human appearance and feel acceptance remains pending for
PR-007A and PR-008B.
