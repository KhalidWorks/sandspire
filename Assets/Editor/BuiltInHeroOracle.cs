using System;
using System.Collections.Generic;
using System.IO;
using Sandspire.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sandspire.Editor
{
    /// <summary>Manually driven Built-in 0.2 hero for the pinned Ascent scene.</summary>
    public sealed class BuiltInHeroOracle
    {
        public struct Drag
        {
            public Vector2 Start, End;
            public bool Ended;
            public double ReleaseTime;
        }

        public struct MouseSample
        {
            public bool Present, TouchscreenPresent, Pressed, Released;
            public Func<Vector2> Position;
        }

        public struct Frame
        {
            public Func<Vector2Int> ScreenSize;
            public IReadOnlyList<Drag> Touches;
            public MouseSample Mouse;
            public Func<float> ScaledDelta, UnscaledTime;
            public Func<double> Realtime;
        }

        public enum Event { Swipe, TooShort, Dash, Rejected, Land, Penetration, Kill, Hit, Clear, Reset }
        public event Action<Event, int, Vector2> Observed;
        public event Action<float, float> Latency;
        public event Action<Vector3> Interpolated;
        public event Action<BuiltInOracleObservations.Step> StepCompleted;
        public event Action<BuiltInOracleObservations.ContactResponse> ContactResolved;
        private const float Step = 1f / 120f;
        private const int MaxStepsPerFrame = 12;
        private const float Skin = 0.02f;
        private readonly Ascent _room;
        private readonly InputState _input = new();
        private float _accumulator;
        private Vector3 _simPrev, _simCur;

        public DashModel Model { get; }
        public BuiltInHitStopOracle HitStop { get; } = new();
        public Vector3 Position { get; private set; }
        public bool Cleared { get; private set; }
        internal Scene ReplayScene => _room.Scene;
        private float BodyCenter => _room.HeroHeight * 0.5f;
        private BuiltInHeroOracle(Ascent room)
        {
            _room = room;
            Model = new DashModel(room.Tuning);
            _simPrev = _simCur = Position = room.Start;
        }

        /// <summary>Replay synchronously in EditMode. The isolated physics scene lives for the callback.</summary>
        public static void RunAscent(bool relocated, Action<BuiltInHeroOracle> replay)
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            BuiltInOracleInputs.Validate(root, relocated);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("The Built-in oracle runs in EditMode.");
            Scene source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Ascent.unity");
            try
            {
                Scene room = EditorSceneManager.NewPreviewScene();
                try
                {
                    if (room.GetPhysicsScene().Equals(Physics.defaultPhysicsScene))
                        throw new InvalidOperationException("The oracle room requires isolated 3D physics.");
                    replay(new BuiltInHeroOracle(new Ascent(source, room)));
                }
                finally { EditorSceneManager.ClosePreviewScene(room); }
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
        }

        public void ResetHero()
        {
            _simPrev = _simCur = Position = _room.Spawn;
            _accumulator = 0;
            Model.ResetTo();
            Observe(Event.Reset);
            foreach (var t in _room.Targets) t.Revive();
            Cleared = false;
        }

        public void Update(Frame frame)
        {
            ReadInput(frame);
            _accumulator += frame.ScaledDelta();
            int n = 0;
            while (_accumulator >= Step && n < MaxStepsPerFrame)
            {
                _simPrev = Position;
                Model.Tick(Step);
                Move(Step, n + 1);
                CheckTargets(_simPrev, frame.UnscaledTime);
                _simCur = Position;
                _accumulator -= Step;
                n++;
                if (_input.AwaitingStep) { _input.AwaitingStep = false; _input.MeasureThisFrame = true; }
                StepCompleted?.Invoke(new BuiltInOracleObservations.Step(n, _simPrev, this));
            }
            if (n == MaxStepsPerFrame) _accumulator = 0f;
            Interpolated?.Invoke(Vector3.Lerp(_simPrev, _simCur, Mathf.Clamp01(_accumulator / Step)));
            if (_input.MeasureThisFrame)
            {
                _input.MeasureThisFrame = false;
                _input.RenderSamples.Add((_input.PendingRelease, _input.PendingSimMs));
            }
            if (Position.y < -8f) ResetHero();
        }

        public void EndFrame(Func<double> realtime)
        {
            foreach (var sample in _input.RenderSamples)
            {
                if (sample.Release < 0) continue;
                double renderMs = (realtime() - sample.Release) * 1000.0;
                Latency?.Invoke((float)sample.SimMs, (float)renderMs);
            }
            _input.RenderSamples.Clear();
        }

        public bool TargetAlive(int index) => _room.Targets[index].Alive;

        // Feed recorded bobbing positions before the corresponding hero update.
        public void SetTargetPosition(int index, Vector3 position) => _room.Targets[index].Position = position;
        private void ReadInput(Frame frame)
        {
            Vector2Int screen = frame.ScreenSize();
            float minSwipe = Model.T.minSwipe * Mathf.Min(screen.x, screen.y);
            foreach (var t in frame.Touches)
                if (t.Ended) Swipe(t.End - t.Start, minSwipe, t.ReleaseTime, frame.Realtime);

            var mouse = frame.Mouse;
            if (!mouse.Present || mouse.TouchscreenPresent) return;
            if (mouse.Pressed) { _input.MouseDown = true; _input.MouseStart = mouse.Position(); }
            if (_input.MouseDown && mouse.Released)
            {
                _input.MouseDown = false;
                Swipe(mouse.Position() - _input.MouseStart, minSwipe, frame.Realtime(), frame.Realtime);
            }
        }
        private void Swipe(Vector2 delta, float minSwipe, double releaseTime, Func<double> realtime)
        {
            Observe(Event.Swipe, direction: delta);
            if (delta.magnitude < minSwipe) { Observe(Event.TooShort); return; }
            if (Model.TryDash(delta))
            {
                Observe(Event.Dash, direction: delta);
                _input.PendingRelease = releaseTime;
                _input.PendingSimMs = (realtime() - releaseTime) * 1000.0;
                _input.AwaitingStep = true;
            }
            else Observe(Event.Rejected);
        }
        private void Move(float dt, int step)
        {
            var m = Model;
            float r = m.T.heroRadius;
            Vector3 delta = (Vector3)(m.Velocity * dt);
            for (int i = 0; i < 3 && delta.sqrMagnitude > 1e-8f; i++)
                delta = MoveSegment(delta, r, (step, i + 1));

            Vector3 center = Position + Vector3.up * BodyCenter;
            if (m.State == HeroState.Grounded &&
                !_room.Physics.SphereCast(center, r * 0.95f, Vector3.down, out _, BodyCenter - r + 0.12f, ~0,
                    QueryTriggerInteraction.Ignore))
                m.LeaveGround();
            var p = Position; p.z = 0; Position = p;
            if (_room.Physics.OverlapSphere(p + Vector3.up * BodyCenter, r * 0.8f, _room.Overlap, ~0,
                    QueryTriggerInteraction.Ignore) > 0)
                Observe(Event.Penetration);
        }
        private Vector3 MoveSegment(Vector3 delta, float r, (int Step, int Sequence) order)
        {
            Vector3 center = Position + Vector3.up * BodyCenter;
            float dist = delta.magnitude;
            Vector3 dir = delta / dist;
            if (!_room.Physics.SphereCast(center, r, dir, out var hit, dist + Skin, ~0,
                    QueryTriggerInteraction.Ignore))
            {
                Position += delta;
                return Vector3.zero;
            }

            var m = Model;
            float move = Mathf.Max(0f, hit.distance - Skin);
            Position += dir * move;
            Vector3 n = hit.normal; n.z = 0; n.Normalize();
            if (n.y > 0.6f && m.Velocity.y <= 0.01f)
            {
                bool wasAir = m.State != HeroState.Grounded;
                m.Land();
                Vector2 landedVelocity = m.Velocity;
                if (wasAir) Observe(Event.Land);
                ContactResolved?.Invoke(new BuiltInOracleObservations.ContactResponse(
                    order, hit, true, (Vector3.zero, landedVelocity)));
                return Vector3.zero;
            }

            Vector3 rest = dir * (dist - move);
            rest -= Vector3.Dot(rest, n) * n;
            Vector2 v = m.Velocity;
            float vn = Vector2.Dot(v, n);
            if (vn < 0) m.Velocity = v - vn * (Vector2)n;
            ContactResolved?.Invoke(new BuiltInOracleObservations.ContactResponse(
                order, hit, false, (rest, m.Velocity)));
            return rest;
        }
        private void CheckTargets(Vector3 before, Func<float> unscaledTime)
        {
            if (Model.State == HeroState.Grounded) return;
            Vector3 up = Vector3.up * BodyCenter;
            Vector3 a = before + up, b = Position + up;
            for (int k = _room.Targets.Count - 1; k >= 0; k--)
            {
                var t = _room.Targets[k];
                if (!t.Alive) continue;
                float reach = Model.T.heroRadius + t.Radius + Model.T.hitReach;
                if (DistToSegmentSq(t.Position, a, b) <= reach * reach)
                {
                    Vector2 dir = Model.Velocity.sqrMagnitude > 0.01f ? Model.Velocity.normalized : Vector2.up;
                    t.Alive = false;
                    Observe(Event.Kill, k, dir);
                    Model.OnTargetHit();
                    Observe(Event.Hit, k, dir);
                    HitStop.Do(Model.T.hitStop, Model.T.hitStopScale, unscaledTime);
                    if (_room.AllDead()) { Cleared = true; Observe(Event.Clear); }
                }
            }
        }
        private static float DistToSegmentSq(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            float u = len < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
            return (a + ab * u - p).sqrMagnitude;
        }
        private void Observe(Event kind, int target = -1, Vector2 direction = default)
            => Observed?.Invoke(kind, target, direction);
        private sealed class InputState
        {
            internal Vector2 MouseStart;
            internal bool MouseDown, AwaitingStep, MeasureThisFrame;
            internal double PendingRelease = -1, PendingSimMs = -1;
            internal readonly List<(double Release, double SimMs)> RenderSamples = new();

        }
        private sealed class Ascent
        {
            internal readonly Scene Scene;
            internal readonly PhysicsScene Physics;
            internal readonly Collider[] Overlap = new Collider[1];
            internal readonly List<OracleTarget> Targets = new();
            internal Vector3 Start, Spawn;
            internal DashTuning Tuning;
            internal float HeroHeight;
            internal Ascent(Scene source, Scene room)
            {
                Scene = room;
                Physics = room.GetPhysicsScene();
                foreach (var root in source.GetRootGameObjects())
                {
                    if (root.name == "Hero") ReadHero(root);
                    foreach (var target in root.GetComponentsInChildren<Target>())
                        if (target.enabled) Targets.Add(new OracleTarget(target));
                    foreach (var box in root.GetComponentsInChildren<BoxCollider>())
                        CopyBox(box);
                }
                UnityEngine.Physics.SyncTransforms();
            }

            private void ReadHero(GameObject root)
            {
                using var hero = new SerializedObject(root.GetComponent("HeroController"));
                using var settings = new SerializedObject(hero.FindProperty("settings").objectReferenceValue);
                Tuning = (DashTuning)settings.FindProperty("tuning").boxedValue;
                HeroHeight = settings.FindProperty("heroHeight").floatValue;
                Start = root.transform.position;
                Spawn = hero.FindProperty("spawnPoint").vector3Value;
                if (Spawn == Vector3.zero) Spawn = Start;
            }

            private void CopyBox(BoxCollider box)
            {
                var copy = new GameObject(box.name) { layer = box.gameObject.layer };
                SceneManager.MoveGameObjectToScene(copy, Scene);
                copy.transform.SetPositionAndRotation(box.transform.position, box.transform.rotation);
                copy.transform.localScale = box.transform.lossyScale;
                var collider = copy.AddComponent<BoxCollider>();
                collider.enabled = false;
                collider.size = box.size;
                collider.center = box.center;
                collider.isTrigger = box.isTrigger;
                collider.enabled = box.enabled;
            }
            internal bool AllDead()
            {
                foreach (var t in Targets) if (t.Alive) return false;
                return true;
            }
        }
        private sealed class OracleTarget
        {
            private readonly Vector3 _basePosition;
            internal readonly float Radius;
            internal Vector3 Position;
            internal bool Alive = true;
            internal OracleTarget(Target source)
            {
                Radius = source.radius;
                Position = _basePosition = source.transform.position;
            }
            internal void Revive() { Alive = true; Position = _basePosition; }
        }
    }
}
