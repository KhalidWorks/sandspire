using System;
using UnityEngine;

internal static class HitStop
{
    static HitStopRunner runner;

    public static void Do(float realSeconds, float scale)
    {
        if (realSeconds <= 0) return;
        if (runner == null) runner = new GameObject("HitStop").AddComponent<HitStopRunner>();
        runner.Run(realSeconds, scale);
    }
}

public class HitStopRunner : MonoBehaviour
{
    static readonly Func<float> Unscaled = () => Time.unscaledTime;
    static readonly Func<float> ReadScale = () => Time.timeScale;
    static readonly Action<float> WriteScale = scale => Time.timeScale = scale;
    readonly HitStopDeadline deadline = new HitStopDeadline();

    public void Run(float secs, float scale) => deadline.Start(secs, scale, Unscaled, WriteScale);

    void Update() => deadline.Expire(ReadScale, Unscaled, WriteScale);
}

internal class HitStopDeadline
{
    float until;

    internal void Start(float secs, float scale, Func<float> clock, Action<float> writeScale)
    {
        until = clock() + secs;
        writeScale(scale);
    }

    internal void Expire(Func<float> readScale, Func<float> clock, Action<float> writeScale)
    {
        if (readScale() < 1f && clock() >= until) writeScale(1f);
    }
}
