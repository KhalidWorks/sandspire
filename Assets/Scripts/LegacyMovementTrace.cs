using System;
using System.Collections.Generic;
using UnityEngine;

public static class RoomState { public static bool Cleared; }

internal sealed class LegacyMovementTrace
{
    internal PhysicsScene Physics;
    internal Func<float> ScaledDelta, Unscaled;
    internal Func<double> Realtime;
    internal Action<string, Vector3, float> Observe;
    internal float ScreenShortSide { get; set; } = 100f;
    internal (Vector2 Delta, double Time)[] Releases = Array.Empty<(Vector2, double)>();
    internal (Vector3 Position, float Radius)[] Targets = Array.Empty<(Vector3, float)>();
    internal readonly HashSet<int> Dead = new HashSet<int>();
    readonly HitStopDeadline deadline = new HitStopDeadline();
    readonly List<(double Release, double SimMs)> samples = new List<(double, double)>();
    internal float Scale = 1f;
    internal bool Cleared;
    internal void ReadInput(Action<Vector2, float, double> swipe, float threshold)
    {
        foreach (var release in Releases) swipe(release.Delta, threshold * ScreenShortSide, release.Time);
    }
    internal void Kill(int index, Vector2 direction, int charges)
    {
        Dead.Add(index);
        Observe?.Invoke("kill", direction, charges);
    }
    internal void Hit(float seconds, float scale)
    {
        if (seconds > 0) deadline.Start(seconds, scale, Unscaled, value => Scale = value);
        Cleared = Dead.Count == Targets.Length;
    }
    internal void AdvanceRunner() => deadline.Expire(() => Scale, Unscaled, value => Scale = value);
    internal void Reset() { Dead.Clear(); Cleared = false; }
    internal void Schedule(double release, double simMs)
    {
        samples.Add((release, simMs));
        Observe?.Invoke("schedule", default, (float)simMs);
    }
    internal void EndFrame()
    {
        foreach (var sample in samples)
            if (sample.Release >= 0)
                Observe?.Invoke("latency", default, (float)((Realtime() - sample.Release) * 1000.0));
        samples.Clear();
    }
}
