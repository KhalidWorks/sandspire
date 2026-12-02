using System;
using System.IO;
using Sandspire.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.Build;

public static class BuildScript
{
    const string StampDirectory = "Assets/StreamingAssets";
    const string StampPath = StampDirectory + "/sandspire-sha.txt";

    /// <summary>Batch entry: rebuild the room, then build the APK.</summary>
    public static void SetupAndBuild() => RunBuild(true);

    /// <summary>Build the committed scene with a required SHA and APK path.</summary>
    public static void BuildTrustedAndroid()
    {
        bool success = false;
        try
        {
            string sha = Environment.GetEnvironmentVariable("SANDSPIRE_SHA");
            string apk = Environment.GetEnvironmentVariable("SANDSPIRE_APK");
            if (!BuildSha.IsValid(sha))
                throw new ArgumentException("SANDSPIRE_SHA must be exactly 40 lowercase hexadecimal characters.");
            ValidateApkPath(apk);
            success = BuildWithStamp(sha, true);
            if (success) Debug.Log("SANDSPIRE BUILD: Succeeded");
        }
        catch (Exception ex)
        {
            Debug.LogError("SANDSPIRE BUILD: Failed: " + ex);
        }
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }

    static void ValidateApkPath(string apk)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(apk) || !string.Equals(Path.GetExtension(apk), ".apk",
                    StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(Path.GetFileNameWithoutExtension(apk)))
                throw new ArgumentException("Expected an APK filename.");
            Path.GetFullPath(apk);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
        {
            throw new ArgumentException("SANDSPIRE_APK must specify a usable APK output path.", ex);
        }
    }

    [MenuItem("Sandspire/Build Android APK")]
    public static void BuildAndroid() => RunBuild(false);

    static void RunBuild(bool setup)
    {
        bool success = false;
        try
        {
            string sha = Environment.GetEnvironmentVariable("SANDSPIRE_SHA");
            if (sha != null && !BuildSha.IsValid(sha))
                throw new ArgumentException("SANDSPIRE_SHA must be exactly 40 lowercase hexadecimal characters.");
            if (setup) ProjectSetup.BuildAll();
            success = BuildWithStamp(sha);
            if (success) Debug.Log("SANDSPIRE BUILD: Succeeded");
        }
        catch (Exception ex)
        {
            Debug.LogError("SANDSPIRE BUILD: Failed: " + ex);
        }
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }

    static bool BuildWithStamp(string sha, bool trusted = false)
    {
        bool createdDirectory = false;
        bool ownsStamp = false;
        bool ownsDirectoryMeta = false;
        try
        {
            if (File.Exists(StampPath) || File.Exists(StampPath + ".meta"))
                throw new IOException("Build stamp or its .meta already exists: " + StampPath);
            if (sha != null)
            {
                createdDirectory = !Directory.Exists(StampDirectory);
                ownsDirectoryMeta = createdDirectory && !File.Exists(StampDirectory + ".meta");
                Directory.CreateDirectory(StampDirectory);
                ownsStamp = true;
                File.WriteAllText(StampPath, sha);
                AssetDatabase.Refresh();
                Debug.Log("SANDSPIRE BUILD: Stamp created: " + StampPath);
            }
            return BuildPlayer(trusted);
        }
        finally
        {
            if (ownsStamp)
            {
                File.Delete(StampPath);
                File.Delete(StampPath + ".meta");
                if (createdDirectory && Directory.Exists(StampDirectory) &&
                    Directory.GetFileSystemEntries(StampDirectory).Length == 0)
                {
                    Directory.Delete(StampDirectory);
                    if (ownsDirectoryMeta) File.Delete(StampDirectory + ".meta");
                }
                AssetDatabase.Refresh();
            }
        }
    }

    static bool BuildPlayer(bool trusted)
    {
        UseExternalAndroidTools();
        if (trusted) ValidatePlayerSettings();
        else ProjectSetup.ConfigurePlayer();
        string apk = Environment.GetEnvironmentVariable("SANDSPIRE_APK");
        if (string.IsNullOrEmpty(apk)) apk = "Builds/Sandspire.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(apk)));
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Ascent.unity" },
            locationPathName = apk,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var s = BuildPipeline.BuildPlayer(opts).summary;
        if (s.result == BuildResult.Succeeded)
            Debug.Log($"SANDSPIRE BUILD: size={s.totalSize} errors={s.totalErrors} time={s.totalTime}");
        if (s.result != BuildResult.Succeeded)
            Debug.LogError($"SANDSPIRE BUILD: {s.result} size={s.totalSize} errors={s.totalErrors} time={s.totalTime}");
        return s.result == BuildResult.Succeeded;
    }

    static void ValidatePlayerSettings()
    {
        if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP ||
            PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
            PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel26 ||
            (int)PlayerSettings.Android.targetSdkVersion != 36 ||
            PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait ||
            EditorUserBuildSettings.buildAppBundle)
            throw new InvalidOperationException("SANDSPIRE BUILD: Android player settings are invalid.");
        ValidateGraphics();
        Debug.Log("SANDSPIRE BUILD: IL2CPP, ARM64, SDK 26/36, Portrait, Vulkan and OpenGLES3 verified");
    }

    static void ValidateGraphics()
    {
        var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) || apis.Length != 2 ||
            apis[0] != GraphicsDeviceType.Vulkan || apis[1] != GraphicsDeviceType.OpenGLES3)
            throw new InvalidOperationException("SANDSPIRE BUILD: Android player settings are invalid.");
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
