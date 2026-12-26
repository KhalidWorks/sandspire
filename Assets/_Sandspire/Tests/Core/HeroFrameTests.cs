using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Sandspire.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class HeroFrameTests
{
    const float Step = 1f / 120f;
    readonly List<Replay> runs = new List<Replay>();
    [TearDown]
    public void TearDown() { runs.ForEach(run => run.Dispose()); runs.Clear(); }
    [Test]
    public void OrderedSwipes_AreAdmittedBeforeScaledDelta()
    {
        var run = Make();
        run.Releases(Vector2.one, Vector2.right * 10, Vector2.up * 10, Vector2.left * 10);
        run.Set<Func<float>>("ScaledDelta", () =>
        {
            Assert.AreEqual((0, 2), (run.Model.Charges, run.Model.DashCount));
            Assert.AreEqual(Vector2.up * 480f, run.Model.Velocity);
            return Step * 0.5f;
        });
        int accepted = 0;
        run.Set<Func<double>>("Realtime", () => 2 + ++accepted);
        run.Frame();
        Assert.AreEqual((2, Step * 0.5f), (accepted, run.Events[1].Value));
    }
    [Test]
    public void FixedSteps_CapAtTwelveAndDiscardRemainder()
    {
        var run = Make();
        Assert.IsTrue(run.Model.TryDash(Vector2.right));
        run.Delta = Step * 12.75f;
        run.Frame();
        Assert.AreEqual(14, run.Events.Count);
        for (int i = 0; i < 12; i++) Assert.AreEqual(("step", 4f * (i + 1), Step), run.Events[i]);
        Assert.AreEqual(("exit", 48f, 0f), run.Events[13]);
        run.Events.Clear();
        run.Delta = Step * 0.5f;
        run.Frame();
        Assert.AreEqual(2, run.Events.Count);
        Assert.AreEqual(("exit", 48f, Step * 0.5f), run.Events[1]);
    }
    [Test]
    public void HitStop_PreservesOrderingAndStoppedSwipes()
    {
        var run = Make();
        run.Target(0f);
        run.Delta = Step;
        run.Releases(Vector2.right * 10);
        float now = 4f;
        run.Set<Func<float>>("Unscaled", () =>
        {
            run.Events.Add(("clock", run.Scale, run.Model.Charges));
            return now;
        });
        run.Set<Func<double>>("Realtime", () => { run.Events.Add(("input", run.Scale, 0f)); return 2; });
        run.Call("AdvanceRunner");
        Assert.IsEmpty(run.Events);
        run.Frame();
        CollectionAssert.AreEqual(new[] { ("input", 1f, 0f), ("kill", 1f, 1f), ("clock", 1f, 2f),
            ("step", 4f, Step), ("present", 0f, 0f), ("schedule", 0f, 1000f), ("exit", 4f, 0f) }, run.Events);
        run.Events.Clear();
        run.Releases(Vector2.left * 10);
        run.Set<Func<float>>("ScaledDelta", () => run.Scale * Step);
        now = 4.125f;
        run.Call("AdvanceRunner");
        run.Frame();
        CollectionAssert.AreEqual(new[] { ("clock", 0f, 2f), ("input", 0f, 0f),
            ("present", 0f, 0f), ("exit", 4f, 0f) }, run.Events);
        Assert.AreEqual(Vector2.left * 480f, run.Model.Velocity);
        now = 4.25f;
        run.Call("AdvanceRunner");
        Assert.AreEqual(("clock", 0f, 1f), run.Events[4]);
        Assert.AreEqual(1f, run.Scale);
    }
    [Test]
    public void FrameExit_AndResetAreDeterministic()
        => CollectionAssert.AreEqual(FallAndReset().Events, FallAndReset().Events);
    Replay FallAndReset()
    {
        var run = Make();
        run.Hero.transform.position = Vector3.down * 9f;
        run.Target(-9f);
        run.Set<Func<double>>("Realtime", () => 2d + run.Events.Count);
        run.Delta = Step * 1.5f;
        run.Releases(Vector2.right * 10);
        run.Frame();
        run.Call("EndFrame");
        Assert.AreEqual(2f, run.Events[2].X, 1e-5f);
        CollectionAssert.AreEqual(new[] { ("kill", 1f, 1f), ("step", 4f, Step),
            ("present", run.Events[2].X, run.Delta - Step), ("schedule", 0f, 1000f), ("exit", 0f, 0f),
            ("latency", 0f, 6000f) }, run.Events);
        Assert.AreEqual((Vector3.zero, Vector3.zero),
            (run.Get<Vector3>("simPrev", run.Hero), run.Get<Vector3>("simCur", run.Hero)));
        Assert.AreEqual((HeroState.Grounded, 2, Vector2.zero),
            (run.Model.State, run.Model.Charges, run.Model.Velocity));
        Assert.AreEqual((0, false), (run.Get<HashSet<int>>("Dead").Count, run.Get<bool>("Cleared")));
        return run;
    }
    Replay Make() { var run = new Replay(); runs.Add(run); run.Initialize(); return run; }
    sealed class Replay : IDisposable
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Assembly Runtime = Assembly.Load("Sandspire.Gameplay.Unity");
        readonly object trace = Activator.CreateInstance(Runtime.GetType("LegacyMovementTrace", true), true);
        ScriptableObject settings;
        Scene scene;
        internal Component Hero { get; private set; }
        internal DashModel Model => (DashModel)Hero.GetType()
            .GetProperty("Model", Flags | BindingFlags.ExactBinding, null, typeof(DashModel), Type.EmptyTypes, null)
            .GetValue(Hero);
        internal float Scale => Get<float>("Scale");
        internal float Delta;
        internal readonly List<(string Name, float X, float Value)> Events = new List<(string, float, float)>();
        internal void Initialize()
        {
            scene = EditorSceneManager.NewPreviewScene();
            var go = new GameObject();
            go.SetActive(false);
            SceneManager.MoveGameObjectToScene(go, scene);
            Hero = go.AddComponent(Runtime.GetType("HeroController", true));
            settings = ScriptableObject.CreateInstance(Runtime.GetType("LegacyDashSettings", true));
            Field(settings, "tuning", typeof(DashTuning)).SetValue(settings,
                new DashTuning { dashSpeed = 480f, refundOnHit = 3, hitStop = 0.25f, hitStopScale = 0f });
            Field(Hero, "settings", settings.GetType()).SetValue(Hero, settings);
            Set("Physics", scene.GetPhysicsScene());
            Assert.AreNotEqual(Physics.defaultPhysicsScene, scene.GetPhysicsScene());
            Set<Func<float>>("ScaledDelta", () => Delta);
            Set<Func<float>>("Unscaled", () => 4f);
            Set<Func<double>>("Realtime", () => 2d);
            Set<Action<string, Vector3, float>>("Observe", (name, pos, value) => Events.Add((name, pos.x, value)));
            Invoke(Hero, "InitializeReplay", new[] { trace.GetType() }, new[] { trace });
        }
        internal void Releases(params Vector2[] values) => Set("Releases", Array.ConvertAll(values, v => (v, 1d)));
        internal void Target(float y) => Set("Targets", new[] { (new Vector3(2f, y + 0.9f, 0f), 0.25f) });
        internal void Frame() => Invoke(Hero, "RunFrame", Type.EmptyTypes, null);
        internal void Call(string name) => Invoke(trace, name, Type.EmptyTypes, null);
        internal void Set<T>(string name, T value) => Field(trace, name, typeof(T)).SetValue(trace, value);
        internal T Get<T>(string name, object owner = null) =>
            (T)Field(owner ?? trace, name, typeof(T)).GetValue(owner ?? trace);
        static FieldInfo Field(object owner, string name, Type type)
        {
            var field = owner.GetType().GetField(name, Flags);
            Assert.AreEqual(type, field.FieldType);
            return field;
        }
        static void Invoke(object owner, string name, Type[] types, object[] args)
        {
            var method = owner.GetType().GetMethod(name, Flags | BindingFlags.ExactBinding, null, types, null);
            Assert.AreEqual(typeof(void), method.ReturnType);
            method.Invoke(owner, args);
        }
        public void Dispose()
        {
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            if (settings) UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}
