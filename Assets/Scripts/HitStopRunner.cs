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
    readonly HitStopClock clock = new HitStopClock(
        () => Time.unscaledTime, () => Time.timeScale, scale => Time.timeScale = scale);

    public void Run(float secs, float scale) => clock.Start(secs, scale);
    void Update() => clock.Expire();
}

internal sealed class HitStopClock
{
    readonly Func<float> now, readScale;
    readonly Action<float> writeScale;
    float until;

    internal HitStopClock(Func<float> now, Func<float> readScale, Action<float> writeScale)
    {
        this.now = now;
        this.readScale = readScale;
        this.writeScale = writeScale;
    }

    internal void Start(float secs, float scale)
    {
        until = now() + secs;
        writeScale(scale);
    }
    internal bool TryStart(float secs, float scale)
    { if (secs <= 0) return false; Start(secs, scale); return true; }

    internal bool Expire()
    {
        if (!(readScale() < 1f && now() >= until)) return false;
        writeScale(1f);
        return true;
    }
}
