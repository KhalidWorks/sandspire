using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Sandspire.Editor.BuildTools
{
public static class ProjectSetup
{
    const string HeroGlb = "Assets/Models/Hero.glb";

    [MenuItem("Sandspire/Setup Hero Import")]
    public static void SetupHeroImport()
    {
        var imp = AssetImporter.GetAtPath(HeroGlb);
        if (imp == null) { Debug.LogError("SANDSPIRE: hero glb missing"); return; }
        var so = new SerializedObject(imp);
        var it = so.GetIterator();
        bool changed = false;
        while (it.Next(true))
        {
            if (it.name == "animationMethod" && it.propertyType == SerializedPropertyType.Enum)
            {
                Debug.Log($"SANDSPIRE: animationMethod was {it.enumValueIndex} options={string.Join(",", it.enumNames)}");
                int legacy = System.Array.IndexOf(it.enumNames, "Legacy");
                if (legacy >= 0 && it.enumValueIndex != legacy) { it.enumValueIndex = legacy; changed = true; }
            }
        }
        if (changed)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            imp.SaveAndReimport();
            Debug.Log("SANDSPIRE: hero import set to Legacy animation");
        }
    }

    public static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Khalid";
        PlayerSettings.productName = "Sandspire";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.khalid.sandspire");
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.Android.bundleVersionCode = 2;
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.Android.optimizedFramePacing = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.androidTargetDevices = AndroidTargetDevices.AllDevices;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        Debug.Log("SANDSPIRE: archs=" + PlayerSettings.Android.targetArchitectures);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SplashScreen.show = false;
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
    }
}
}
