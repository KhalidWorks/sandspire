using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    /// <summary>Batch entry: rebuild the room, then build the APK.</summary>
    public static void SetupAndBuild()
    {
        ProjectSetup.BuildAll();
        BuildAndroid();
    }

    [MenuItem("Sandspire/Build Android APK")]
    public static void BuildAndroid()
    {
        UseExternalAndroidTools();
        ProjectSetup.ConfigurePlayer();
        Directory.CreateDirectory("Builds");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Ascent.unity" },
            locationPathName = "Builds/Sandspire.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        var s = report.summary;
        Debug.Log($"SANDSPIRE BUILD: {s.result} size={s.totalSize} errors={s.totalErrors} time={s.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>If SANDSPIRE_SDK / SANDSPIRE_NDK env vars are set, point Unity at those (Android Studio's SDK).</summary>
    static void UseExternalAndroidTools()
    {
        var t = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
        if (t == null) { Debug.Log("SANDSPIRE: AndroidExternalToolsSettings not found"); return; }
        Set(t, "sdkRootPath", Environment.GetEnvironmentVariable("SANDSPIRE_SDK"));
        Set(t, "ndkRootPath", Environment.GetEnvironmentVariable("SANDSPIRE_NDK"));
        Set(t, "jdkRootPath", Environment.GetEnvironmentVariable("SANDSPIRE_JDK"));
    }

    static void Set(Type t, string prop, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var p = t.GetProperty(prop, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
        if (p == null) { Debug.Log($"SANDSPIRE: no property {prop}"); return; }
        p.SetValue(null, value);
        Debug.Log($"SANDSPIRE: {prop} = {value}");
    }
}
