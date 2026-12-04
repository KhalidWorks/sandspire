using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sandspire.Tests
{
    public sealed class BuiltInTraceTests
    {
        private const string EditorAssembly = ", Assembly-CSharp-Editor";
        private const string TestCommit = "0123456789abcdef0123456789abcdef01234567";
        private static Type EditorType(string name) => Type.GetType("Sandspire.Editor." + name + EditorAssembly, true);
        private static Type CaptureType => EditorType("BuiltInTraceCapture");
        private static Action<string> Capture =>
            (Action<string>)Entry(typeof(string)).CreateDelegate(typeof(Action<string>));
        private static MethodInfo Entry(params Type[] args) =>
            CaptureType.GetMethod("Capture", BindingFlags.Public | BindingFlags.Static, null, args, null);

        [Test]
        public void Baseline_MatchesPinnedBuiltIn() =>
            ((Action)EditorType("BuiltInTraceScenario").GetMethod("Preflight").CreateDelegate(typeof(Action)))();

        [Test]
        public void Capture_WritesCompleteTrace() => WithDirectory(dir =>
        {
            string json = ReadCapture(dir);
            var trace = JsonUtility.FromJson<Trace>(json);
            string recipePath = Path.Combine(Application.dataPath, "Tests/EditMode/BuiltInTraceInputs.json");
            string pinnedJson = File.ReadAllText(recipePath).Replace("\r\n", "\n");
            var pinned = JsonUtility.FromJson<Trace>(pinnedJson);
            Assert.That(trace.schemaVersion, Is.EqualTo(1));
            Assert.That(trace.environment.sourceCommit, Is.EqualTo(pinned.provenance.sourceCommit));
            Assert.That(trace.environment.observedTestedCommit, Is.EqualTo(pinned.provenance.observedTestedCommit));
            Assert.That((trace.environment.testedCommit, trace.environment.unityVersion),
                Is.EqualTo((Environment.GetEnvironmentVariable("SANDSPIRE_SHA"), Application.unityVersion)));
            Assert.That(trace.environment.unityRevision, Does.Contain("40e81493c67d"));
            Assert.That(trace.environment.editorPlatform, Is.EqualTo(Application.platform.ToString()));
            Assert.That(trace.environment.graphicsApi, Is.EqualTo(SystemInfo.graphicsDeviceType.ToString()));
            Assert.That((trace.environment.scriptingBackend, trace.environment.pipeline),
                Is.EqualTo(("Mono", "Built-in")));
            string inputs = pinnedJson.Substring(pinnedJson.IndexOf("  \"units\":", StringComparison.Ordinal));
            Assert.That(json, Does.Contain("\"recipe\":{\n" + inputs.TrimEnd()));
            Assert.That(json, Does.Not.Contain(dir));
            foreach (string required in RequiredFields.Split(' '))
                Assert.That(json, Does.Contain("\"" + required + "\""), required);
            Assert.That(trace.cases.Select(item => item.id), Is.EqualTo(pinned.cases.Select(item => item.id)));
            for (int i = 0; i < trace.cases.Length; i++)
                CheckOrder(trace.cases[i], pinned.cases[i]);
        });
        private const string RequiredFields =
            "headless batchMode architecture physics screen initial targetPoses touches scaledDelta admissionScale " +
            "entryScale exitScale exit targetsAlive position velocity state charges maxCharges " +
            "dashCount dashTimeLeft slashTimeLeft identity point normal segment vector landed targetAlive";
        private static void CheckOrder(Scenario actual, Scenario pinned)
        {
            Assert.That(actual.frames.Select(frame => frame.index),
                Is.EqualTo(Enumerable.Range(0, pinned.frames.Length)));
            for (int i = 0; i < actual.frames.Length; i++)
            {
                var frame = actual.frames[i];
                Assert.That(frame.admissionScale, Is.EqualTo(pinned.frames[i].admissionScale));
                Assert.That(frame.targetsAlive.Length, Is.EqualTo(3));
                Assert.That(frame.exit.kind, Is.EqualTo("FrameExit"));
                var steps = Steps(frame);
                Assert.That(steps.Length, Is.LessThanOrEqualTo(12));
                Assert.That(steps.Select(item => item.step), Is.EqualTo(Enumerable.Range(1, steps.Length)));
                CheckContacts(frame.observations);
            }
            var ordered = actual.frames.SelectMany(frame => frame.observations
                .Where(item => item.kind != "Response").Select(item => Key(frame.index, item))).ToArray();
            Assert.That(ordered, Is.EqualTo(OracleOrder(actual.id)));
        }
        private static void CheckContacts(Sample[] observations)
        {
            for (int i = 0; i < observations.Length; i++)
            {
                var contact = observations[i];
                if (contact.kind != "Contact") continue;
                Assert.That(i + 1, Is.LessThan(observations.Length));
                var response = observations[i + 1];
                Assert.That(Key(0, response), Is.EqualTo(
                    $"0/Response/{contact.identity}/{contact.step}/{contact.segment}"));
            }
            Assert.That(observations.Count(item => item.kind == "Response"),
                Is.EqualTo(observations.Count(item => item.kind == "Contact")));
        }
        private static string Key(int frame, Sample sample) =>
            $"{frame}/{sample.kind}/{sample.identity ?? ""}/{sample.step}/{sample.segment}";
        private static List<string> OracleOrder(string id)
        {
            var result = new List<string>();
            var replay = EditorType("BuiltInTraceScenario").GetMethod("Replay");
            var parameter = Expression.Parameter(replay.GetParameters()[1].ParameterType.GenericTypeArguments[0]);
            Action<object> append = item => result.Add(OracleKey(item));
            var call = Expression.Invoke(Expression.Constant(append), Expression.Convert(parameter, typeof(object)));
            replay.Invoke(null, new object[] { id, Expression.Lambda(call, parameter).Compile() });
            return result;
        }
        private static string OracleKey(object item)
        {
            int frame = (int)Field(item, "FrameIndex");
            object step = Field(item, "Step");
            if (step != null) return $"{frame}/Step//{Field(step, "Order")}/0";
            object contact = Field(item, "Contact");
            if (contact != null)
            {
                var order = ((int Step, int Segment))Field(contact, "Order");
                return $"{frame}/Contact/{Field(item, "ColliderId")}/{order.Step}/{order.Segment}";
            }
            return $"{frame}/{Field(item, "Event")}/{Field(item, "TargetId")}/0/0";
        }

        [Test]
        public void ChargeSpend_ConsumesOne()
        {
            var frames = ReplayCase("charge-spend").frames;
            var samples = frames[0].observations;
            var release = samples.Single(item => item.kind == "Dash");
            Assert.That(release.charges, Is.EqualTo(release.maxCharges - 1));
            Assert.That(samples.Select(item => item.kind).Take(2), Is.EqualTo(new[] { "Swipe", "Dash" }));
            Assert.That(Steps(frames[0]).Select(step => step.charges), Is.All.EqualTo(release.charges));
            Assert.That(Steps(frames[0]).Length, Is.EqualTo(12));
            Assert.That(Steps(frames[1]), Is.Empty);
        }

        [Test]
        public void Contact_ChangesMotion()
        {
            var samples = ReplayCase("swept-contact-response").frames.SelectMany(frame => frame.observations).ToArray();
            Assert.That(samples.Select(item => item.kind), Does.Contain("Swipe"));
            int index = Array.FindIndex(samples, item => item.kind == "Contact" && item.identity == "Room/WallR");
            Assert.That(index, Is.GreaterThan(0));
            var contact = samples[index];
            var response = samples[index + 1];
            Assert.That((response.kind, response.identity, response.step, response.segment),
                Is.EqualTo(("Response", contact.identity, contact.step, contact.segment)));
            var previous = samples.Take(index).Last(item => item.kind == "Step");
            var completed = samples.Skip(index + 1).First(item => item.kind == "Step");
            Assert.That(previous.velocity.x, Is.GreaterThan(0));
            Assert.That(response.velocity.x, Is.EqualTo(0).Within(0.001));
            Assert.That(completed.velocity, Is.EqualTo(response.velocity));
            Assert.That(completed.position.x, Is.GreaterThan(previous.position.x));
            Assert.That(contact.point.x, Is.GreaterThan(completed.position.x));
        }

        [Test]
        public void Kill_ChangesLivenessOnce()
        {
            var frame = ReplayCase("kill").frames.Single();
            var transitions = frame.observations.Where(item => item.kind == "Kill").ToArray();
            Assert.That(transitions.Select(item => item.identity), Is.EqualTo(new[] { "Target1" }));
            Assert.That(transitions[0].targetAlive, Is.False);
            Assert.That(frame.targetsAlive, Is.EqualTo(new[] { false, true, true }));
        }

        [Test]
        public void Refund_ClampsAtCap()
        {
            var frame = ReplayCase("refund-at-cap").frames[0];
            var changes = frame.observations.Where(item => item.kind == "Hit" || item.kind == "Kill").ToArray();
            Assert.That(changes.Select(item => item.kind), Is.EqualTo("Kill Hit Kill Hit Kill Hit".Split(' ')));
            Assert.That(changes.Select(item => item.identity),
                Is.EqualTo("Target3 Target3 Target2 Target2 Target1 Target1".Split(' ')));
            int cap = frame.exit.maxCharges;
            Assert.That(changes.Select(item => item.charges), Is.EqualTo(new[] { cap - 1, cap, cap, cap, cap, cap }));
        }

        [Test]
        public void StoppedSwipe_PreservesLegacyOrder()
        {
            var frames = ReplayCase("swipe-during-hit-stop").frames;
            Assert.That((frames[0].entryScale, frames[0].exitScale), Is.EqualTo((1f, 0.05f)));
            var stopped = frames[1];
            Assert.That(stopped.observations.Select(item => item.kind), Is.EqualTo(new[] { "Swipe", "Dash" }));
            Assert.That(stopped.observations[1].scale, Is.EqualTo(stopped.entryScale));
            Assert.That(stopped.observations[1].charges, Is.EqualTo(frames[0].exit.charges - 1));
            Assert.That((stopped.admissionScale, stopped.exitScale), Is.EqualTo((0.05f, 0.05f)));
            Assert.That(frames[2].observations, Is.Empty);
            Assert.That((frames[2].admissionScale, frames[2].exitScale), Is.EqualTo((0.05f, 1f)));
            Assert.That(frames[3].admissionScale, Is.EqualTo(1));
            Assert.That(Steps(frames[3])[0].dashCount, Is.EqualTo(stopped.exit.dashCount));
            Assert.That(Steps(frames[3])[0].velocity.x, Is.GreaterThan(0));
        }

        [Test]
        public void Capture_ReplaysDeterministically() => WithDirectory(dir =>
        {
            string first = Path.Combine(dir, "first.json");
            string second = Path.Combine(dir, "second.json");
            Capture(first);
            Capture(second);
            Assert.That(File.ReadAllBytes(second), Is.EqualTo(File.ReadAllBytes(first)));
        });

        [Test]
        public void Capture_RestoresStateOnFailure() => WithDirectory(dir =>
        {
            var setup = SceneSnapshot();
            var state = GlobalState();
            string path = Path.Combine(dir, "failed.json");
            var capture = (Action<string, Action<string, Scene>, Action<Func<int>>>)CaptureType
                .GetMethod("CaptureWithReplayHooks").CreateDelegate(
                    typeof(Action<string, Action<string, Scene>, Action<Func<int>>>));
            Scene room = default;
            GameObject[] roots = null;
            int? forwarded = null;
            var failure = new IOException("Induced failure after isolated replay setup");
            void Fail(string id, Scene scene)
            {
                if (id != "swept-contact-response") return;
                room = scene;
                roots = room.GetRootGameObjects();
                Assert.That(roots, Is.Not.Empty);
                Assert.That(room.GetPhysicsScene(), Is.Not.EqualTo(Physics.defaultPhysicsScene));
                Assert.That(Directory.GetFiles(dir).Length, Is.EqualTo(1));
                throw failure;
            }
            var cleanup = new IOException("Induced failure after replay subscriptions were detached");
            var thrown = Assert.Throws<IOException>(() => capture(path, Fail, replay =>
            {
                forwarded = replay();
                throw cleanup;
            }));
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(thrown.Data["ReplayCleanupFailure"], Is.SameAs(cleanup));
            Assert.That(forwarded, Is.Zero);
            Assert.That((room.IsValid(), roots.All(root => root == null)), Is.EqualTo((false, true)));
            Assert.That(SceneSnapshot(), Is.EqualTo(setup));
            Assert.That(GlobalState(), Is.EqualTo(state));
            Assert.That(Directory.GetFileSystemEntries(dir), Is.Empty);
        });
        [Test]
        public void Capture_UsesExactEditorEntryPoint()
        {
            Assert.That(CaptureType.AssemblyQualifiedName.Split(',').Take(2).Select(part => part.Trim()),
                Is.EqualTo(new[] { "Sandspire.Editor.BuiltInTraceCapture", "Assembly-CSharp-Editor" }));
            Assert.That(new[] { Entry(), Entry(typeof(string)) }.Select(method => method?.ReturnType),
                Is.All.EqualTo(typeof(void)));
            Assert.Throws<ArgumentException>(() => Capture(""));
            Assert.Throws<ArgumentException>(() => Capture(Path.Combine(Application.dataPath, "..", "trace.json")));
            Assert.That(GetType().Assembly.GetReferencedAssemblies().Select(item => item.Name),
                Does.Not.Contain("Assembly-CSharp-Editor"));
        }

        [Test]
        public void Capture_RejectsMissingOrInvalidSha() => WithDirectory(dir =>
        {
            foreach (string value in new[] { null, new string('g', 40), "1234" })
            {
                Environment.SetEnvironmentVariable("SANDSPIRE_SHA", value);
                var failure = Assert.Throws<ArgumentException>(() => Capture(Path.Combine(dir, "invalid.json")));
                Assert.That(failure.Message, Does.Contain("40-character hexadecimal SHA").And.Contain("SANDSPIRE_SHA"));
                Assert.That(Directory.GetFileSystemEntries(dir), Is.Empty);
            }
        });
        private static object Field(object instance, string name) =>
            instance.GetType().GetField(name).GetValue(instance);
        private static object GlobalState() => (
            Time.timeScale, Time.fixedDeltaTime, Time.maximumDeltaTime, Time.maximumParticleDeltaTime,
            JsonUtility.ToJson(UnityEngine.Random.state), Physics.simulationMode, Physics.gravity,
            Physics.defaultContactOffset, Physics.queriesHitBackfaces, Physics.queriesHitTriggers,
            typeof(Physics).GetProperty("autoSyncTransforms").GetValue(null));
        private static Scenario ReplayCase(string id) => WithDirectory<Scenario>(dir =>
            JsonUtility.FromJson<Trace>(ReadCapture(dir)).cases.Single(item => item.id == id));
        private static Sample[] Steps(Frame frame) => frame.observations.Where(item => item.kind == "Step").ToArray();
        private static void WithDirectory(Action<string> action) =>
            WithDirectory(dir => { action(dir); return true; });
        private static T WithDirectory<T>(Func<string, T> action)
        {
            string dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(dir);
            string previous = Environment.GetEnvironmentVariable("SANDSPIRE_SHA");
            try
            {
                Environment.SetEnvironmentVariable("SANDSPIRE_SHA", previous ?? TestCommit);
                return action(dir);
            }
            finally
            {
                Environment.SetEnvironmentVariable("SANDSPIRE_SHA", previous);
                Directory.Delete(dir, true);
            }
        }
        private static string ReadCapture(string dir)
        {
            string path = Path.Combine(dir, "trace.json");
            Capture(path);
            Assert.That(Directory.GetFiles(dir), Is.EqualTo(new[] { path }));
            return File.ReadAllText(path);
        }
        private static object SceneSnapshot() => (
            SceneManager.GetActiveScene().handle, EditorSceneManager.previewSceneCount,
            string.Join("\n", EditorSceneManager.GetSceneManagerSetup()
                .Select(scene => $"{scene.path}|{scene.isLoaded}|{scene.isActive}")));

        #pragma warning disable CS0649 // PR-008ABC: Deserialize the acceptance test DTOs.
        [Serializable] private sealed class Trace
        {
            public int schemaVersion;
            public Metadata environment, provenance;
            public Scenario[] cases;
        }
        [Serializable] private sealed class Metadata
        {
            public string sourceCommit, observedTestedCommit, testedCommit, unityVersion, unityRevision;
            public string editorPlatform, scriptingBackend, graphicsApi, pipeline;
        }
        [Serializable] private sealed class Scenario { public string id; public Frame[] frames; }
        [Serializable] private sealed class Frame
        {
            public int index;
            public float entryScale, admissionScale, exitScale;
            public Sample[] observations;
            public bool[] targetsAlive;
            public Sample exit;
        }
        [Serializable] private sealed class Sample
        {
            public string kind, identity;
            public int step, segment, charges, maxCharges, dashCount;
            public Vector3 position, point;
            public Vector2 velocity;
            public float scale;
            public bool targetAlive;
        }
        #pragma warning restore CS0649
    }
}
