using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static System.Linq.Expressions.Expression;
using NUnit.Framework;
using Sandspire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sandspire.Tests {
    public sealed class BuiltInOracleObservationTests {
        private const BindingFlags PublicMembers =
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        private const float Step = 1f / 120f;
        private static Type Hero => Type.GetType("Sandspire.Editor.BuiltInHeroOracle, Assembly-CSharp-Editor");
        private static Type Sample(string name) =>
            Hero.Assembly.GetType("Sandspire.Editor.BuiltInOracleObservations+" + name);
        private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name).GetValue(o);
        private static T Prop<T>(object o, string name) => (T)o.GetType().GetProperty(name).GetValue(o);
        private static object Call(object o, string name, Type result, params object[] args) {
            var method = o.GetType().GetMethod(name, args.Select(a => a.GetType()).ToArray());
            Assert.That(method?.ReturnType, Is.EqualTo(result), name);
            return method.Invoke(o, args);
        }
        private static void Listen(object hero, string name, Action<object[]> sink, params Type[] types) {
            var args = types.Select(t => Parameter(t)).ToArray();
            var boxed = NewArrayInit(typeof(object), args.Select(a => Convert(a, typeof(object))));
            Hero.GetEvent(name).AddEventHandler(hero, Lambda(Invoke(Constant(sink), boxed), args).Compile());
        }
        private static void Replay(Action<object> run) =>
            ((Action<bool, Action<object>>)Hero.GetMethod("RunAscent",
                new[] { typeof(bool), typeof(Action<>).MakeGenericType(Hero) })
                .CreateDelegate(typeof(Action<bool, Action<object>>)))(false, run);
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
            Call(hero, "Update", typeof(void), Make("Frame", ("Touches", drags),
                ("ScreenSize", Clock("screen", new Vector2Int(1000, 1000))), ("ScaledDelta", Clock("delta", dt)),
                ("UnscaledTime", Clock("unscaled", 2f)), ("Realtime", Clock("realtime", 1.5d))));
        }
        [Test]
        public void Observations_ReportCompletedStepsInOrder() => Replay(hero => {
            var steps = new List<object>();
            Listen(hero, "StepCompleted", a => steps.Add(a[0]), Sample("Step"));
            Update(hero, Step * 0.5f, null);
            Assert.That(steps, Is.Empty);
            Update(hero, Step * 2f, null, Vector2.up * 100f);
            Assert.That(steps.Select(s => Field<int>(s, "Order")), Is.EqualTo(new[] { 1, 2 }));
            Assert.That((Field<HeroState>(steps[0], "State"), Field<int>(steps[0], "Charges"),
                Field<Vector2>(steps[0], "Velocity")), Is.EqualTo((HeroState.Dash, 1, Vector2.up * 26f)));
            Assert.That(Field<Vector3>(steps[1], "Position"), Is.EqualTo(Prop<Vector3>(hero, "Position")));
            Update(hero, Step * 15.25f, null);
            Assert.That(steps.Skip(2).Select(s => Field<int>(s, "Order")), Is.EqualTo(Enumerable.Range(1, 12)));
            Update(hero, Step * 0.75f, null);
            Assert.That(steps.Count, Is.EqualTo(14));
        });
        [TestCase(false), TestCase(true)]
        public void Observations_ReportContactsAndResponsesInOrder(bool landed) => Replay(hero => {
            var samples = new List<object>();
            Listen(hero, "ContactResolved", a => samples.Add(a[0]), Sample("ContactResponse"));
            Listen(hero, "StepCompleted", a => samples.Add(a[0]), Sample("Step"));
            var property = Hero.GetProperty("ReplayScene", BindingFlags.Instance | BindingFlags.NonPublic);
            var room = (Scene)property.GetValue(hero);
            foreach (var obj in room.GetRootGameObjects()) obj.SetActive(false);
            var boxHit = new GameObject("Observation surface").AddComponent<BoxCollider>();
            SceneManager.MoveGameObjectToScene(boxHit.gameObject, room);
            var center = Prop<Vector3>(hero, "Position") + Vector3.up * 0.9f;
            boxHit.transform.SetPositionAndRotation(center + (landed ? Vector3.down : Vector3.right) * 0.57f,
                Quaternion.Euler(0, 15, landed ? -90 : 0));
            boxHit.size = new Vector3(0.1f, 10, 10); Physics.SyncTransforms();
            var dir = new Vector3(1, landed ? -1 : 1, 0).normalized;
            Assert.That(room.GetPhysicsScene().SphereCast(center, 0.45f, dir, out var hit, 26f * Step + 0.02f));
            Update(hero, Step, null, (Vector2)dir * 100f);
            Assert.That(samples.Select(s => s.GetType()),
                Is.EqualTo(new[] { Sample("ContactResponse"), Sample("Step") }));
            Assert.That(Field<EntityId>(samples[0], "ColliderId"), Is.EqualTo(boxHit.GetEntityId()));
            Assert.That(Field<bool>(samples[0], "Landed"), Is.EqualTo(landed));
            Assert.That(Vector3.Distance(Field<Vector3>(samples[0], "HitPoint"), hit.point), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(Field<Vector3>(samples[0], "RawNormal"), hit.normal), Is.LessThan(1e-4f));
            var remainder = Vector3.up * (landed ? 0 : dir.y * (26f * Step - hit.distance + 0.02f));
            Assert.That(Vector3.Distance(Field<Vector3>(samples[0], "Remainder"), remainder), Is.LessThan(1e-4f));
            var velocity = Vector2.up * (landed ? 0 : 26 * dir.y);
            Assert.That(Vector2.Distance(Field<Vector2>(samples[0], "Velocity"), velocity), Is.LessThan(1e-4f));
        });
        [Test]
        public void Observations_PreserveOracleBehavior() {
            var (baseline, observed) = (new List<object>(), new List<object>());
            Replay(hero => Parity(hero, baseline, false));
            Replay(hero => Parity(hero, observed, true));
            Assert.That(observed, Is.EqualTo(baseline));
            Assert.That(baseline.OfType<string>(), Is.EqualTo(("screen Swipe TooShort Swipe Dash realtime " +
                "Swipe Dash realtime Swipe Rejected delta " +
                "Kill Hit unscaled Kill Hit unscaled Kill Hit unscaled Clear render early due").Split(' ')));
            Assert.That(baseline.OfType<int>().Where(i => i >= 0), Is.EqualTo(new[] { 2, 2, 1, 1, 0, 0 }));
            Assert.That(baseline.OfType<float>(), Is.EqualTo(new[] { 0.05f, 0.05f, 1f }));
            Assert.That(baseline, Does.Contain((2, true, false, false, false)));
        }
        private static void Parity(object hero, List<object> log, bool enabled) {
            if (enabled)
                foreach (var name in new[] { "ContactResolved", "StepCompleted" })
                    Listen(hero, name, _ => { }, Hero.GetEvent(name).EventHandlerType.GenericTypeArguments);
            Listen(hero, "Observed", a => log.AddRange(new[] { a[0].ToString(), a[1], a[2] }),
                Hero.GetNestedType("Event"), typeof(int), typeof(Vector2));
            Listen(hero, "Interpolated", a => log.Add(a[0]), typeof(Vector3));
            Listen(hero, "Latency", a => log.Add((a[0], a[1])), typeof(float), typeof(float));
            for (int i = 0; i < 3; i++) Call(hero, "SetTargetPosition", typeof(void), i, Vector3.up);
            Update(hero, Step * 1.5f, log.Add, Vector2.up, Vector2.up * 100f, Vector2.up * 90f, Vector2.right * 80f);
            var model = Prop<DashModel>(hero, "Model");
            bool Alive(int i) => (bool)Call(hero, "TargetAlive", typeof(bool), i);
            log.Add((Prop<Vector3>(hero, "Position"), model.Velocity));
            log.Add((model.Charges, Prop<bool>(hero, "Cleared"), Alive(0), Alive(1), Alive(2)));
            Call(hero, "EndFrame", typeof(void), (Func<double>)(() => { log.Add("render"); return 3d; }));
            var stop = Prop<object>(hero, "HitStop");
            foreach (var (name, time) in new[] { ("early", 2f), ("due", 3f) }) {
                log.Add(Prop<float>(stop, "TimeScale"));
                Call(stop, "Update", typeof(void), (Func<float>)(() => { log.Add(name); return time; }));
            }
            log.Add(Prop<float>(stop, "TimeScale"));
        }
        [Test]
        public void ObservationBoundary_IsEditorOnly() {
            Assert.That(GetType().Assembly.GetName().Name, Is.EqualTo("Sandspire.Tests.EditMode"));
            Assert.That(GetType().Assembly.GetReferencedAssemblies().All(a => a.Name != "Assembly-CSharp-Editor"));
            Assert.That(Sample("Step").DeclaringType.GetMembers(PublicMembers).Select(m => m.Name),
                Is.EquivalentTo(new[] { "Step", "ContactResponse" }));
            Snapshot("Step", "StepCompleted", "Order PreviousPosition Position Velocity State Charges MaxCharges " +
                "DashCount UnlimitedCharges DashTimeLeft SlashTimeLeft", typeof(int), typeof(Vector3), typeof(Vector3),
                typeof(Vector2), typeof(HeroState), typeof(int), typeof(int), typeof(int), typeof(bool), typeof(float),
                typeof(float));
            Snapshot("ContactResponse", "ContactResolved", "ColliderId HitPoint RawNormal Landed Remainder Velocity",
                typeof(EntityId), typeof(Vector3), typeof(Vector3), typeof(bool), typeof(Vector3), typeof(Vector2));
        }
        private static void Snapshot(string name, string evt, string names, params Type[] types) {
            var type = Sample(name);
            Assert.That(type.IsValueType && type.IsNestedPublic && type.Assembly == Hero.Assembly);
            Assert.That(type.IsDefined(typeof(System.Runtime.CompilerServices.IsReadOnlyAttribute), false));
            Assert.That(Hero.GetEvent(evt)?.EventHandlerType, Is.EqualTo(typeof(Action<>).MakeGenericType(type)));
            var fields = type.GetMembers(PublicMembers).OrderBy(m => m.MetadataToken).Cast<FieldInfo>().ToArray();
            Assert.That(fields.Select(f => f.Name), Is.EqualTo(names.Split(' ')));
            Assert.That(fields.Select(f => f.IsInitOnly && !f.IsStatic ? f.FieldType : null), Is.EqualTo(types));
        }
    }
}
