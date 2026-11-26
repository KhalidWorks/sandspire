using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandspire.Editor.Generators
{
    public static class FoundationLayout
    {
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

        private static readonly string[] EmptyFolders =
        {
            "Content/Data/Balance", "Content/Data/Bosses", "Content/Data/Economy", "Content/Data/Enemies",
            "Content/Data/Rooms", "Content/Data/Skills", "Content/Data/Towers", "Content/Schemas",
            "Editor/BuildTools", "Editor/Generators", "Editor/Importers", "Editor/Validators",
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
            return files;
        }

        public static IEnumerable<string> Folders() => EmptyFolders;

        private static string RuntimeFolder(string module) =>
            Features.Contains(module) ? "Runtime/Features/" + module + "/Core" : "Runtime/" + module;

        private static void AddFeatureFiles(IDictionary<string, string> files, string feature)
        {
            string folder = "Runtime/Features/" + feature;
            files.Add(folder + "/Unity/Sandspire.Gameplay.Unity.asmref", Reference("Gameplay.Unity"));
            files.Add(folder + "/Tests/Sandspire.Tests.Core.asmref", Reference("Tests.Core"));
            files.Add(folder + "/README.md",
                $"# {feature}\n\n" +
                "- `Core/` owns Unity-free feature logic and state. Share interfaces through Contracts.\n" +
                "- `Unity/` contains feature adapters compiled into Sandspire.Gameplay.Unity.\n" +
                "- `Tests/` contains feature logic checks compiled into Sandspire.Tests.Core.\n");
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
            files.Add($"{folder}/{name}.asmdef", "{\n" +
                $"    \"name\": \"{name}\",\n" +
                $"    \"references\": [{references}],\n" +
                $"    \"includePlatforms\": [{platforms}],\n" +
                "    \"autoReferenced\": false,\n" +
                "    \"overrideReferences\": true,\n" +
                $"    \"noEngineReferences\": {(pure ? "true" : "false")}\n" +
                "}\n");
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
            "Tests.Core" => new[] { "Foundation" },
            "Tests.PlayMode" => new[] { "Foundation", "Gameplay.Unity" },
            "Tests.Editor" => new[] { "Foundation", "Editor" },
            _ => new[] { "Foundation", "Contracts" }
        };
    }
}
