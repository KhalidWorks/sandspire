# Built-in 0.2 oracle replay (PR-008AAD)

Built-in source is `9bc343cb2188ec8f12c741071185ba9054ded79b`. The merged PR-008AAC oracle is `ae89b07a10788d59454ecded8a4070501287006d`.
The recipe checks the 16 raw blobs below against both the PR-008AAA inventory and the merged validator. At runtime `RunAscent` calls `BuiltInOracleInputs.Validate(root, relocated)` at Hero line 64 before opening Ascent or allocating replay state.

| Original path | Raw SHA-256 |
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

The PR-008B reverse map in [the input lock](PR-008AAA-input-lock.md#pr-008b-reverse-mapping) moves the four scripts and their companions back from `Runtime/Gameplay.Unity/Legacy`, restores `DashSettings` in two declarations and reverses the enumerated Ascent and settings asset class IDs in memory. All other bytes and GUIDs stay pinned.

## OraclePatch_ReplaysFromPinnedSource

Run from the repo root. Save the raw transcript outside the tree. The recipe extracts UTF-8 with LF, preserves line order and adds four spaces to nonblank type lines inside the Editor namespace. Hero receives original lines 1–8 then 9–240 (including RoomState). Hit-stop receives lines 242–265. Line 241 is the separator.

```sh
git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b
python -u - <<'PY'
from hashlib import sha256
from pathlib import Path
import re
import subprocess as sp
from tempfile import TemporaryDirectory

source = "9bc343cb2188ec8f12c741071185ba9054ded79b"
merged = "ae89b07a10788d59454ecded8a4070501287006d"
candidate = sp.check_output(["git", "rev-parse", "HEAD"], text=True).strip()
def blob(sha, path):
    return sp.check_output(["git", "show", f"{sha}:{path}"])

doc = Path("docs/tasks/PR-008AAB-oracle-replay.md").read_bytes()
row = rb"^\| `([^`]+)` \| `([a-f0-9]{64})` \|$"
pairs = re.findall(row, doc, re.M)
lock = blob(merged, "docs/tasks/PR-008AAA-input-lock.md").split(b"## Preflight", 1)[0]
validator = blob(merged, "Assets/Editor/BuiltInOracleInputs.cs")
assert len(pairs) == len(dict(pairs)) == 16
assert pairs == re.findall(row, lock, re.M) == re.findall(rb'\("([^"]+)",\s*"([a-f0-9]{64})"\)', validator)
inputs = {p.decode(): blob(source, p.decode()) for p, _ in pairs}
for path, digest in pairs:
    assert sha256(inputs[path.decode()]).hexdigest().encode() == digest, path
    print(digest.decode(), path.decode())
print("PinnedInputs_MatchGitBlobs: PASS (16)")
lines = inputs["Assets/Scripts/HeroController.cs"].decode("utf-8").splitlines(keepends=True)
assert len(lines) == 265 and all(line.endswith("\n") and "\r" not in line for line in lines)
def wrap(usings, types):
    body = "".join("    " + line if line != "\n" else line for line in types)
    return (usings + "namespace Sandspire.Editor\n{\n" + body + "}\n").encode("utf-8")

patch = doc.split(b"```diff\n", 1)[1].split(b"```\n", 1)[0]
print(f"source={source} merged={merged} checkout_HEAD={candidate} patch_sha256={sha256(patch).hexdigest()}")
with TemporaryDirectory(prefix="PR-008AAD-") as tmp:
    root = Path(tmp)
    paths = [f"Assets/Editor/{name}" for name in ("BuiltInHeroOracle.cs", "BuiltInHitStopOracle.cs")]
    bases = (wrap("".join(lines[:8]), lines[8:240]), wrap("", lines[241:265]))
    for path, base in zip(paths, bases):
        (root / path).parent.mkdir(parents=True, exist_ok=True)
        (root / path).write_bytes(base)
    (root / "oracle.diff").write_bytes(patch)
    print("git apply --unidiff-zero oracle.diff", flush=True)
    sp.run(["git", "apply", "--unidiff-zero", "oracle.diff"], cwd=root, check=True)
    for path in paths:
        expected = root / (Path(path).name + ".merged")
        expected.write_bytes(blob(merged, path))
        assert (root / path).read_bytes() == expected.read_bytes(), path
        cmd = ["git", "diff", "--no-index", "--exit-code", path, expected.name]
        result = sp.run(cmd, cwd=root, capture_output=True)
        print(f"{' '.join(cmd)}: exit={result.returncode}, stdout={result.stdout!r}, stderr={result.stderr!r}")
        assert result.returncode == 0 and not result.stdout and not result.stderr
assert not root.exists()
print("OraclePatch_ReplaysFromPinnedSource: PASS (2 files, temporary directory removed)")
PY
```

## Literal patch

The patch uses zero context to fit the replay budget. Original line numbers in the audit refer to the pinned C# blob.

```diff
--- a/Assets/Editor/BuiltInHeroOracle.cs
+++ b/Assets/Editor/BuiltInHeroOracle.cs
@@ -1 +1 @@
-using System.Collections;
+using System;
@@ -2,0 +3 @@
+using System.IO;
@@ -3,0 +5,2 @@
+using UnityEditor;
+using UnityEditor.SceneManagement;
@@ -5,4 +8 @@
-using UnityEngine.InputSystem;
-using UnityEngine.InputSystem.EnhancedTouch;
-using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
-
+using UnityEngine.SceneManagement;
@@ -11,2 +11,2 @@
-    /// <summary>Reads swipes, drives the DashModel, moves the hero with sphere casts, and hits targets.</summary>
-    public class HeroController : MonoBehaviour
+    /// <summary>Manually driven Built-in 0.2 hero for the pinned Ascent scene.</summary>
+    public sealed class BuiltInHeroOracle
@@ -14,6 +14,6 @@
-        public DashSettings settings;
-        public HeroVisual visual;
-        public Vector3 spawnPoint;
-
-        public DashModel Model { get; private set; }
-        public static HeroController Instance { get; private set; }
+        public struct Drag
+        {
+            public Vector2 Start, End;
+            public bool Ended;
+            public double ReleaseTime;
+        }
@@ -21,5 +21,5 @@
-        // fixed-step simulation with render interpolation
-        const float Step = 1f / 120f;
-        const int MaxStepsPerFrame = 12;
-        float accumulator;
-        Vector3 simPrev, simCur;
+        public struct MouseSample
+        {
+            public bool Present, TouchscreenPresent, Pressed, Released;
+            public Func<Vector2> Position;
+        }
@@ -27,3 +27,8 @@
-        // latency: finger release -> sim reacts -> frame with first movement ends
-        double pendingRelease = -1, pendingSimMs = -1;
-        bool awaitingStep, measureThisFrame;
+        public struct Frame
+        {
+            public Func<Vector2Int> ScreenSize;
+            public IReadOnlyList<Drag> Touches;
+            public MouseSample Mouse;
+            public Func<float> ScaledDelta, UnscaledTime;
+            public Func<double> Realtime;
+        }
@@ -31,5 +36,11 @@
-        Vector2 mouseStart;
-        bool mouseDown;
-        int facing = 1;
-        const float Skin = 0.02f;
-        float BodyCenter => settings.heroHeight * 0.5f;
+        public enum Event { Swipe, TooShort, Dash, Rejected, Land, Penetration, Kill, Hit, Clear, Reset }
+        public event Action<Event, int, Vector2> Observed;
+        public event Action<float, float> Latency;
+        public event Action<Vector3> Interpolated;
+        private const float Step = 1f / 120f;
+        private const int MaxStepsPerFrame = 12;
+        private const float Skin = 0.02f;
+        private readonly Ascent _room;
+        private readonly InputState _input = new();
+        private float _accumulator;
+        private Vector3 _simPrev, _simCur;
@@ -37 +48,6 @@
-        void Awake()
+        public DashModel Model { get; }
+        public BuiltInHitStopOracle HitStop { get; } = new();
+        public Vector3 Position { get; private set; }
+        public bool Cleared { get; private set; }
+        private float BodyCenter => _room.HeroHeight * 0.5f;
+        private BuiltInHeroOracle(Ascent room)
@@ -39,4 +55,3 @@
-            Instance = this;
-            Model = new DashModel(settings ? settings.tuning : new DashTuning());
-            if (spawnPoint == Vector3.zero) spawnPoint = transform.position;
-            simPrev = simCur = transform.position;
+            _room = room;
+            Model = new DashModel(room.Tuning);
+            _simPrev = _simCur = Position = room.Start;
@@ -45 +60,27 @@
-        void OnEnable() { EnhancedTouchSupport.Enable(); }
+        /// <summary>Replay synchronously in EditMode. The isolated physics scene lives for the callback.</summary>
+        public static void RunAscent(bool relocated, Action<BuiltInHeroOracle> replay)
+        {
+            string root = Path.GetDirectoryName(Application.dataPath);
+            BuiltInOracleInputs.Validate(root, relocated);
+            if (EditorApplication.isPlayingOrWillChangePlaymode)
+                throw new InvalidOperationException("The Built-in oracle runs in EditMode.");
+            Scene active = SceneManager.GetActiveScene();
+            Scene source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Ascent.unity");
+            try
+            {
+                Scene room = SceneManager.CreateScene("Built-in 0.2 Oracle",
+                    new CreateSceneParameters(LocalPhysicsMode.Physics3D));
+                try
+                {
+                    if (!SceneManager.SetActiveScene(room))
+                        throw new InvalidOperationException("Cannot activate the oracle room.");
+                    replay(new BuiltInHeroOracle(new Ascent(source, room)));
+                }
+                finally
+                {
+                    if (SceneManager.GetActiveScene() != active) SceneManager.SetActiveScene(active);
+                    EditorSceneManager.CloseScene(room, true);
+                }
+            }
+            finally { EditorSceneManager.ClosePreviewScene(source); }
+        }
@@ -49,3 +90,2 @@
-            transform.position = spawnPoint;
-            simPrev = simCur = spawnPoint;
-            accumulator = 0;
+            _simPrev = _simCur = Position = _room.Spawn;
+            _accumulator = 0;
@@ -53,4 +93,3 @@
-            Metrics.I?.OnReset();
-            foreach (var t in Target.All) t.Revive();
-            visual?.Play(HeroVisual.Pose.Idle);
-            RoomState.Cleared = false;
+            Observe(Event.Reset);
+            foreach (var t in _room.Targets) t.Revive();
+            Cleared = false;
@@ -59 +98 @@
-        void Update()
+        public void Update(Frame frame)
@@ -61,3 +100,2 @@
-            ReadInput();
-            // Fixed 120 Hz simulation: same result on 60, 90 or 120 Hz phones; slow frames can't skip targets.
-            accumulator += Time.deltaTime;
+            ReadInput(frame);
+            _accumulator += frame.ScaledDelta();
@@ -65 +103 @@
-            while (accumulator >= Step && n < MaxStepsPerFrame)
+            while (_accumulator >= Step && n < MaxStepsPerFrame)
@@ -67 +105 @@
-                simPrev = transform.position;
+                _simPrev = Position;
@@ -70,3 +108,3 @@
-                CheckTargets(simPrev);
-                simCur = transform.position;
-                accumulator -= Step;
+                CheckTargets(_simPrev, frame.UnscaledTime);
+                _simCur = Position;
+                _accumulator -= Step;
@@ -74 +112 @@
-                if (awaitingStep) { awaitingStep = false; measureThisFrame = true; }
+                if (_input.AwaitingStep) { _input.AwaitingStep = false; _input.MeasureThisFrame = true; }
@@ -76,7 +114,8 @@
-            if (n == MaxStepsPerFrame) accumulator = 0f;
-            // draw the body between the last two sim states
-            if (visual != null)
-                visual.transform.position = Vector3.Lerp(simPrev, simCur, Mathf.Clamp01(accumulator / Step));
-            UpdateVisual();
-            if (measureThisFrame) { measureThisFrame = false; StartCoroutine(MeasureRender()); }
-            if (transform.position.y < -8f) ResetHero();
+            if (n == MaxStepsPerFrame) _accumulator = 0f;
+            Interpolated?.Invoke(Vector3.Lerp(_simPrev, _simCur, Mathf.Clamp01(_accumulator / Step)));
+            if (_input.MeasureThisFrame)
+            {
+                _input.MeasureThisFrame = false;
+                _input.RenderSamples.Add((_input.PendingRelease, _input.PendingSimMs));
+            }
+            if (Position.y < -8f) ResetHero();
@@ -85,2 +124 @@
-        // ---------------- input ----------------
-        void ReadInput()
+        public void EndFrame(Func<double> realtime)
@@ -88,2 +126 @@
-            float minSwipe = Model.T.minSwipe * Mathf.Min(Screen.width, Screen.height);
-            foreach (var t in ETouch.activeTouches)
+            foreach (var sample in _input.RenderSamples)
@@ -91,4 +128,3 @@
-                // Use the touch's own start position so a quick flick that begins and ends
-                // inside one frame is still read as a swipe.
-                if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended)
-                    Swipe(t.screenPosition - t.startScreenPosition, minSwipe, t.time);
+                if (sample.Release < 0) continue;
+                double renderMs = (realtime() - sample.Release) * 1000.0;
+                Latency?.Invoke((float)sample.SimMs, (float)renderMs);
@@ -95,0 +132,2 @@
+            _input.RenderSamples.Clear();
+        }
@@ -97,2 +135,15 @@
-            var mouse = Mouse.current;
-            if (mouse != null && Touchscreen.current == null)
+        public bool TargetAlive(int index) => _room.Targets[index].Alive;
+
+        // Feed recorded bobbing positions before the corresponding hero update.
+        public void SetTargetPosition(int index, Vector3 position) => _room.Targets[index].Position = position;
+        private void ReadInput(Frame frame)
+        {
+            Vector2Int screen = frame.ScreenSize();
+            float minSwipe = Model.T.minSwipe * Mathf.Min(screen.x, screen.y);
+            foreach (var t in frame.Touches)
+                if (t.Ended) Swipe(t.End - t.Start, minSwipe, t.ReleaseTime, frame.Realtime);
+
+            var mouse = frame.Mouse;
+            if (!mouse.Present || mouse.TouchscreenPresent) return;
+            if (mouse.Pressed) { _input.MouseDown = true; _input.MouseStart = mouse.Position(); }
+            if (_input.MouseDown && mouse.Released)
@@ -100,6 +151,2 @@
-                if (mouse.leftButton.wasPressedThisFrame) { mouseDown = true; mouseStart = mouse.position.ReadValue(); }
-                if (mouseDown && mouse.leftButton.wasReleasedThisFrame)
-                {
-                    mouseDown = false;
-                    Swipe(mouse.position.ReadValue() - mouseStart, minSwipe, Time.realtimeSinceStartupAsDouble);
-                }
+                _input.MouseDown = false;
+                Swipe(mouse.Position() - _input.MouseStart, minSwipe, frame.Realtime(), frame.Realtime);
@@ -108,2 +155 @@
-
-        void Swipe(Vector2 delta, float minSwipe, double releaseTime)
+        private void Swipe(Vector2 delta, float minSwipe, double releaseTime, Func<double> realtime)
@@ -111,3 +157,2 @@
-            var mt = Metrics.I;
-            if (mt) mt.swipes++;
-            if (delta.magnitude < minSwipe) { if (mt) mt.tooShort++; return; }
+            Observe(Event.Swipe, direction: delta);
+            if (delta.magnitude < minSwipe) { Observe(Event.TooShort); return; }
@@ -116,8 +161,4 @@
-                if (Mathf.Abs(delta.x) > 0.01f) facing = delta.x > 0 ? 1 : -1;
-                visual?.Play(HeroVisual.Pose.Dash);
-                SwordTrail.I?.Emit(Model.T.dashDuration + 0.05f);
-                Haptics.Pulse(12, 70);
-                if (mt) mt.OnDash();
-                pendingRelease = releaseTime;
-                pendingSimMs = (Time.realtimeSinceStartupAsDouble - releaseTime) * 1000.0;
-                awaitingStep = true;
+                Observe(Event.Dash, direction: delta);
+                _input.PendingRelease = releaseTime;
+                _input.PendingSimMs = (realtime() - releaseTime) * 1000.0;
+                _input.AwaitingStep = true;
@@ -125,10 +166 @@
-            else if (mt) mt.rejectedNoCharge++;
-        }
-
-        IEnumerator MeasureRender()
-        {
-            double release = pendingRelease, simMs = pendingSimMs;
-            yield return new WaitForEndOfFrame();
-            if (release < 0) yield break;
-            double renderMs = (Time.realtimeSinceStartupAsDouble - release) * 1000.0;
-            Metrics.I?.AddLatency((float)simMs, (float)renderMs);
+            else Observe(Event.Rejected);
@@ -136,3 +168 @@
-
-        // ---------------- movement ----------------
-        void Move(float dt)
+        private void Move(float dt)
@@ -143 +172,0 @@
-
@@ -144,0 +174,19 @@
+                delta = MoveSegment(delta, r);
+
+            Vector3 center = Position + Vector3.up * BodyCenter;
+            if (m.State == HeroState.Grounded &&
+                !_room.Physics.SphereCast(center, r * 0.95f, Vector3.down, out _, BodyCenter - r + 0.12f, ~0,
+                    QueryTriggerInteraction.Ignore))
+                m.LeaveGround();
+            var p = Position; p.z = 0; Position = p;
+            if (_room.Physics.OverlapSphere(p + Vector3.up * BodyCenter, r * 0.8f, _room.Overlap, ~0,
+                    QueryTriggerInteraction.Ignore) > 0)
+                Observe(Event.Penetration);
+        }
+        private Vector3 MoveSegment(Vector3 delta, float r)
+        {
+            Vector3 center = Position + Vector3.up * BodyCenter;
+            float dist = delta.magnitude;
+            Vector3 dir = delta / dist;
+            if (!_room.Physics.SphereCast(center, r, dir, out var hit, dist + Skin, ~0,
+                    QueryTriggerInteraction.Ignore))
@@ -146,29 +194,2 @@
-                Vector3 center = transform.position + Vector3.up * BodyCenter;
-                float dist = delta.magnitude;
-                Vector3 dir = delta / dist;
-                if (Physics.SphereCast(center, r, dir, out var hit, dist + Skin, ~0, QueryTriggerInteraction.Ignore))
-                {
-                    float move = Mathf.Max(0f, hit.distance - Skin);
-                    transform.position += dir * move;
-                    Vector3 n = hit.normal; n.z = 0; n.Normalize();
-                    if (n.y > 0.6f && m.Velocity.y <= 0.01f)
-                    {
-                        bool wasAir = m.State != HeroState.Grounded;
-                        m.Land();
-                        if (wasAir) { visual?.Play(HeroVisual.Pose.Land); Metrics.I?.OnLand(); }
-                        delta = Vector3.zero;
-                        break;
-                    }
-                    // slide along wall / ceiling
-                    Vector3 rest = dir * (dist - move);
-                    rest -= Vector3.Dot(rest, n) * n;
-                    Vector2 v = m.Velocity;
-                    float vn = Vector2.Dot(v, n);
-                    if (vn < 0) m.Velocity = v - vn * (Vector2)n;
-                    delta = rest;
-                }
-                else
-                {
-                    transform.position += delta;
-                    delta = Vector3.zero;
-                }
+                Position += delta;
+                return Vector3.zero;
@@ -177,2 +198,5 @@
-            // ground check
-            if (m.State == HeroState.Grounded)
+            var m = Model;
+            float move = Mathf.Max(0f, hit.distance - Skin);
+            Position += dir * move;
+            Vector3 n = hit.normal; n.z = 0; n.Normalize();
+            if (n.y > 0.6f && m.Velocity.y <= 0.01f)
@@ -180,3 +204,4 @@
-                Vector3 c = transform.position + Vector3.up * BodyCenter;
-                if (!Physics.SphereCast(c, r * 0.95f, Vector3.down, out _, BodyCenter - r + 0.12f, ~0, QueryTriggerInteraction.Ignore))
-                    m.LeaveGround();
+                bool wasAir = m.State != HeroState.Grounded;
+                m.Land();
+                if (wasAir) Observe(Event.Land);
+                return Vector3.zero;
@@ -184,5 +208,0 @@
-            var p = transform.position; p.z = 0; transform.position = p;
-            // count any frame where the body ended up inside level geometry
-            if (Physics.CheckSphere(p + Vector3.up * BodyCenter, r * 0.8f, ~0, QueryTriggerInteraction.Ignore))
-                if (Metrics.I) Metrics.I.penetrations++;
-        }
@@ -190 +210,8 @@
-        void CheckTargets(Vector3 before)
+            Vector3 rest = dir * (dist - move);
+            rest -= Vector3.Dot(rest, n) * n;
+            Vector2 v = m.Velocity;
+            float vn = Vector2.Dot(v, n);
+            if (vn < 0) m.Velocity = v - vn * (Vector2)n;
+            return rest;
+        }
+        private void CheckTargets(Vector3 before, Func<float> unscaledTime)
@@ -194,2 +221,2 @@
-            Vector3 a = before + up, b = transform.position + up;
-            for (int k = Target.All.Count - 1; k >= 0; k--)
+            Vector3 a = before + up, b = Position + up;
+            for (int k = _room.Targets.Count - 1; k >= 0; k--)
@@ -197 +224 @@
-                var t = Target.All[k];
+                var t = _room.Targets[k];
@@ -199,2 +226,2 @@
-                float reach = Model.T.heroRadius + t.radius + Model.T.hitReach;
-                if (DistToSegmentSq(t.transform.position, a, b) <= reach * reach)
+                float reach = Model.T.heroRadius + t.Radius + Model.T.hitReach;
+                if (DistToSegmentSq(t.Position, a, b) <= reach * reach)
@@ -203 +230,2 @@
-                    t.Kill(dir);
+                    t.Alive = false;
+                    Observe(Event.Kill, k, dir);
@@ -205,6 +233,3 @@
-                    visual?.Slash();
-                    SwordTrail.I?.Emit(0.2f);
-                    Haptics.Pulse(30, 200);
-                    Metrics.I?.OnHit();
-                    HitStop.Do(Model.T.hitStop, Model.T.hitStopScale);
-                    if (Target.AllDead) { RoomState.Cleared = true; Metrics.I?.OnClear(); }
+                    Observe(Event.Hit, k, dir);
+                    HitStop.Do(Model.T.hitStop, Model.T.hitStopScale, unscaledTime);
+                    if (_room.AllDead()) { Cleared = true; Observe(Event.Clear); }
@@ -214,2 +239 @@
-
-        static float DistToSegmentSq(Vector3 p, Vector3 a, Vector3 b)
+        private static float DistToSegmentSq(Vector3 p, Vector3 a, Vector3 b)
@@ -221,0 +246,8 @@
+        private void Observe(Event kind, int target = -1, Vector2 direction = default)
+            => Observed?.Invoke(kind, target, direction);
+        private sealed class InputState
+        {
+            internal Vector2 MouseStart;
+            internal bool MouseDown, AwaitingStep, MeasureThisFrame;
+            internal double PendingRelease = -1, PendingSimMs = -1;
+            internal readonly List<(double Release, double SimMs)> RenderSamples = new();
@@ -223 +255,2 @@
-        void UpdateVisual()
+        }
+        private sealed class Ascent
@@ -225,4 +258,7 @@
-            if (visual == null) return;
-            var m = Model;
-            float tilt = 0f;
-            if (m.State == HeroState.Dash)
+            internal readonly PhysicsScene Physics;
+            internal readonly Collider[] Overlap = new Collider[1];
+            internal readonly List<OracleTarget> Targets = new();
+            internal Vector3 Start, Spawn;
+            internal DashTuning Tuning;
+            internal float HeroHeight;
+            internal Ascent(Scene source, Scene room)
@@ -230,2 +266,9 @@
-                var v = m.Velocity;
-                tilt = Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg * settings.dashTiltFactor * facing;
+                Physics = room.GetPhysicsScene();
+                foreach (var root in source.GetRootGameObjects())
+                {
+                    if (root.name == "Hero") ReadHero(root);
+                    foreach (var target in root.GetComponentsInChildren<Target>())
+                        if (target.enabled) Targets.Add(new OracleTarget(target));
+                    foreach (var box in root.GetComponentsInChildren<BoxCollider>())
+                        CopyBox(box);
+                }
@@ -233,2 +276,2 @@
-            visual.SetFacing(facing, tilt, settings.threeQuarterYaw);
-            if (!m.IsSlashing)
+
+            private void ReadHero(GameObject root)
@@ -236,2 +279,25 @@
-                if (m.State == HeroState.Air) visual.Play(m.Velocity.y > 2f ? HeroVisual.Pose.Rise : HeroVisual.Pose.Fall);
-                else if (m.State == HeroState.Grounded) visual.Play(HeroVisual.Pose.Idle);
+                using var hero = new SerializedObject(root.GetComponent("HeroController"));
+                using var settings = new SerializedObject(hero.FindProperty("settings").objectReferenceValue);
+                Tuning = (DashTuning)settings.FindProperty("tuning").boxedValue;
+                HeroHeight = settings.FindProperty("heroHeight").floatValue;
+                Start = root.transform.position;
+                Spawn = hero.FindProperty("spawnPoint").vector3Value;
+                if (Spawn == Vector3.zero) Spawn = Start;
+            }
+
+            private static void CopyBox(BoxCollider box)
+            {
+                var copy = new GameObject(box.name) { layer = box.gameObject.layer };
+                copy.transform.SetPositionAndRotation(box.transform.position, box.transform.rotation);
+                copy.transform.localScale = box.transform.lossyScale;
+                var collider = copy.AddComponent<BoxCollider>();
+                collider.enabled = false;
+                collider.size = box.size;
+                collider.center = box.center;
+                collider.isTrigger = box.isTrigger;
+                collider.enabled = box.enabled;
+            }
+            internal bool AllDead()
+            {
+                foreach (var t in Targets) if (t.Alive) return false;
+                return true;
@@ -239,0 +306,13 @@
+        private sealed class OracleTarget
+        {
+            private readonly Vector3 _basePosition;
+            internal readonly float Radius;
+            internal Vector3 Position;
+            internal bool Alive = true;
+            internal OracleTarget(Target source)
+            {
+                Radius = source.radius;
+                Position = _basePosition = source.transform.position;
+            }
+            internal void Revive() { Alive = true; Position = _basePosition; }
+        }
@@ -241,2 +319,0 @@
-
-    public static class RoomState { public static bool Cleared; }
--- a/Assets/Editor/BuiltInHitStopOracle.cs
+++ b/Assets/Editor/BuiltInHitStopOracle.cs
@@ -0,0 +1,2 @@
+using System;
+
@@ -3 +5,2 @@
-    public static class HitStop
+    // The replay reads and writes its own scale at the original Time.timeScale boundaries.
+    public sealed class BuiltInHitStopOracle
@@ -5,2 +8,5 @@
-        static HitStopRunner runner;
-        public static void Do(float realSeconds, float scale)
+        private BuiltInHitStopRunner _runner;
+
+        public float TimeScale { get; set; } = 1f;
+
+        internal void Do(float realSeconds, float scale, Func<float> unscaledTime)
@@ -9,2 +15,8 @@
-            if (runner == null) runner = new GameObject("HitStop").AddComponent<HitStopRunner>();
-            runner.Run(realSeconds, scale);
+            if (_runner == null) _runner = new BuiltInHitStopRunner();
+            _runner.Run(realSeconds, scale, unscaledTime, this);
+        }
+
+        // Drive this independently of the hero update, in the recorded execution order.
+        public void Update(Func<float> unscaledTime)
+        {
+            _runner?.Update(unscaledTime, this);
@@ -14 +26 @@
-    public class HitStopRunner : MonoBehaviour
+    internal sealed class BuiltInHitStopRunner
@@ -16,2 +28,3 @@
-        float until;
-        public void Run(float secs, float scale)
+        private float _until;
+
+        internal void Run(float secs, float scale, Func<float> unscaledTime, BuiltInHitStopOracle clock)
@@ -19,2 +32,2 @@
-            until = Time.unscaledTime + secs;
-            Time.timeScale = scale;
+            _until = unscaledTime() + secs;
+            clock.TimeScale = scale;
@@ -22 +35,2 @@
-        void Update()
+
+        internal void Update(Func<float> unscaledTime, BuiltInHitStopOracle clock)
@@ -24 +38 @@
-            if (Time.timeScale < 1f && Time.unscaledTime >= until) Time.timeScale = 1f;
+            if (clock.TimeScale < 1f && unscaledTime() >= _until) clock.TimeScale = 1f;
```

## OracleSequence_MatchesBuiltInSource

| Pinned HeroController.cs lines → merged oracle lines | Mechanical change and observed order |
| --- | --- |
| 1–43 → Hero 1–58 | Replace device and coroutine imports with Editor scene, IO and delegate support. Copy model tuning and initial poses into an instance. Use supplied input and clock samples, local position/clear state and observation callbacks in place of Unity lifecycle, singleton and presentation state. |
| 45–82 → Hero 60–133 | Add synchronous EditMode lifetime. Reset spawn, both poses, accumulator, model, targets and clear flag in order. Read input, sample scaled delta once, then snapshot → Tick → Move → targets → snapshot → debit at 120 Hz. Clear even the fractional remainder at 12 steps. Emit clamped interpolation, queue latency, then reset below −8. |
| 84–133 → Hero 124–167 | Sample screen at input start. Keep ended-touch order and own start point, mouse fallback only without touchscreen, and shorter-edge threshold before TryDash. Mouse release samples realtime before acceptance. Accepted dash samples realtime after observation. EndFrame consumes queued samples at the original coroutine boundary. |
| 135–186 → Hero 168–216 | Use local physics and position. Split the slide loop body into MoveSegment. Preserve three passes, 0.02 skin, ignored triggers, XY normals, landing thresholds, 0.95× ground probe and Z projection. One-slot overlap preserves the penetration boolean and sends an observation in place of the metric. |
| 188–219 → Hero 217–247 | Walk the isolated target list backward, skip dead targets and grounded passes, retain body-center segment distance and summed reach. Mark dead → observe kill → OnTargetHit → observe hit → request hit-stop → test clear. The pinned DashModel owns the one-charge refund capped at two and slash timer. |
| 221–240 → Hero 248–320 | Remove pose/facing/tilt display and static room flag. Use scoped input bookkeeping, serialized Hero settings and spawn sentinel, cloned boxes and target radius/base position/life records. Target bob positions and callback order are supplied by the trace driver. Revive restores base position and life. |
| 242–265 → Hit-stop 1–41 | Replace static GameObject runner with a lazy instance and local scale. Positive duration samples unscaled time once, overwrites deadline then scale. Runner reads scale before sampling time and restores 1 when due. The caller drives runner separately in recorded order. |

Static audit confirms the call order and constants. Runtime parity still depends on recorded target positions, traversal matching the original enabled-target order, and driver scheduling. The Ascent asset pins speed 26, dash 0.2, carry 0.25, gravity 35, max fall 20, slash 0.22, swipe 0.04, radius 0.45, height 1.8, reach 0.35 and stop 0.07 at scale 0.05.

GDD §§4.1–4.5, 4.7–4.8 and 14.1–14.2 govern timing, movement, damage and presentation separation. The 0.2 source remains the baseline for all values and order. ADR-0001 and Contracts §§1–2 and 4 govern the port's separate fixed clock, single state owners, synchronous combat consequences and ordered notification flush.
The port admits at most 50 ms and six steps, retains fractions, and orders hits by time of impact then entity ID. The oracle preserves legacy release-before-admission, reverse registry order, immediate observations, scale-based hit-stop and the 12-step discard. 0.2 refills on landing and has no timed recharge.

## OracleBoundary_IsEditorOnly

Static audit confirms both files sit under `Assets/Editor`. Hero 61–86 validates before scene creation, restores the active scene and closes the local physics room and preview scene in nested finally blocks, including callback failure. The local room owns copied colliders. Target state, model and runner are local. It reads serialized data without calling the live HeroController.
There are zero added test edges in Core, PlayMode, Editor and legacy EditMode. PR-006E and [the approved ADR](../ADR/ADR-test-assembly-references.md) assign internal edges and quotas to TestAssemblyReferenceAllowlist.cs and external references to FoundationLayout.cs. GDD §14.4 and Architecture §§3 and 6 govern the Editor split and asset ownership.
Architecture §§1 and 7 apply to the source audit. The Editor files are 320 and 41 lines. Architecture §§9, 10.1 and 11 and GDD §§14.9, 14.12 and 15.7 require staged verification. Existing drift, movement and SHA cases cover silent failure. PR-008AB owns five-scenario capture. PR-007A and PR-008B own human appearance and feel acceptance.

## Evidence and controller handoff

PR-008AAC's merged spec, the two source files, and both companions were available for review. Its external patch, audit, raw transcript and Unity artifacts were absent from the supplied environment. The embedded patch was reconstructed by diffing the extracted baseline against the merged blobs. The documented rebuild uses those blobs only for comparison.
Writer checkout HEAD was `ae89b07a10788d59454ecded8a4070501287006d` with this document in the worktree. The controller owns verification on the eventual clean candidate HEAD.

| Writer command or artifact | Actual result |
| --- | --- |
| `git cat-file -t 9bc343cb2188ec8f12c741071185ba9054ded79b` and recipe Python block | `commit`. 16/16 input hashes matched. Patch applied and both Git comparisons exited 0 with empty stdout and stderr. Python byte equality passed for both files. Total 0.12 s. |
| `/tmp/PR-008AAD-evidence/replay.log` | SHA-256 `041ed3fcd7ebad80dc8bd690148a11753c1b94050df02dfb6958b528c07b9274`. Applied patch SHA-256 `5bde108120ffb540910ddb0cc526c871d68e6170a4d9f2fad5c68a62cf14997a`. |
| Recipe with a temporary Git wrapper injecting apply exit 73 | Replay exited 1 and removed the temporary workspace. `/tmp/PR-008AAD-evidence/failure.log` SHA-256 `addc5e6a091a3d4776292cd9db56e96ee6a24b028e983e22c9aadf3c7691589f`. |
| `git diff --check` and `git diff --no-index --check /dev/null docs/tasks/PR-008AAB-oracle-replay.md` | Tracked check exit 0. No-index exit 1 for the added file, with empty output and no whitespace errors. |
| `git diff HEAD^ HEAD --exit-code -- '*.asmdef' '*.asmref'` | Exit 0, empty output. |
| `python tools/ci/run_all.py` | Exit 0, `ALL: PASS`, 9.98 s. 12 checks plus analyzer self-tests, locked restore and scan. 81 tests passed across seven suites. Analyzer found 0 violations. NU1900 reported unavailable NuGet advisory data. `/tmp/PR-008AAD-evidence/fast-gate.log`, SHA-256 `5086ebc9ea8ebd43c0315d3dce88e5cb46044139dd1e61ab489f24f9ab26d768`. |

Only `docs/tasks/PR-008AAB-oracle-replay.md` is added by the writer (+650/−0). The supplied spec snapshot, including its Evidence section, is 65 lines at `/tmp/PR-008AAD-evidence/26adb2e724e30bc8cca58c7ea14f39f2cb06b4fc394961b993c74747da36acfd.md` (filename is its SHA-256).
The combined count is 715 before further controller Evidence. Controller reconciliation is pending for the spec's 20-line reservation (45-line discrepancy against the supplied file), with a 100-line spec target and 800-line cap.

Unity and PowerShell were absent. Pending controller evidence is `pwsh -File tools/build/build.ps1 -Mode Tests` on the exact clean candidate in Unity 6000.6.10f1 (40e81493c67d), UTF 1.8.0, with compilation log and fresh nonempty EditMode XML.
Expected families from source are `OracleInputs_RejectDrift` (12), `DashModelTests` (8) and `IsValid_ChecksLowercaseFortyCharacterHex` (6). Actual Unity results, durations, tested SHA and artifacts are pending. No visual changes in this slot. Human playtest remains pending.
