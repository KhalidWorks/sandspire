using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Sandspire.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class HeroFrameTests
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    const float Step = 1f / 120f;
    static Type Runtime(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Single(a => a.GetName().Name == "Assembly-CSharp").GetType(name, true);
    static FieldInfo Field(Type owner, string name, Type type) =>
        owner.GetField(name, Flags) is FieldInfo f && f.FieldType == type ? f : throw new MissingFieldException(name);
    static PropertyInfo Property(Type owner, string name, Type type) =>
        owner.GetProperty(name, Flags, null, type, Type.EmptyTypes, null) ?? throw new MissingMemberException(name);
    static void Call(object owner, string name, Type[] types, params object[] args) =>
        (owner.GetType().GetMethod(name, Flags, null, types, null) is MethodInfo m && m.ReturnType == typeof(void)
            ? m : throw new MissingMethodException(name)).Invoke(owner, args);
    static object New(Type type, Type[] types, params object[] args) =>
        type.GetConstructor(Flags, null, types, null).Invoke(args);
    [Test] public void OrderedSwipes_AdmittedBeforeScaledDelta()
    {
        using var f = new Fixture();
        f.Run((Vector2.zero, 1, 0), (Vector2.right, 0, 1), (Vector2.up, 0, 2), (Vector2.left, 0, 3));
        Assert.That(f.Order, Is.EqualTo(("Swipe TooShort Swipe Dash realtime SimulationLatency Swipe Dash realtime " +
            "SimulationLatency Swipe Rejected delta Interpolated Exit").Split(' ')));
        Assert.That(f.Samples.Where(x => Kind(x) == "Swipe").Select(x => (Vector3)Read(x, "Vector", typeof(Vector3))),
            Is.EqualTo(new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.left }));
        f.Delta = Step; f.Run();
        Assert.That(f.Order.TakeLast(5), Is.EqualTo("delta Step Interpolated RenderScheduled Exit".Split(' ')));
        Assert.That(Read(f.Samples[^2], "ReleaseTime", typeof(double)), Is.EqualTo(2d));
    }
    [Test] public void OversizedFrame_DiscardsAccumulatorAtTwelveSteps()
    {
        using var f = new Fixture();
        f.Delta = Step * 12.75f; f.Run((Vector2.right, 0, 0));
        Assert.That(f.Samples.Where(x => Kind(x) == "Step").Select(x => (int)Read(x, "Index", typeof(int))),
            Is.EqualTo(Enumerable.Range(1, 12)));
        Assert.That(f.Hero.transform.position.x, Is.EqualTo(f.Model.T.dashSpeed * Step * 12).Within(1e-5));
        f.Delta = Step * .5f; f.Run();
        Assert.That(f.Samples.Count(x => Kind(x) == "Step"), Is.EqualTo(12));
    }
    [Test] public void HitStop_PreservesStoppedSwipeAndExpiryOrder()
    {
        using var f = new Fixture(true); f.Scale = .5f; f.Expire(); f.Hit();
        f.Expire(); f.Now = 1f; f.Run((Vector2.up, 0, 1), (Vector2.left, 0, 2)); f.Expire(); f.Run();
        Assert.That(f.Order, Is.EqualTo(("scale now write StopExpired Swipe Dash realtime SimulationLatency delta " +
            "Kill Hit now write StopStarted Clear Step Interpolated RenderScheduled Exit scale now Swipe Dash " +
            "realtime SimulationLatency Swipe Dash realtime SimulationLatency delta Interpolated Exit scale now " +
            "write StopExpired delta Step Interpolated RenderScheduled Exit").Split(' ')));
        Assert.That(f.Scale, Is.EqualTo(1f));
    }
    [Test] public void RepeatedFrames_ProduceDeterministicExitAndReset() => Assert.That(Replay(), Is.EqualTo(Replay()));
    static List<object> Replay()
    {
        using var f = new Fixture(true); f.Hit();
        Assert.That((f.Alive, f.Cleared), Is.EqualTo((false, true)));
        f.Hero.transform.position = Vector3.down * 9; f.Delta = Step * 24; f.Run((Vector2.down, 0, 3));
        Assert.That(f.Order.TakeLast(4), Is.EqualTo("Interpolated RenderScheduled Reset Exit".Split(' ')));
        var pose = (Vector3.right, Vector3.right, Vector3.right, 0f);
        Assert.That(Read(f.Samples[^1], "Positions", pose.GetType()), Is.EqualTo(pose));
        Assert.That((f.Model.State, f.Model.Velocity, f.Model.Charges, f.Alive, f.Cleared),
            Is.EqualTo((HeroState.Grounded, Vector2.zero, f.Model.T.maxCharges, true, false)));
        return f.Samples;
    }
    static object Read(object sample, string name, Type type) => Field(sample.GetType(), name, type).GetValue(sample);
    static string Kind(object sample) => Read(sample, "Kind", Runtime("TraceKind")).ToString();
    sealed class Fixture : IDisposable
    {
        readonly Scene scene = EditorSceneManager.NewPreviewScene();
        readonly GameObject root = new GameObject("Frame test");
        readonly ScriptableObject settings = ScriptableObject.CreateInstance(Runtime("DashSettings"));
        readonly object frame = New(Runtime("HeroFrame"), Type.EmptyTypes), target;
        Action unsubscribe;
        internal readonly Component Hero;
        internal readonly List<object> Samples = new();
        internal readonly List<string> Order = new();
        internal float Delta, Now, Scale = 1f;
        internal DashModel Model => (DashModel)Property(Hero.GetType(), "Model", typeof(DashModel)).GetValue(Hero);
        internal bool Alive => (bool)Property(target.GetType(), "Alive", typeof(bool)).GetValue(target);
        internal bool Cleared => (bool)Property(frame.GetType(), "Cleared", typeof(bool)).GetValue(frame);
        internal Fixture(bool withTarget = false)
        {
            try
            {
                root.SetActive(false); SceneManager.MoveGameObjectToScene(root, scene);
                Hero = root.AddComponent(Runtime("HeroController"));
                Field(Hero.GetType(), "settings", settings.GetType()).SetValue(Hero, settings);
                Field(Hero.GetType(), "spawnPoint", typeof(Vector3)).SetValue(Hero, Vector3.right);
                Property(Hero.GetType(), "Model", typeof(DashModel)).SetValue(Hero, new DashModel(new DashTuning()));
                Set("Physics", scene.GetPhysicsScene());
                var t = Runtime("LegacyTarget+ReplayTarget");
                target = New(t, new[] { typeof(Vector3), typeof(float) }, Vector3.up, .6f);
                var targets = Array.CreateInstance(t, withTarget ? 1 : 0);
                if (withTarget) targets.SetValue(target, 0);
                Field(frame.GetType(), "Targets", t.MakeArrayType()).SetValue(frame, targets);
                var stop = Runtime("HitStopClock");
                var clocks = new[] { typeof(Func<float>), typeof(Func<float>), typeof(Action<float>) };
                Field(frame.GetType(), "Stop", stop).SetValue(frame, New(stop, clocks,
                        (Func<float>)(() => Clock("now", Now)), (Func<float>)(() => Clock("scale", Scale)),
                        (Action<float>)(value => { Scale = value; Order.Add("write"); })));
                Set<Func<float>>("ScaledDelta", () => Clock("delta", Delta * Scale));
                Set<Func<double>>("Realtime", () => Clock("realtime", 10f));
                var handler = typeof(Action<>).MakeGenericType(Runtime("LegacyMovementTrace"));
                var sink = GetType().GetMethod(nameof(Record), Flags).MakeGenericMethod(handler.GetGenericArguments());
                var args = new object[] { sink.CreateDelegate(handler, this) };
                unsubscribe = () => Call(frame, "remove_Observed", new[] { handler }, args);
                Call(frame, "add_Observed", new[] { handler }, args);
            }
            catch { Dispose(); throw; }
        }
        void Record<T>(T sample) { Samples.Add(sample); Order.Add(Kind(sample)); }
        float Clock(string name, float value) { Order.Add(name); return value; }
        void Set<T>(string name, T value) => Field(frame.GetType(), name, typeof(T)).SetValue(frame, value);
        internal void Hit() { Delta = Step; Run((Vector2.right, 0, 0)); }
        internal void Run(params (Vector2, float, double)[] releases)
        { Set("Releases", releases); Call(Hero, "RunFrame", new[] { frame.GetType() }, frame); }
        internal void Expire() => Call(frame, "ExpireStop", Type.EmptyTypes);
        public void Dispose()
        {
            unsubscribe?.Invoke();
            UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(settings);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
