using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Sandspire.Editor.Generators
{
    public static class FoundationLayout
    {
        // P0 grants ResourceManager to UI and Editor solely for Localization calls returning AsyncOperationHandle.
        // Direct Addressables references are deferred to P3.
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
            ("Sandspire.Tests.PlayMode", "references", "UnityEngine.TestRunner"),
            ("Sandspire.Tests.Core", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.Editor", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.PlayMode", "precompiledReferences", "nunit.framework.dll"),
            ("Sandspire.Tests.Core", "references", "Unity.PerformanceTesting"),
            ("Sandspire.Tests.Editor", "references", "Unity.PerformanceTesting"),
            ("Sandspire.Tests.PlayMode", "references", "Unity.PerformanceTesting"),
        };

        private const string NewtonsoftPackage = "com.unity.nuget.newtonsoft-json";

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
            string[] packages = AvailablePackages();
            foreach (string module in RuntimeModules)
                AddAssembly(files, module, RuntimeFolder(module), packages);

            AddAssembly(files, "Composition", "Runtime/Composition", packages);
            AddAssembly(files, "Editor", "Editor", packages);
            AddTestAssembly(files, "Tests.Core", "Tests/Core", packages);
            AddTestAssembly(files, "Tests.PlayMode", "Tests/PlayMode", packages);
            AddTestAssembly(files, "Tests.Editor", "Tests/Editor", packages);

            foreach (string feature in Features)
                AddFeatureFiles(files, feature);
            files.Add("Generated/Sandspire.Content.asmref", Reference("Content"));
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

        private static void AddTestAssembly(
            IDictionary<string, string> files, string module, string folder, string[] packages)
        {
            files.Add($"{folder}/{Prefix}{module}.asmdef", TestAssembly(module, packages));
            if (module != "Tests.Editor") AddAssemblyInfo(files, module, folder);
        }

        private static void AddAssembly(
            IDictionary<string, string> files, string module, string folder, string[] packages)
        {
            string name = Prefix + module;
            bool localization = HasLocalizationReferences(module, packages);
            string references = string.Concat(AssemblyReferences(module, packages)
                .OrderBy(reference => reference, StringComparer.Ordinal)
                .Select((reference, index) => RenderReference(module, reference, index, localization)));
            bool editorOnly = module is "Editor" or "Tests.Core" or "Tests.Editor";
            bool pure = Array.IndexOf(RuntimeModules, module) is >= 0 and < 12;
            string platforms = editorOnly ? "\"Editor\"" : "";
            string constraints = module == "Tests.PlayMode" ? ", \"defineConstraints\": [\"UNITY_INCLUDE_TESTS\"]" : "";
            string precompiled = ContentPrecompiledReferences(name, packages);
            files.Add($"{folder}/{name}.asmdef",
                $"{{\"name\": \"{name}\", \"references\": [{references}],\n" +
                $" \"includePlatforms\": [{platforms}], \"autoReferenced\": false, \"overrideReferences\": true, " +
                $"\"noEngineReferences\": {(pure ? "true" : "false")}{constraints}{precompiled}}}\n");
            if (module is not ("Composition" or "Editor" or "Tests.Editor"))
                AddAssemblyInfo(files, module, folder);
        }

        private static string ContentPrecompiledReferences(string name, string[] packages)
        {
            if (name != "Sandspire.Content" || !packages.Contains(NewtonsoftPackage))
                return "";

            var targets = ExternalReferences.Where(entry => entry.Consumer == name &&
                entry.Field == "precompiledReferences").Select(entry => $"\"{entry.Target}\"");
            return ",\n \"precompiledReferences\": [" + string.Join(", ", targets) + "]";
        }

        private static string RenderReference(string module, string reference, int index, bool localization)
        {
            if (localization) return (index == 0 ? "\n  " : ",\n  ") + $"\"{reference}\"";
            if (index == 0) return $"\"{reference}\"";
            string separator = module == "Gameplay.Unity" && index % 4 == 2 ? ",\n  " : ", ";
            return $"{separator}\"{reference}\"";
        }

        private static IEnumerable<string> AssemblyReferences(
            string module, string[] packages)
        {
            var targets = Dependencies(module).Select(reference => Prefix + reference);
            if (module == "Gameplay.Unity") return targets.Append("Unity.InputSystem");
            if (!HasLocalizationReferences(module, packages)) return targets;

            return targets.Concat(ExternalReferences.Where(entry => entry.Consumer == Prefix + module &&
                entry.Field == "references" && entry.Target is "Unity.Localization" or "Unity.ResourceManager")
                .Select(entry => entry.Target));
        }

        private static bool HasLocalizationReferences(string module, string[] packages) =>
            (module is "UI" or "Editor") &&
            packages.Contains("com.unity.localization") && packages.Contains("com.unity.addressables");

        private static void AddAssemblyInfo(IDictionary<string, string> files, string module, string folder)
        {
            string name = Prefix + module;
            files.Add($"{folder}/AssemblyInfo.cs",
                    "// Generated by FoundationGenerator: keeps this assembly compiling until real code lands.\n" +
                    $"[assembly: System.Reflection.AssemblyMetadata(\"Sandspire.Module\", \"{name}\")]\n");
        }

        public static string[] AvailablePackages()
        {
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Packages/packages-lock.json");
            return AvailablePackages(File.ReadAllText(path));
        }

        [Serializable]
        private sealed class JsonString { public string value = null; }

        public static string[] AvailablePackages(string lockJson)
        {
            var tokens = Regex.Matches(lockJson, "\"(?:\\\\.|[^\"\\\\])*\"|[{}\\[\\]:,]")
                .Cast<Match>().Select(match => match.Value).ToArray();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            int depth = 0, dependenciesDepth = -1;
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (IsDelimiter(token, "{[")) depth++;
                if (IsDelimiter(token, "}]")) CloseDepth(ref depth, ref dependenciesDepth);
                if (!IsObjectKey(tokens, i)) continue;
                string key = JsonUtility.FromJson<JsonString>("{\"value\":" + token + "}").value;
                if (depth == 1 && key == "dependencies" && tokens[i + 2] == "{") dependenciesDepth = 2;
                else if (depth == dependenciesDepth) keys.Add(key);
            }
            return new[] { "com.unity.test-framework", "com.unity.ext.nunit",
                "com.unity.test-framework.performance", NewtonsoftPackage,
                "com.unity.localization",
                "com.unity.addressables" }
                .Where(keys.Contains).ToArray();
        }

        private static bool IsObjectKey(string[] tokens, int index) =>
            index > 0 && index + 2 < tokens.Length && tokens[index].StartsWith("\"", StringComparison.Ordinal) &&
            tokens[index + 1] == ":" && (tokens[index - 1] == "{" || tokens[index - 1] == ",");

        private static bool IsDelimiter(string token, string delimiters) =>
            token.Length == 1 && delimiters.Contains(token);

        private static void CloseDepth(ref int depth, ref int dependenciesDepth)
        {
            if (depth == dependenciesDepth) dependenciesDepth = -1;
            depth--;
        }

        public static string TestAssembly(string module, string[] packages)
            => TestAssembly(module, packages, ExternalReferences);

        public static string TestAssembly(string module, string[] packages,
            (string Consumer, string Field, string Target)[] policy)
        {
            string name = Prefix + module;
            bool editor = module != "Tests.PlayMode";
            var references = TestAssemblyReferenceAllowlist.Entries
                .Where(entry => entry.SourceAssembly == name).Select(entry => entry.TargetAssembly)
                .OrderBy(value => value, StringComparer.Ordinal).ToList();
            var external = policy.Where(entry => entry.Consumer == name &&
                ExternalAvailable(entry.Field, entry.Target, packages) &&
                (editor || entry.Target != "UnityEditor.TestRunner")).ToArray();
            references.AddRange(external.Where(entry => entry.Field == "references")
                .Select(entry => entry.Target).OrderBy(value => value, StringComparer.Ordinal));
            var precompiled = external.Where(entry => entry.Field == "precompiledReferences")
                .Select(entry => entry.Target).OrderBy(value => value, StringComparer.Ordinal);
            string result = "{\n    \"name\": \"" + name + "\",\n" +
                ArrayField("references", references) + ArrayField("includePlatforms", editor ? new[] { "Editor" } :
                    Array.Empty<string>()) + "    \"autoReferenced\": false,\n    \"overrideReferences\": true,\n" +
                ArrayField("precompiledReferences", precompiled) + "    \"noEngineReferences\": false";
            string guard = ArrayField("defineConstraints", new[] { "UNITY_INCLUDE_TESTS" }, false);
            return result + (editor ? "\n" : ",\n" + guard) + "}\n";
        }

        private static bool ExternalAvailable(string field, string target, string[] packages)
        {
            if (field == "precompiledReferences" && target == "nunit.framework.dll")
                return packages.Contains("com.unity.ext.nunit");
            if (field != "references") return false;
            if (target == "UnityEngine.TestRunner" || target == "UnityEditor.TestRunner")
                return packages.Contains("com.unity.test-framework");
            return target == "Unity.PerformanceTesting" && packages.Contains("com.unity.test-framework.performance");
        }

        private static string ArrayField(string name, IEnumerable<string> values, bool comma = true)
        {
            string[] items = values.Select(value => "        \"" + value + "\"").ToArray();
            string body = items.Length == 0 ? "[]" : "[\n" + string.Join(",\n", items) + "\n    ]";
            return "    \"" + name + "\": " + body + (comma ? "," : "") + "\n";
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

        private static string[] FeatureOrTestDependencies(string module) => new[] { "Foundation", "Contracts" };
    }
}
