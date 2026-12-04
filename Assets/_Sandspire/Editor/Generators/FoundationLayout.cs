using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandspire.Editor.Generators
{
    public static class FoundationLayout
    {
        public static readonly (string Consumer, string Field, string Target)[] ExternalReferences =
        {
            ("Sandspire.Gameplay.Unity", "references", "Unity.InputSystem"),
            ("Sandspire.Gameplay.Unity", "references", "Unity.RenderPipelines.Universal.Runtime"),
            ("Sandspire.Presentation", "references", "Unity.Cinemachine"),
            ("Sandspire.Presentation", "references", "Unity.RenderPipelines.Universal.Runtime"),
            ("Sandspire.UI", "references", "Unity.Localization"),
            ("Sandspire.UI", "references", "Unity.ResourceManager"),
            ("Sandspire.Editor", "references", "Unity.Localization"),
            ("Sandspire.Editor", "references", "Unity.ResourceManager"),
            ("Sandspire.Content", "precompiledReferences", "Newtonsoft.Json.dll"),
            ("Sandspire.Infrastructure", "precompiledReferences", "Newtonsoft.Json.dll"),
            ("Sandspire.Editor", "precompiledReferences", "Newtonsoft.Json.dll"),
            ("Sandspire.Editor", "references", "glTFast"),
            ("Sandspire.Tests.Core", "references", "UnityEngine.TestRunner"),
            ("Sandspire.Tests.Core", "references", "UnityEditor.TestRunner"),
            ("Sandspire.Tests.Editor", "references", "UnityEngine.TestRunner"),
            ("Sandspire.Tests.Editor", "references", "UnityEditor.TestRunner"),
            ("Sandspire.Tests.EditMode", "references", "UnityEngine.TestRunner"),
            ("Sandspire.Tests.EditMode", "references", "UnityEditor.TestRunner"),
            ("Sandspire.Tests.PlayMode", "references", "UnityEngine.TestRunner"),
            ("Sandspire.Tests.Core", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.Editor", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.EditMode", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.PlayMode", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.Core", "references", "Unity.PerformanceTesting"),
            ("Sandspire.Tests.Editor", "references", "Unity.PerformanceTesting"),
            ("Sandspire.Tests.PlayMode", "references", "Unity.PerformanceTesting"),
        };

        private const string Prefix = "Sandspire.";

        private static readonly string[] Features =
        {
            "Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms", "Economy", "Progression", "Runs"
        };

        private static readonly string[] RuntimeModules =
        {
            "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies", "Bosses",
            "Rooms", "Economy", "Progression", "Runs", "Content", "Gameplay.Unity", "Presentation",
            "UI", "Infrastructure"
        };

        private static readonly string[] ReservedFolders =
        {
            "Content/Data/Balance", "Content/Data/Bosses", "Content/Data/Economy", "Content/Data/Enemies",
            "Content/Data/Rooms", "Content/Data/Skills", "Content/Data/Towers", "Content/Schemas",
            "Editor/BuildTools", "Editor/Importers", "Editor/Validators",
            "Generated", "Scenes",
            "Runtime/Infrastructure/Ads", "Runtime/Infrastructure/Analytics",
            "Runtime/Infrastructure/Platform", "Runtime/Infrastructure/Purchases", "Runtime/Infrastructure/Save",
            "Runtime/Presentation/Animation", "Runtime/Presentation/Audio", "Runtime/Presentation/Camera",
            "Runtime/Presentation/Haptics", "Runtime/Presentation/VFX",
            "Runtime/UI/HUD", "Runtime/UI/Localization", "Runtime/UI/Screens"
        };

        public static SortedDictionary<string, string> Files()
        {
            var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string module in RuntimeModules)
                AddAssembly(files, module, RuntimeFolder(module));

            AddAssembly(files, "Composition", "Runtime/Composition");
            AddAssembly(files, "Editor", "Editor");
            AddAssembly(files, "Tests.Core", "Tests/Core");
            AddAssembly(files, "Tests.PlayMode", "Tests/PlayMode");
            AddAssembly(files, "Tests.Editor", "Tests/Editor");

            foreach (string feature in Features)
                AddFeatureFiles(files, feature);
            foreach (string folder in ReservedFolders)
                files.Add(folder + "/.gitkeep", "");
            return files;
        }

        private static string RuntimeFolder(string module) =>
            Features.Contains(module) ? "Runtime/Features/" + module + "/Core" : "Runtime/" + module;

        private static void AddFeatureFiles(IDictionary<string, string> files, string feature)
        {
            string folder = "Runtime/Features/" + feature;
            files.Add(folder + "/Unity/Sandspire.Gameplay.Unity.asmref", Reference("Gameplay.Unity"));
            files.Add(folder + "/Tests/Sandspire.Tests.Core.asmref", Reference("Tests.Core"));
            files.Add(folder + "/README.md",
                "`Core/` owns feature logic and state, `Unity/` holds adapters, and `Tests/` holds logic checks.\n");
        }

        private static string Reference(string module) =>
            $"{{\"reference\": \"{Prefix}{module}\"}}\n";

        private static void AddAssembly(IDictionary<string, string> files, string module, string folder)
        {
            string name = Prefix + module;
            string references = string.Join(", ", Dependencies(module)
                .OrderBy(reference => reference, StringComparer.Ordinal)
                .Select(reference => $"\"{Prefix}{reference}\""));
            bool editorOnly = module is "Editor" or "Tests.Core" or "Tests.Editor";
            bool pure = Array.IndexOf(RuntimeModules, module) is >= 0 and < 12;
            string platforms = editorOnly ? "\"Editor\"" : "";
            string constraints = module == "Tests.PlayMode" ? ", \"defineConstraints\": [\"UNITY_INCLUDE_TESTS\"]" : "";
            files.Add($"{folder}/{name}.asmdef",
                $"{{\"name\": \"{name}\", \"references\": [{references}],\n" +
                $" \"includePlatforms\": [{platforms}], \"autoReferenced\": false, \"overrideReferences\": true, \"noEngineReferences\": {(pure ? "true" : "false")}{constraints}}}\n");
            if (module is not ("Composition" or "Editor" or "Tests.Editor"))
                files.Add($"{folder}/AssemblyInfo.cs",
                    "// Generated by FoundationGenerator: keeps this assembly compiling until real code lands.\n" +
                    $"[assembly: System.Reflection.AssemblyMetadata(\"Sandspire.Module\", \"{name}\")]\n");
        }

        private static IEnumerable<string> Dependencies(string module) => module switch
        {
            "Foundation" => Array.Empty<string>(),
            "Contracts" => new[] { "Foundation" },
            "Combat" => new[] { "Foundation", "Contracts", "Movement" },
            "Skills" or "Enemies" or "Bosses" => new[] { "Foundation", "Contracts", "Combat" },
            "Infrastructure" or "Progression" => new[] { "Foundation", "Contracts", "Economy" },
            "Gameplay.Unity" => Features.Concat(new[] { "Foundation", "Contracts", "Content" }),
            "Composition" => RuntimeModules,
            "Editor" => RuntimeModules.Append("Composition"),
            _ => FeatureOrTestDependencies(module)
        };

        private static string[] FeatureOrTestDependencies(string module) => module switch
        {
            "Tests.Core" => new[] { "Foundation" },
            "Tests.PlayMode" => new[] { "Foundation", "Gameplay.Unity" },
            "Tests.Editor" => new[] { "Foundation", "Editor" },
            _ => new[] { "Foundation", "Contracts" }
        };
    }
}
