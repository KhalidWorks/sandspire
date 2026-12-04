using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
public sealed class BuiltInOracleInputTests
{
    private const string Hero = "Assets/Scripts/HeroController.cs";
    private const string Model = "Assets/Scripts/Core/DashModel.cs";
    private const string Target = "Assets/Scripts/Target.cs";
    private const string Settings = "Assets/Scripts/DashSettings.cs";
    private const string Scene = "Assets/Scenes/Ascent.unity";
    private const string Asset = "Assets/Settings/DashSettings.asset";
    private const string Legacy = "Assets/_Sandspire/Runtime/Gameplay.Unity/Legacy/";
    private const string LegacyAssembly = "Sandspire.Gameplay.Unity::";
    private static readonly string Root = Path.GetDirectoryName(Application.dataPath);

    [TestCase("original", false, null, null)]
    [TestCase("missing", false, Model, "Cannot read required input")]
    [TestCase("behavior", false, Hero, "SHA-256 mismatch")]
    [TestCase("shape", false, Target, "SHA-256 mismatch")]
    [TestCase("relocated", true, null, null)]
    [TestCase("unauthorized", true, Legacy + "DashModel.cs", "Cannot read required input")]
    [TestCase("unrelated", true, Asset, "SHA-256 mismatch")]
    [TestCase("scope", true, Legacy + "HeroController.cs", "SHA-256 mismatch")]
    [TestCase("ambiguous", true, Legacy + "HeroController.cs", "ambiguous mapping")]
    [TestCase("mixed", true, Legacy + "LegacyDashSettings.cs.meta", "mixed or incorrect layout")]
    [TestCase("yaml", true, Scene, "relocated occurrence")]
    [TestCase("guid", true, Legacy + "LegacyDashSettings.cs.meta", "SHA-256 mismatch")]
    public void OracleInputs_RejectDrift(string scenario, bool relocated, string path, string reason)
    {
        MethodInfo validate = Validator();
        string root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            CopyInputs(root);
            if (relocated)
                Relocate(root);
            MutateLayout(root, scenario);
            MutateContent(root, scenario);
            var arguments = new object[] { root, relocated };
            if (path == null)
            {
                validate.Invoke(null, arguments);
                return;
            }
            var failure = Assert.Throws<TargetInvocationException>(() => validate.Invoke(null, arguments));
            Assert.That(failure.InnerException, Is.TypeOf<InvalidDataException>());
            Assert.That(failure.InnerException.Message, Does.StartWith(path + ":").And.Contain(reason));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static MethodInfo Validator()
    {
        const string typeName = "Sandspire.Editor.BuiltInOracleInputs, Assembly-CSharp-Editor";
        Type type = Type.GetType(typeName);
        Assert.That(type, Is.Not.Null, typeName);
        MethodInfo method = type.GetMethod("Validate", BindingFlags.Public | BindingFlags.Static, null,
            new[] { typeof(string), typeof(bool) }, null);
        Assert.That(method, Is.Not.Null, "Expected Validate(string, bool)");
        Assert.That(method.ReturnType, Is.EqualTo(typeof(void)));
        return method;
    }

    private static void CopyInputs(string root)
    {
        foreach (string asset in new[] { Hero, Model, Target, Settings, Scene, Asset })
        {
            Copy(asset);
            Copy(asset + ".meta");
        }
        foreach (string file in new[] { "DynamicsManager.asset", "TimeManager.asset",
                     "TagManager.asset", "ProjectVersion.txt" })
            Copy("ProjectSettings/" + file);

        void Copy(string path)
        {
            string destination = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(Path.Combine(Root, path), destination);
        }
    }

    private static void Relocate(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, Legacy));
        foreach (var pair in new[] { (Hero, "HeroController.cs"), (Model, "DashModel.cs"),
                     (Target, "Target.cs"), (Settings, "LegacyDashSettings.cs") })
        {
            File.Move(Path.Combine(root, pair.Item1), Path.Combine(root, Legacy + pair.Item2));
            File.Move(Path.Combine(root, pair.Item1 + ".meta"), Path.Combine(root, Legacy + pair.Item2 + ".meta"));
        }
        Replace(root, Legacy + "HeroController.cs", "DashSettings settings;", "LegacyDashSettings settings;");
        Replace(root, Legacy + "LegacyDashSettings.cs", "class DashSettings :", "class LegacyDashSettings :");
        Replace(root, Scene, "Identifier: Assembly-CSharp::", "Identifier: " + LegacyAssembly);
        Replace(root, Asset, "Assembly-CSharp::DashSettings", LegacyAssembly + "LegacyDashSettings");
    }
    private static void MutateLayout(string root, string scenario)
    {
        string At(string p) => Path.Combine(root, p);
        switch (scenario)
        {
            case "missing": File.Delete(At(Model)); break;
            case "unauthorized": File.Move(At(Legacy + "DashModel.cs"), At(Legacy + "Different.cs")); break;
            case "ambiguous": File.Copy(At(Legacy + "HeroController.cs"), At(Hero)); break;
            case "mixed": File.Move(At(Legacy + "LegacyDashSettings.cs.meta"), At(Settings + ".meta")); break;
        }
    }
    private static void MutateContent(string root, string scenario)
    {
        switch (scenario)
        {
            case "behavior": Replace(root, Hero, "120f", "119f"); break;
            case "shape": Replace(root, Target, "public float radius", "internal float radius"); break;
            case "unrelated": Replace(root, Asset, "m_Name: DashSettings", "m_Name: LegacyDashSettings"); break;
            case "scope": Replace(root, Legacy + "HeroController.cs", "HeroVisual", "LegacyDashSettings"); break;
            case "yaml": Replace(root, Scene, LegacyAssembly + "CameraTarget", "Assembly-CSharp::CameraTarget"); break;
            case "guid": Replace(root, Legacy + "LegacyDashSettings.cs.meta", "7f7eabc0", "8f7eabc0"); break;
        }
    }
    private static void Replace(string root, string path, string original, string replacement)
    {
        string file = Path.Combine(root, path);
        File.WriteAllText(file, File.ReadAllText(file).Replace(original, replacement));
    }
}
