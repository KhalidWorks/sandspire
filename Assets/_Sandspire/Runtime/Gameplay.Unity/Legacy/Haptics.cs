using UnityEngine;

/// <summary>Short Android vibration pulses (no paid plugin).</summary>
public static class Haptics
{
    public static bool Enabled = true;
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static bool init, broken;
    static int sdk;
#endif

    public static void Pulse(long ms, int amplitude)
    {
        if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (broken) return;
        try
        {
            if (!init)
            {
                init = true;
                using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) sdk = ver.GetStatic<int>("SDK_INT");
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            if (vibrator == null) return;
            if (sdk >= 26)
            {
                using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = ve.CallStatic<AndroidJavaObject>("createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                    vibrator.Call("vibrate", effect);
            }
            else vibrator.Call("vibrate", ms);
        }
        catch (System.Exception e) { broken = true; Debug.Log("SANDSPIRE haptics off: " + e.Message); }
#endif
    }

    // Referenced so Unity adds the VIBRATE permission to the manifest; never called.
    static void KeepPermission() { Handheld.Vibrate(); }
}
