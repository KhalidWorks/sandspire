using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Collects the numbers Sol asked for: input latency, frame pacing, CPU/GPU time, dash and hit outcomes.</summary>
public class Metrics : MonoBehaviour
{
    public static Metrics I { get; private set; }

    readonly List<float> inputToSim = new List<float>();
    readonly List<float> inputToRender = new List<float>();
    readonly float[] frameMs = new float[1200];
    int frameCount, frameIdx;
    readonly FrameTiming[] timing = new FrameTiming[1];
    double cpuSum, gpuSum; int timingN;
    float sessionStart;

    public int swipes, dashes, rejectedNoCharge, tooShort, hits, maxChain, chains2plus, penetrations, clears;
    public float bestClear = -1, lastClear = -1;
    int chain;
    float roomStart = -1;

    public float LastRenderMs => inputToRender.Count > 0 ? inputToRender[inputToRender.Count - 1] : -1;
    public float LastSimMs => inputToSim.Count > 0 ? inputToSim[inputToSim.Count - 1] : -1;
    public float CurrentFps { get; private set; }
    float fpsAcc; int fpsFrames;

    void Awake() { I = this; sessionStart = Time.realtimeSinceStartup; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        frameMs[frameIdx] = dt * 1000f;
        frameIdx = (frameIdx + 1) % frameMs.Length;
        frameCount = Mathf.Min(frameCount + 1, frameMs.Length);
        fpsAcc += dt; fpsFrames++;
        if (fpsAcc >= 0.5f) { CurrentFps = fpsFrames / fpsAcc; fpsAcc = 0; fpsFrames = 0; }

        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
        {
            if (timing[0].cpuFrameTime > 0) { cpuSum += timing[0].cpuFrameTime; gpuSum += timing[0].gpuFrameTime; timingN++; }
        }
    }

    public void AddLatency(float simMs, float renderMs)
    {
        if (simMs >= 0 && simMs < 1000) inputToSim.Add(simMs);
        if (renderMs >= 0 && renderMs < 1000) inputToRender.Add(renderMs);
    }

    public void OnDash() { dashes++; if (roomStart < 0) roomStart = Time.time; }
    public void OnHit() { hits++; chain++; maxChain = Mathf.Max(maxChain, chain); if (chain == 2) chains2plus++; }
    public void OnLand() { chain = 0; }
    public void OnClear()
    {
        clears++;
        if (roomStart >= 0) { lastClear = Time.time - roomStart; bestClear = bestClear < 0 ? lastClear : Mathf.Min(bestClear, lastClear); }
        roomStart = -1;
    }
    public void OnReset() { roomStart = -1; chain = 0; }

    static float Pct(List<float> v, float p)
    {
        if (v.Count == 0) return -1;
        var s = new List<float>(v); s.Sort();
        return s[Mathf.Clamp(Mathf.CeilToInt(p * s.Count) - 1, 0, s.Count - 1)];
    }

    public string Report()
    {
        var f = new List<float>(frameCount);
        for (int i = 0; i < frameCount; i++) f.Add(frameMs[i]);
        float target = 1000f / Mathf.Max(1, Application.targetFrameRate);
        int jank = 0; foreach (var x in f) if (x > target * 1.5f) jank++;
        var h = HeroController.Instance;
        var t = h ? h.Model.T : null;
        var sb = new StringBuilder();
        sb.AppendLine($"Mirage Shards U {Application.version}  |  {SystemInfo.deviceModel}");
        sb.AppendLine($"Screen {Screen.currentResolution.refreshRateRatio.value:0}Hz  target {Application.targetFrameRate}fps  quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        if (t != null) sb.AppendLine($"Mode {(t.unlimited ? "unlimited" : t.maxCharges + " charges")}  speed {t.dashSpeed}  gravity {t.gravity}  hitstop {t.hitStop * 1000:0}ms");
        sb.AppendLine($"Session {Time.realtimeSinceStartup - sessionStart:0}s  fps now {CurrentFps:0}");
        sb.AppendLine($"Frame ms P50 {Pct(f, .5f):0.0}  P95 {Pct(f, .95f):0.0}  P99 {Pct(f, .99f):0.0}  jank {(f.Count > 0 ? 100f * jank / f.Count : 0):0.0}%");
        sb.AppendLine(timingN > 0 ? $"CPU {cpuSum / timingN:0.0}ms  GPU {gpuSum / timingN:0.0}ms (avg)" : "CPU/GPU timing: not available on this device");
        sb.AppendLine($"Input>Sim P50 {Pct(inputToSim, .5f):0} P95 {Pct(inputToSim, .95f):0} ms");
        sb.AppendLine($"Input>Render P50 {Pct(inputToRender, .5f):0} P95 {Pct(inputToRender, .95f):0} ms  (n={inputToRender.Count})");
        sb.AppendLine($"Swipes {swipes}  dashes {dashes}  no-charge {rejectedNoCharge}  too-short {tooShort}");
        sb.AppendLine($"Hits {hits}  max chain {maxChain}  chains 2+ {chains2plus}  wall-clips {penetrations}");
        sb.AppendLine($"Room clears {clears}  last {lastClear:0.0}s  best {bestClear:0.0}s");
        return sb.ToString();
    }

    public string SaveReport()
    {
        string r = Report();
        Debug.Log("MIRAGE REPORT\n" + r);
        try
        {
            string path = Path.Combine(Application.persistentDataPath, $"report-{System.DateTime.Now:yyyyMMdd-HHmmss}.txt");
            File.WriteAllText(path, r);
            return path;
        }
        catch { return null; }
    }
}
