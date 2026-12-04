using System;
using System.Collections.Generic;
using System.Linq;
using static System.Linq.Expressions.Expression;
using NUnit.Framework;
using Sandspire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Sandspire.Tests
{
    public sealed class BuiltInOracleObservationTests
    {
        private const string AssemblyName = "Assembly-CSharp-Editor";
        private const float Step = 1f / 120f;
        private static Type Editor(string name) => Type.GetType($"Sandspire.Editor.{name}, {AssemblyName}", true);
        private static Type Hero => Editor("BuiltInHeroOracle");
        private static Type Nested(string name) => Hero.GetNestedType(name);
        private static Type Sample(string name) => Editor("BuiltInOracleObservations+" + name);
        private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name).GetValue(o);
        private static T Prop<T>(object o, string name) => (T)o.GetType().GetProperty(name).GetValue(o);
        private static object Call(object o, string name, Type result, params object[] args)
        {
            var method = o.GetType().GetMethod(name, args.Select(a => a.GetType()).ToArray());
            Assert.That(method?.ReturnType, Is.EqualTo(result), name);
            return method.Invoke(o, args);
        }
        private static Delegate Bind(Action<object[]> sink, params Type[] types)
        {
            var args = types.Select(t => Parameter(t)).ToArray();
            return Lambda(Invoke(Constant(sink), NewArrayInit(typeof(object),
                args.Select(a => Convert(a, typeof(object))))), args).Compile();
        }
        private static void Listen(object hero, string name, Action<object[]> sink, params Type[] types)
        {
            var handler = Bind(sink, types);
            Assert.That(Hero.GetEvent(name)?.EventHandlerType, Is.EqualTo(handler.GetType()), name);
            Hero.GetEvent(name).AddEventHandler(hero, handler);
        }
        private static void Replay(Action<object> run) =>
            Hero.GetMethod("RunAscent", new[] { typeof(bool), typeof(Action<>).MakeGenericType(Hero) })
                .Invoke(null, new object[] { false, run });
        private static object Make(string type, params (string Name, object Value)[] fields)
        {
            var value = Activator.CreateInstance(Nested(type));
            foreach (var field in fields) value.GetType().GetField(field.Name).SetValue(value, field.Value);
            return value;
        }
        private static void Update(object hero, float dt, Action<string> log, params Vector2[] swipes)
        {
            Func<T> Clock<T>(string name, T value) => () => { log(name); return value; };
            var drags = Array.CreateInstance(Nested("Drag"), swipes.Length);
            for (int i = 0; i < swipes.Length; i++)
                drags.SetValue(Make("Drag", ("End", swipes[i]), ("Ended", true), ("ReleaseTime", 1d)), i);
            Call(hero, "Update", typeof(void), Make("Frame", ("Touches", drags),
                ("ScreenSize", Clock("screen", new Vector2Int(1000, 1000))), ("ScaledDelta", Clock("delta", dt)),
                ("UnscaledTime", Clock("unscaled", 2f)), ("Realtime", Clock("realtime", 1.5d))));
        }
        [Test]
        public void Observations_ReportCompletedStepsInOrder() => Replay(hero =>
        {
            var steps = new List<object>();
            Listen(hero, "StepCompleted", a => steps.Add(a[0]), Sample("Step"));
            Update(hero, Step * 0.5f, _ => { });
            Assert.That(steps, Is.Empty);
            Update(hero, Step * 2f, _ => { }, Vector2.up * 100f);
            Assert.That(steps.Select(s => Field<int>(s, "Order")), Is.EqualTo(new[] { 1, 2 }));
            Assert.That((Field<HeroState>(steps[0], "State"), Field<int>(steps[0], "Charges"),
                Field<Vector2>(steps[0], "Velocity")), Is.EqualTo((HeroState.Dash, 1, Vector2.up * 26f)));
            Assert.That(Field<Vector3>(steps[1], "Position"), Is.EqualTo(Prop<Vector3>(hero, "Position")));
            steps.Clear();
            Update(hero, Step * 15.25f, _ => { });
            Assert.That(steps.Select(s => Field<int>(s, "Order")), Is.EqualTo(Enumerable.Range(1, 12)));
            steps.Clear();
            Update(hero, Step * 0.75f, _ => { });
            Assert.That(steps, Is.Empty);
        });
        [Test]
        public void Observations_ReportContactsAndResponsesInOrder() => Replay(hero =>
        {
            var samples = new List<object>();
            Listen(hero, "ContactResolved", a => samples.Add(a[0]), Sample("ContactResponse"));
            Listen(hero, "StepCompleted", a => samples.Add(a[0]), Sample("Step"));
            var room = SceneManager.GetActiveScene();
            foreach (var box in room.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<BoxCollider>()))
                box.enabled = false;
            var center = Vector3.up * 0.9f;
            var wall = new GameObject("Observation wall").AddComponent<BoxCollider>();
            wall.transform.SetPositionAndRotation(center + Vector3.right * 0.57f, Quaternion.Euler(0, 15, 0));
            wall.size = new Vector3(0.1f, 10, 10);
            Physics.SyncTransforms();
            var dir = new Vector3(1, 1, 0).normalized;
            Assert.That(room.GetPhysicsScene().SphereCast(center, 0.45f, dir, out var hit, 26f * Step + 0.02f));
            Update(hero, Step, _ => { }, new Vector2(100, 100));
            Assert.That(samples.Select(s => s.GetType().Name), Is.EqualTo(new[] { "ContactResponse", "Step" }));
            var c = samples[0];
            Assert.That(Field<EntityId>(c, "ColliderId").Equals(wall.GetEntityId()) && !Field<bool>(c, "Landed"));
            Assert.That(Field<Vector3>(c, "HitPoint") == hit.point && Field<Vector3>(c, "RawNormal") == hit.normal);
            var rest = Vector3.up * (dir.y * (26f * Step - hit.distance + 0.02f));
            Assert.That(Vector3.Distance(Field<Vector3>(c, "Remainder"), rest), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(Field<Vector2>(c, "Velocity"), Vector2.up * (26 * dir.y)), Is.LessThan(1e-4f));
        });
        [Test]
        public void Observations_PreserveOracleBehavior()
        {
            var baseline = new List<object>();
            var observed = new List<object>();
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
        private static void Parity(object hero, List<object> log, bool enabled)
        {
            if (enabled)
                foreach (var (evt, type) in new[] { ("StepCompleted", "Step"), ("ContactResolved", "ContactResponse") })
                    Listen(hero, evt, _ => { }, Sample(type));
            Listen(hero, "Observed", a => log.AddRange(new[] { a[0].ToString(), a[1], a[2] }),
                Nested("Event"), typeof(int), typeof(Vector2));
            Listen(hero, "Interpolated", a => log.Add(a[0]), typeof(Vector3));
            Listen(hero, "Latency", a => log.Add((a[0], a[1])), typeof(float), typeof(float));
            for (int i = 0; i < 3; i++) Call(hero, "SetTargetPosition", typeof(void), i, Vector3.up);
            Update(hero, Step * 1.5f, log.Add, Vector2.up, Vector2.up * 100f, Vector2.up * 90f, Vector2.right * 80f);
            var model = Prop<DashModel>(hero, "Model");
            log.Add((Prop<Vector3>(hero, "Position"), model.Velocity));
            bool Alive(int i) => (bool)Call(hero, "TargetAlive", typeof(bool), i);
            log.Add((model.Charges, Prop<bool>(hero, "Cleared"), Alive(0), Alive(1), Alive(2)));
            Call(hero, "EndFrame", typeof(void), (Func<double>)(() => { log.Add("render"); return 3d; }));
            var stop = Prop<object>(hero, "HitStop");
            log.Add(Prop<float>(stop, "TimeScale"));
            Call(stop, "Update", typeof(void), (Func<float>)(() => { log.Add("early"); return 2f; }));
            log.Add(Prop<float>(stop, "TimeScale"));
            Call(stop, "Update", typeof(void), (Func<float>)(() => { log.Add("due"); return 3f; }));
            log.Add(Prop<float>(stop, "TimeScale"));
        }
        [Test]
        public void ObservationBoundary_IsEditorOnly()
        {
            Assert.That(GetType().Assembly.GetName().Name, Is.EqualTo("Sandspire.Tests.EditMode"));
            Assert.That(GetType().Assembly.GetReferencedAssemblies().All(a => a.Name != AssemblyName));
            foreach (var type in new[] { Sample("Step"), Sample("ContactResponse") })
                Assert.That(type.IsValueType && type.IsNestedPublic && type.Assembly == Hero.Assembly &&
                    type.GetFields().All(f => f.IsInitOnly && f.FieldType.IsValueType), Is.True);
        }
    }
}
