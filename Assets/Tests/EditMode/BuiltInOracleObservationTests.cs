using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static System.Linq.Expressions.Expression;
using NUnit.Framework;
using Sandspire.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sandspire.Tests {
    public sealed class BuiltInOracleObservationTests {
        private const float Step = 1f / 120f;
        private static Type Hero => Type.GetType("Sandspire.Editor.BuiltInHeroOracle, Assembly-CSharp-Editor");
        private static Type Sample(string name) =>
            Hero.Assembly.GetType("Sandspire.Editor.BuiltInOracleObservations+" + name);
        private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name).GetValue(o);
        private static T Prop<T>(object o, string name, BindingFlags visibility = BindingFlags.Public) =>
            (T)o.GetType().GetProperty(name, BindingFlags.Instance | visibility).GetValue(o);
        private static object Call(object o, string name, params object[] args) =>
            o.GetType().GetMethod(name, args.Select(a => a.GetType()).ToArray()).Invoke(o, args);
        private static void Listen(object hero, string name, Action<object[]> sink) {
            var evt = Hero.GetEvent(name);
            var args = evt.EventHandlerType.GenericTypeArguments.Select(t => Parameter(t)).ToArray();
            var boxed = NewArrayInit(typeof(object), args.Select(a => Convert(a, typeof(object))));
            evt.AddEventHandler(hero, Lambda(Invoke(Constant(sink), boxed), args).Compile());
        }
        private static void Replay(Action<object> run, bool relocated = false) =>
            ((Action<bool, Action<object>>)Hero.GetMethod("RunAscent",
                new[] { typeof(bool), typeof(Action<>).MakeGenericType(Hero) })
                .CreateDelegate(typeof(Action<bool, Action<object>>)))(relocated, run);
        private static object Make(string type, params (string Name, object Value)[] fields) {
            var value = Activator.CreateInstance(Hero.GetNestedType(type));
            foreach (var (name, fieldValue) in fields) value.GetType().GetField(name).SetValue(value, fieldValue);
            return value;
        }
        private static void Update(object hero, float dt, Action<string> log, params Vector2[] swipes) {
            Func<T> Clock<T>(string name, T value) => () => { log?.Invoke(name); return value; };
            var drags = Array.CreateInstance(Hero.GetNestedType("Drag"), swipes.Length);
            for (int i = 0; i < swipes.Length; i++)
                drags.SetValue(Make("Drag", ("End", swipes[i]), ("Ended", true), ("ReleaseTime", 1d)), i);
            Call(hero, "Update", Make("Frame", ("Touches", drags),
                ("ScreenSize", Clock("screen", new Vector2Int(1000, 1000))), ("ScaledDelta", Clock("delta", dt)),
                ("UnscaledTime", Clock("unscaled", 2f)), ("Realtime", Clock("realtime", 1.5d))));
        }
        [Test]
        public void Observations_ReportCompletedStepsInOrder() => Replay(hero => {
            var steps = new List<object>();
            Listen(hero, "StepCompleted", a => steps.Add(a[0]));
            Update(hero, Step * 0.5f, null); Assert.That(steps, Is.Empty);
            Update(hero, Step * 2f, null, Vector2.up * 100f);
            Assert.That(steps.Select(s => Field<int>(s, "Order")), Is.EqualTo(new[] { 1, 2 }));
            Assert.That((Field<HeroState>(steps[0], "State"), Field<int>(steps[0], "Charges"),
                Field<Vector2>(steps[0], "Velocity")), Is.EqualTo((HeroState.Dash, 1, Vector2.up * 26f)));
            Assert.That(Field<Vector3>(steps[1], "Position"), Is.EqualTo(Prop<Vector3>(hero, "Position")));
            Update(hero, Step * 15.25f, null);
            Assert.That(steps.Skip(2).Select(s => Field<int>(s, "Order")), Is.EqualTo(Enumerable.Range(1, 12)));
            foreach (float dt in new[] { 0f, Step * 0.75f }) Update(hero, dt, null);
            Assert.That(steps.Count, Is.EqualTo(14));
        });
        [TestCase(false), TestCase(true)]
        public void Observations_ReportContactsAndResponsesInOrder(bool landed) => Replay(hero => {
            var samples = new List<object>();
            foreach (var evt in new[] { "ContactResolved", "StepCompleted" }) Listen(hero, evt, a => samples.Add(a[0]));
            var room = Prop<Scene>(hero, "ReplayScene", BindingFlags.NonPublic);
            foreach (var obj in room.GetRootGameObjects()) obj.SetActive(false);
            var boxHit = new GameObject("Surface").AddComponent<BoxCollider>();
            SceneManager.MoveGameObjectToScene(boxHit.gameObject, room);
            var center = Prop<Vector3>(hero, "Position") + Vector3.up * 0.9f;
            boxHit.transform.SetPositionAndRotation(center + (landed ? Vector3.down : Vector3.right) * 0.71f,
                Quaternion.Euler(0, 15, landed ? -90 : 0));
            boxHit.size = new Vector3(0.1f, 10, 10); Physics.SyncTransforms();
            var dir = new Vector3(1, landed ? -1 : 1, 0).normalized;
            Assert.That(room.GetPhysicsScene().SphereCast(
                center + dir * (26f * Step), 0.45f, dir, out var hit, 26f * Step + 0.02f));
            Update(hero, Step * 2f, null, (Vector2)dir * 100f);
            Assert.That(samples.Select(s => s.GetType().Name), Is.EqualTo(new[] { "Step", "ContactResponse", "Step" }));
            var contact = samples[1]; Near("HitPoint", hit.point); Near("RawNormal", hit.normal);
            Assert.That((Field<EntityId>(contact, "ColliderId"), Field<bool>(contact, "Landed"),
                Field<(int, int)>(contact, "Order")), Is.EqualTo((boxHit.GetEntityId(), landed, (2, 1))));
            Near("Remainder", Vector3.up * (landed ? 0 : dir.y * (26f * Step - hit.distance + 0.02f)));
            Assert.That(Vector2.Distance(Field<Vector2>(contact, "Velocity"),
                Vector2.up * (landed ? 0 : 26 * dir.y)), Is.LessThan(1e-4f));
            void Near(string field, Vector3 expected) =>
                Assert.That(Vector3.Distance(Field<Vector3>(contact, field), expected), Is.LessThan(1e-4f), field);
        });
        [Test]
        public void Observations_PreserveOracleBehavior() {
            var baseline = new List<object>(); var observed = new List<object>();
            Replay(hero => Parity(hero, baseline, false)); Replay(hero => Parity(hero, observed, true));
            Assert.That(observed, Is.EqualTo(baseline));
            Assert.That(baseline.OfType<string>(), Is.EqualTo(("screen Swipe TooShort Swipe Dash realtime " +
                "Swipe Dash realtime Swipe Rejected delta Kill Hit unscaled Kill Hit unscaled Kill Hit unscaled " +
                "Clear render early due Reset screen delta").Split(' ')));
            Assert.That(baseline.OfType<int>().Where(i => i >= 0), Is.EqualTo(new[] { 2, 2, 1, 1, 0, 0 }));
            Assert.That(baseline.OfType<float>(), Is.EqualTo(new[] { 0.05f, 0.05f, 1f }));
            Assert.That(baseline,
                Is.SupersetOf(new[] { (2, true, false, false, false), (2, false, true, true, true) }));
        }
        private static void Parity(object hero, List<object> log, bool enabled) {
            if (enabled) { Listen(hero, "ContactResolved", _ => { }); Listen(hero, "StepCompleted", _ => { }); }
            Listen(hero, "Observed", a => log.AddRange(new[] { a[0].ToString(), a[1], a[2] }));
            Listen(hero, "Interpolated", a => log.Add(a[0])); Listen(hero, "Latency", a => log.Add((a[0], a[1])));
            for (int i = 0; i < 3; i++) Call(hero, "SetTargetPosition", i, Vector3.up);
            Update(hero, Step * 2.5f, log.Add, Vector2.up, Vector2.up * 100f, Vector2.up * 90f, Vector2.right * 80f);
            Capture();
            Call(hero, "EndFrame", (Func<double>)(() => { log.Add("render"); return 3d; }));
            var stop = Prop<object>(hero, "HitStop");
            foreach (var (name, time) in new[] { ("early", 2f), ("due", 3f) }) {
                log.Add(Prop<float>(stop, "TimeScale"));
                Call(stop, "Update", (Func<float>)(() => { log.Add(name); return time; }));
            }
            log.Add(Prop<float>(stop, "TimeScale"));
            Call(hero, "ResetHero"); Update(hero, 0f, log.Add); Capture();
            void Capture() {
                var model = Prop<DashModel>(hero, "Model");
                bool Alive(int i) => (bool)Call(hero, "TargetAlive", i);
                log.Add((Prop<Vector3>(hero, "Position"), model.State, model.Velocity));
                log.Add((model.Charges, Prop<bool>(hero, "Cleared"), Alive(0), Alive(1), Alive(2)));
            }
        }
        [TestCase(false, "Step", "StepCompleted", "Order:Int32 PreviousPosition:Vector3 Position:Vector3 " +
            "Velocity:Vector2 State:HeroState Charges:Int32 MaxCharges:Int32 DashCount:Int32 " +
            "UnlimitedCharges:Boolean DashTimeLeft:Single SlashTimeLeft:Single")]
        [TestCase(true, "ContactResponse", "ContactResolved", "Order:ValueTuple`2 ColliderId:EntityId " +
            "HitPoint:Vector3 RawNormal:Vector3 Landed:Boolean Remainder:Vector3 Velocity:Vector2")]
        public void ObservationBoundary_IsEditorOnly(bool fail, string name, string evt, string fields) {
            Assert.That(GetType().Assembly.GetReferencedAssemblies().All(a => a.Name != "Assembly-CSharp-Editor"));
            Assert.That(Hero.GetMethod("Update", new[] { Hero.GetNestedType("Frame") }).ReturnType == typeof(void));
            var type = Sample(name);
            Assert.That(type.IsNestedPublic && type.IsValueType &&
                type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute)));
            Assert.That(Hero.GetEvent(evt).EventHandlerType, Is.EqualTo(typeof(Action<>).MakeGenericType(type)));
            Assert.That(type.GetFields().OrderBy(f => f.MetadataToken).Select(f =>
                f.IsInitOnly && !f.IsStatic ? $"{f.Name}:{f.FieldType.Name}" : null), Is.EqualTo(fields.Split(' ')));
            var before = (SceneManager.GetActiveScene(), EditorSceneManager.previewSceneCount);
            Assert.Throws<System.IO.InvalidDataException>(() => Replay(_ => Assert.Fail(), true));
            Scene room = default;
            void Inspect(object hero) {
                room = Prop<Scene>(hero, "ReplayScene", BindingFlags.NonPublic);
                Assert.That(room.GetPhysicsScene() != Physics.defaultPhysicsScene &&
                    room.GetRootGameObjects().Any(o => o.scene == room && o.GetComponent<BoxCollider>()));
                if (fail) throw new InvalidOperationException("Induced replay failure");
            }
            if (fail) Assert.Throws<InvalidOperationException>(() => Replay(Inspect)); else Replay(Inspect);
            Assert.That((room.IsValid(), SceneManager.GetActiveScene(), EditorSceneManager.previewSceneCount),
                Is.EqualTo((false, before.Item1, before.Item2)));
        }
    }
}
