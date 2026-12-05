using System;
using Sandspire.Core;
using UnityEngine;
internal sealed class HeroFrame
{
    internal Func<float> ScaledDelta = default;
    internal Func<double> Realtime = default;
    internal PhysicsScene Physics = default;
    internal ReplayTarget[] Targets = Array.Empty<ReplayTarget>();
    internal (Vector2 Delta, float Min, double Time)[] Releases = Array.Empty<(Vector2, float, double)>();
    internal HitStopClock Stop = default;
    internal bool Cleared { get; private set; }
    internal event Action<LegacyMovementTrace> Observed;
    readonly Collider[] overlap = new Collider[1];
    internal static Metrics LiveMetrics(HeroFrame frame) => frame == null ? Metrics.I : null;
    internal void Latency(double release) => Emit(new LegacyMovementTrace((Realtime() - release) * 1000.0));
    internal void Emit(LegacyMovementTrace trace) => Observed?.Invoke(trace);
    internal void Note(TraceKind kind, int index = -1, Vector3 vector = default) => Emit(new(kind, index, vector));
    internal void Snapshot(TraceKind kind, int step, (Vector3, Vector3, Vector3, float) positions, DashModel model) =>
        Emit(new LegacyMovementTrace(kind, step, positions, model));
    internal static void Land(HeroFrame frame, HeroVisual visual, bool wasAir, Vector2 velocity)
    {
        if (frame != null) frame.Note(TraceKind.Landing, wasAir ? 1 : 0, velocity);
        else if (wasAir) { visual?.Play(HeroVisual.Pose.Land); Metrics.I?.OnLand(); }
    }
    internal void CheckPenetration(Vector3 center, float radius)
    {
        if (Physics.OverlapSphere(center, radius, overlap, ~0, QueryTriggerInteraction.Ignore) > 0)
            Note(TraceKind.Penetration);
    }
    internal void Hit(int index, Vector2 dir, DashModel model)
    {
        Note(TraceKind.Hit, index, dir);
        if (Stop.Start(model.T.hitStop, model.T.hitStopScale)) Note(TraceKind.StopStarted);
        foreach (var target in Targets) if (target.Alive) return;
        Cleared = true; Note(TraceKind.Clear);
    }
    internal void Reset() { foreach (var target in Targets) target.Revive(); Cleared = false; Note(TraceKind.Reset); }
    internal void ExpireStop() { if (Stop.Expire()) Note(TraceKind.StopExpired); }
}
