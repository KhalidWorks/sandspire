using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Sandspire.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
namespace Sandspire.Editor
{
    /// <summary>Read-only preflight and synchronous input driver for the Built-in 0.2 reference.</summary>
    public static class BuiltInTraceScenario
    {
        private const string RecipePath = "Assets/Tests/EditMode/BuiltInTraceInputs.json";
        private const string RecipeHash = "b08d67dd66c8d1d5c5a266f49723b1f2419df4301208fc4913e69c06c55628a9";
        public readonly struct Observation
        {
            public readonly int FrameIndex;
            public readonly string TargetId, ColliderId;
            public readonly Vector2 Direction;
            public readonly BuiltInHeroOracle.Event? Event;
            public readonly BuiltInOracleObservations.Step? Step;
            public readonly BuiltInOracleObservations.ContactResponse? Contact;
            internal Observation(int frame, (BuiltInHeroOracle.Event Kind, string Target, Vector2 Direction) value)
            {
                this = default;
                FrameIndex = frame;
                (Event, TargetId, Direction) = (value.Kind, value.Target, value.Direction);
            }
            internal Observation(int frame, BuiltInOracleObservations.Step step)
            { this = default; (FrameIndex, Step) = (frame, step); }
            internal Observation(int frame, string colliderId, BuiltInOracleObservations.ContactResponse contact)
            { this = default; (FrameIndex, ColliderId, Contact) = (frame, colliderId, contact); }
        }
        internal interface IReplaySink
        {
            void Setup(BuiltInHeroOracle hero, string id, int frames, int targets);
            void Observe(Observation observation, int targetIndex);
            void FrameExited(int frame, float admissionScale);
            void Detached(Action replay, Exception replayFailure);
        }
        public static void Preflight() => LoadValidated();
        internal static string ReadRecipe() =>
            ReadPinned(Path.GetDirectoryName(Application.dataPath), RecipePath, RecipeHash, true);
        public static void Replay(string scenarioId, Action<Observation> observe)
        {
            var recipe = LoadValidated();
            var scenario = Array.Find(recipe.cases, item => item.id == scenarioId);
            Require(scenario != null, $"cases/{scenarioId}", "Unknown scenario.");
            ReplayCase(recipe, scenario, (observation, _) => observe?.Invoke(observation), null);
        }
        internal static void ReplayAll(IReplaySink sink)
        {
            var recipe = LoadValidated();
            foreach (var scenario in recipe.cases)
                ReplayCase(recipe, scenario, sink.Observe, sink);
        }
        private static void ReplayCase(Recipe recipe, Scenario scenario, Action<Observation, int> observe,
            IReplaySink sink)
        {
            var active = SceneManager.GetActiveScene();
            try { BuiltInHeroOracle.RunAscent(false, hero => Drive(hero, recipe, scenario, (observe, sink))); }
            finally
            {
                if (SceneManager.GetActiveScene() != active)
                    Require(SceneManager.SetActiveScene(active), "scene setup", "Could not restore active scene.");
            }
        }
        private static Recipe LoadValidated()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Editor state", "EditMode is required.");
            Require(GraphicsSettings.currentRenderPipeline == null, "render pipeline", "Built-in is required.");
            string root = Path.GetDirectoryName(Application.dataPath);
            // This immutable fixture's digest seals the full schema, including evidence-only input fields.
            var recipe = JsonUtility.FromJson<Recipe>(ReadRecipe());
            foreach (var pin in recipe.provenance.workspacePins)
                ReadPinned(root, pin.path, pin.sha256, pin.path.EndsWith(".md", StringComparison.Ordinal));
            BuiltInOracleInputs.Validate(root, relocated: false);
            ValidateSettings(recipe.physics);
            var preview = EditorSceneManager.OpenPreviewScene(recipe.scenePath);
            try { VerifySource(preview, recipe); }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            return recipe;
        }
        private static string ReadPinned(string root, string path, string digest, bool canonicalText)
        {
            string fullPath = Path.Combine(root, path);
            Require(File.Exists(fullPath), path, "Pinned input is missing.");
            byte[] bytes = File.ReadAllBytes(fullPath);
            string contents = null;
            if (canonicalText)
            {
                contents = Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n");
                bytes = Encoding.UTF8.GetBytes(contents);
            }
            using var sha = SHA256.Create();
            string actual = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            Require(actual == digest, path, $"SHA-256 drift. Expected {digest}, got {actual}.");
            return contents;
        }
        private static void ValidateSettings(PhysicsInput input)
        {
            const string physics = "ProjectSettings/DynamicsManager.asset";
            const string layers = "ProjectSettings/TagManager.asset";
            // The original input lock verifies all serialized physics, time and layer settings.
            Require(Physics.queriesHitBackfaces == input.queriesHitBackfaces, physics, "queriesHitBackfaces");
            Require(Physics.queriesHitTriggers == input.queriesHitTriggers, physics, "queriesHitTriggers");
            Require(Physics.defaultContactOffset == input.defaultContactOffset, physics, "defaultContactOffset");
            Require(Physics.simulationMode.ToString() == input.simulationMode, physics, "simulationMode");
            for (int layer = 0; layer < input.layerNames.Length; layer++)
            {
                Require(LayerMask.LayerToName(layer) == input.layerNames[layer], layers, $"Layer {layer} name");
                for (int other = layer; other < input.layerNames.Length; other++)
                    Require(!Physics.GetIgnoreLayerCollision(layer, other), physics, $"Layer pair {layer}/{other}");
            }
        }
        private static void VerifySource(Scene source, Recipe recipe)
        {
            var roots = source.GetRootGameObjects();
            Require(roots.Select(root => root.name).SequenceEqual(recipe.rootOrder), recipe.scenePath, "Root order");
            var hero = Array.Find(roots, root => root.name == "Hero");
            VerifyHero(hero, recipe);
            var boxes = roots.SelectMany(root => root.GetComponentsInChildren<BoxCollider>()).ToArray();
            Require(boxes.Length == recipe.boxes.Length, recipe.scenePath, "BoxCollider count");
            for (int i = 0; i < boxes.Length; i++)
            {
                var box = boxes[i];
                Require(box.transform.parent?.name + "/" + box.name == recipe.boxes[i].id,
                    recipe.scenePath, $"BoxCollider order at index {i}");
                VerifyBox(box, recipe.boxes[i], recipe.boxDefaults);
            }
            var targets = roots.SelectMany(root => root.GetComponentsInChildren<Target>())
                .Where(target => target.enabled).ToArray();
            Require(targets.Length == recipe.targets.Length, recipe.scenePath, "Enabled target count");
            for (int i = 0; i < targets.Length; i++)
                VerifyTarget(targets[i], recipe.targets[i], recipe.targetTransformDefaults);
        }
        private static void VerifyHero(GameObject hero, Recipe recipe)
        {
            var controller = hero.GetComponent("HeroController");
            Require(controller != null, recipe.scenePath, "Missing HeroController");
            using var serialized = new SerializedObject(controller);
            Vector3 spawn = serialized.FindProperty("spawnPoint").vector3Value;
            if (spawn == Vector3.zero) spawn = hero.transform.position;
            Require(hero.transform.position == recipe.hero.start, recipe.scenePath, "Hero start");
            Require(spawn == recipe.hero.spawn, recipe.scenePath, "Hero spawn");
            var asset = serialized.FindProperty("settings").objectReferenceValue;
            Require(AssetDatabase.GetAssetPath(asset) == recipe.hero.settingsPath, recipe.scenePath, "settings");
            using var settings = new SerializedObject(asset);
            Require(settings.FindProperty("heroHeight").floatValue == recipe.hero.heroHeight, recipe.hero.settingsPath,
                "heroHeight");
            var tuning = (DashTuning)settings.FindProperty("tuning").boxedValue;
            Require(JsonUtility.ToJson(tuning) == JsonUtility.ToJson(recipe.hero.tuning),
                recipe.hero.settingsPath, "tuning");
        }
        private static void VerifyTarget(Target target, TargetInput input, TransformInput pose)
        {
            using var serialized = new SerializedObject(target);
            Require(target.name == input.id, input.id, $"Target order yielded {target.name}.");
            Require(target.enabled == input.enabled, input.id, "enabled");
            Require(target.gameObject.layer == input.layer, input.id, "layer");
            Require(serialized.FindProperty("radius").floatValue == input.radius, input.id, "radius");
            Require(target.transform.position == input.position, input.id, "position");
            Require(target.transform.rotation == pose.rotation, input.id, "rotation");
            Require(target.transform.lossyScale == pose.scale, input.id, "scale");
        }
        private static void VerifyBox(BoxCollider box, BoxInput input, BoxDefaults defaults)
        {
            Require(box.transform.position == input.position, input.id, "position");
            Require(box.transform.rotation == defaults.rotation, input.id, "rotation");
            Require(box.transform.lossyScale == input.scale, input.id, "scale");
            Require(box.size == defaults.size, input.id, "size");
            Require(box.center == defaults.center, input.id, "center");
            Require(box.gameObject.layer == defaults.layer, input.id, "layer");
            Require(box.enabled == defaults.enabled, input.id, "enabled");
            Require(box.isTrigger == defaults.trigger, input.id, "isTrigger");
            Require(box.gameObject.activeInHierarchy == defaults.active, input.id, "activeInHierarchy");
        }
        private static EntityId[] MapColliders(Scene room, Recipe recipe)
        {
            var roots = room.GetRootGameObjects();
            Require(roots.Length == recipe.boxes.Length, recipe.scenePath, "Isolated collider count");
            var ids = new EntityId[roots.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                var input = recipe.boxes[i];
                var copy = Array.Find(roots, root => root.name == input.name);
                Require(copy != null, input.id, "Missing isolated box");
                var box = copy.GetComponent<BoxCollider>();
                Require(box != null, input.id, "Missing isolated BoxCollider");
                VerifyBox(box, input, recipe.boxDefaults);
                ids[i] = box.GetEntityId();
            }
            return ids;
        }
        private static void Drive(BuiltInHeroOracle hero, Recipe recipe, Scenario scenario,
            (Action<Observation, int> Observe, IReplaySink Sink) callbacks)
        {
            var ids = MapColliders(hero.ReplayScene, recipe);
            for (int i = 0; i < recipe.targets.Length; i++)
                Require(hero.TargetAlive(i) == recipe.targets[i].alive, recipe.targets[i].id, "Initial logical life");
            hero.HitStop.TimeScale = recipe.initial.scale;
            int frame = -1;
            void Event(BuiltInHeroOracle.Event kind, int target, Vector2 direction)
            {
                string id = target < 0 ? null : recipe.targets[target].id;
                callbacks.Observe(new Observation(frame, (kind, id, direction)), target);
            }
            void Step(BuiltInOracleObservations.Step step) => callbacks.Observe(new Observation(frame, step), -1);
            void Contact(BuiltInOracleObservations.ContactResponse contact)
            {
                int index = Array.IndexOf(ids, contact.ColliderId);
                Require(index >= 0, scenario.id, "Contact from an unknown isolated collider");
                callbacks.Observe(new Observation(frame, recipe.boxes[index].id, contact), -1);
            }
            var screen = new Vector2Int(recipe.screen.x, recipe.screen.y);
            void ReplayFrames(IReplaySink sink)
            {
                for (frame = 0; frame < scenario.frames.Length; frame++)
                    DriveFrame(hero, scenario.frames[frame], screen, (scenario.id, frame, sink));
            }
            hero.Observed += Event;
            hero.StepCompleted += Step;
            hero.ContactResolved += Contact;
            Exception replayFailure = null;
            try {
                callbacks.Sink?.Setup(hero, scenario.id, scenario.frames.Length, recipe.targets.Length);
                ReplayFrames(callbacks.Sink);
            }
            catch (Exception failure) { replayFailure = failure; throw; }
            finally {
                hero.ContactResolved -= Contact;
                hero.StepCompleted -= Step;
                hero.Observed -= Event;
                if (frame < 0) callbacks.Sink?.Detached(() => ReplayFrames(null), replayFailure);
            }
        }
        private static void DriveFrame(BuiltInHeroOracle hero, FrameInput input, Vector2Int screen,
            (string Id, int Index, IReplaySink Sink) frame)
        {
            string path = $"{frame.Id}/frames/{frame.Index}";
            if (input.reset) hero.ResetHero();
            for (int i = 0; i < input.targetPoses.Length; i++)
                hero.SetTargetPosition(i, input.targetPoses[i]);
            var realtime = new ClockReads<double>(input.realtime, path + "/realtime");
            var hit = new ClockReads<float>(input.hitUnscaledTimes, path + "/hitUnscaledTimes");
            var runner = new ClockReads<float>(input.runnerUnscaledTimes, path + "/runnerUnscaledTimes");
            hero.Update(new BuiltInHeroOracle.Frame
            {
                ScreenSize = () => screen,
                Touches = Array.ConvertAll(input.touches, drag => drag.ToOracle()),
                ScaledDelta = () =>
                {
                    Require(hero.HitStop.TimeScale == input.admissionScale, path, "Scale at scaled-delta admission");
                    return input.scaledDelta;
                },
                UnscaledTime = hit.Read,
                Realtime = realtime.Read
            });
            hero.HitStop.Update(runner.Read);
            hero.EndFrame(realtime.Read);
            hit.VerifyConsumed();
            runner.VerifyConsumed();
            realtime.VerifyConsumed();
            frame.Sink?.FrameExited(frame.Index, input.admissionScale);
        }
        private static void Require(bool condition, string path, string detail)
        {
            if (!condition) throw new InvalidDataException($"{path}: {detail}");
        }
        private sealed class ClockReads<T>
        {
            private readonly T[] _values;
            private readonly string _path;
            private int _next;
            internal ClockReads(T[] values, string path) => (_values, _path) = (values, path);
            internal T Read()
            {
                Require(_next < _values.Length, _path, $"Unexpected clock read at index {_next}.");
                return _values[_next++];
            }
            internal void VerifyConsumed() => Require(_next == _values.Length, _path, $"Unused sample at {_next}.");
        }
        #pragma warning disable CS0649 // PR-008ABB: JsonUtility assigns the input DTO fields.
        [Serializable] private sealed class Recipe
        {
            public string scenePath;
            public string[] rootOrder;
            public Provenance provenance;
            public HeroInput hero;
            public BoxInput[] boxes;
            public BoxDefaults boxDefaults;
            public TargetInput[] targets;
            public TransformInput targetTransformDefaults;
            public PhysicsInput physics;
            public InitialInput initial;
            public ScreenInput screen;
            public Scenario[] cases;
        }
        [Serializable] private struct Provenance { public Pin[] workspacePins; }
        [Serializable] private struct Pin { public string path, sha256; }
        [Serializable] private struct HeroInput
        {
            public Vector3 start, spawn; public string settingsPath;
            public float heroHeight; public DashTuning tuning;
        }
        [Serializable] private struct BoxInput { public string id, name; public Vector3 position, scale; }
        [Serializable] private struct TransformInput { public Quaternion rotation; public Vector3 scale; }
        [Serializable] private struct ScreenInput { public int x, y; }
        [Serializable] private struct InitialInput { public float scale; }
        [Serializable] private sealed class Scenario { public string id; public FrameInput[] frames; }
        [Serializable] private struct TargetInput
        {
            public string id; public Vector3 position;
            public float radius; public int layer;
            public bool alive, enabled;
        }
        [Serializable] private struct BoxDefaults
        {
            public Quaternion rotation; public Vector3 center, size;
            public int layer; public bool enabled, trigger, active;
        }
        [Serializable] private struct PhysicsInput
        {
            public string simulationMode; public string[] layerNames;
            public bool queriesHitBackfaces, queriesHitTriggers; public float defaultContactOffset;
        }
        [Serializable] private struct FrameInput
        {
            public bool reset;
            public Vector3[] targetPoses;
            public DragInput[] touches;
            public float scaledDelta, admissionScale;
            public float[] hitUnscaledTimes, runnerUnscaledTimes;
            public double[] realtime;
        }
        [Serializable] private struct DragInput
        {
            public Vector2 start, end;
            public bool ended;
            public double releaseTime;
            internal BuiltInHeroOracle.Drag ToOracle() =>
                new BuiltInHeroOracle.Drag { Start = start, End = end, Ended = ended, ReleaseTime = releaseTime };
        }
        #pragma warning restore CS0649
    }
}
