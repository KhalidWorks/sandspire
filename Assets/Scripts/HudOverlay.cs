using UnityEngine;

/// <summary>Test HUD: charges, latency, fps, plus a settings panel for A/B feel tests and a report screen.</summary>
public class HudOverlay : MonoBehaviour
{
    GUIStyle big, small, btn, panel, mono;
    bool showStats = true, showPanel, showReport;
    string reportText = "", reportPath = "";

    static readonly float[] Speeds = { 22f, 26f, 30f };
    static readonly float[] Gravities = { 28f, 35f, 42f };
    static readonly float[] HitStops = { 0.05f, 0.07f, 0.09f };

    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        Application.targetFrameRate = Mathf.Clamp(hz, 60, 120);
    }

    void Styles(float u)
    {
        if (big != null) return;
        big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(u * 0.9f), fontStyle = FontStyle.Bold };
        small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(u * 0.5f) };
        btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(u * 0.5f) };
        mono = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(u * 0.42f), wordWrap = true };
        panel = new GUIStyle(GUI.skin.box);
        var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0, 0, 0, 0.82f)); bg.Apply();
        panel.normal.background = bg;
    }

    static float Next(float[] options, float cur)
    {
        for (int i = 0; i < options.Length; i++) if (Mathf.Abs(options[i] - cur) < 0.001f) return options[(i + 1) % options.Length];
        return options[0];
    }

    void OnGUI()
    {
        float u = Mathf.Min(Screen.width, Screen.height) / 20f;
        Styles(u);
        var h = HeroController.Instance;
        var mt = Metrics.I;
        if (h == null) return;
        var t = h.Model.T;
        var safe = Screen.safeArea;
        float x = safe.xMin + u * 0.5f, y = Screen.height - safe.yMax + u * 0.4f;
        float bw = u * 3.6f, bh = u * 1.2f, bx = safe.xMax - bw - u * 0.4f;

        // charges
        if (t.unlimited) GUI.Label(new Rect(x, y, u * 8, u * 1.3f), "∞", big);
        else
        {
            string dots = "";
            for (int i = 0; i < t.maxCharges; i++) dots += i < h.Model.Charges ? "● " : "○ ";
            GUI.Label(new Rect(x, y, u * 8, u * 1.3f), dots, big);
        }

        if (showStats && mt)
        {
            string lat = mt.LastRenderMs < 0 ? "latency: swipe to measure" : $"input>frame {mt.LastRenderMs:0} ms  (sim {mt.LastSimMs:0})";
            GUI.Label(new Rect(x, y + u * 1.3f, u * 14, u), lat, small);
            GUI.Label(new Rect(x, y + u * 1.9f, u * 14, u), $"{mt.CurrentFps:0} fps   dashes {mt.dashes}  hits {mt.hits}", small);
        }

        if (GUI.Button(new Rect(bx, y, bw, bh), "Reset", btn)) h.ResetHero();
        if (GUI.Button(new Rect(bx, y + bh + u * 0.2f, bw, bh), showPanel ? "Close" : "Settings", btn)) { showPanel = !showPanel; showReport = false; }

        if (showPanel)
        {
            float pw = u * 11f, px = (Screen.width - pw) * 0.5f, py = Screen.height * 0.22f, rh = u * 1.25f, gap = u * 0.25f;
            GUI.Box(new Rect(px - u * 0.4f, py - u * 0.4f, pw + u * 0.8f, (rh + gap) * 7 + u * 0.8f), "", panel);
            int r = 0;
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), t.unlimited ? "Dash: unlimited  (tap for 2 charges)" : "Dash: 2 charges  (tap for unlimited)", btn))
            { t.unlimited = !t.unlimited; h.ResetHero(); }
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), $"Dash speed: {t.dashSpeed:0}   (22 / 26 / 30)", btn)) t.dashSpeed = Next(Speeds, t.dashSpeed);
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), $"Gravity: {t.gravity:0}   (28 / 35 / 42)", btn)) t.gravity = Next(Gravities, t.gravity);
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), $"Hit-stop: {t.hitStop * 1000:0} ms   (50 / 70 / 90)", btn)) t.hitStop = Next(HitStops, t.hitStop);
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), Haptics.Enabled ? "Vibration: on" : "Vibration: off", btn)) Haptics.Enabled = !Haptics.Enabled;
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), showStats ? "Hide test numbers" : "Show test numbers", btn)) showStats = !showStats;
            if (GUI.Button(new Rect(px, py + (rh + gap) * r++, pw, rh), "Show report", btn))
            {
                showPanel = false; showReport = true;
                reportPath = mt ? mt.SaveReport() : "";
                reportText = mt ? mt.Report() : "";
            }
        }

        if (showReport)
        {
            float pw = Screen.width - u * 1.2f, px = u * 0.6f, py = Screen.height * 0.18f, ph = Screen.height * 0.6f;
            GUI.Box(new Rect(px, py, pw, ph), "", panel);
            GUI.Label(new Rect(px + u * 0.4f, py + u * 0.4f, pw - u * 0.8f, ph - u * 2.4f), reportText + "\nTake a screenshot of this screen.", mono);
            if (GUI.Button(new Rect(px + pw * 0.5f - bw * 0.5f, py + ph - u * 1.6f, bw, bh), "Close", btn)) showReport = false;
        }

        if (RoomState.Cleared && !showPanel && !showReport)
            GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, u * 2), "ROOM CLEAR", new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(u * 1.6f) });
    }
}
