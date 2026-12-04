using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Sandspire.Editor
{
    public static class BuiltInOracleInputs
    {
        private const string Legacy = "Assets/_Sandspire/Runtime/Gameplay.Unity/Legacy/";
        private const string Hero = "Assets/Scripts/HeroController.cs";
        private const string Settings = "Assets/Scripts/DashSettings.cs";
        private const string Scene = "Assets/Scenes/Ascent.unity";
        private const string SettingsAsset = "Assets/Settings/DashSettings.asset";
        private const string Field = "  m_EditorClassIdentifier: ";
        private const string OriginalAssembly = "Assembly-CSharp::";
        private const string RelocatedAssembly = "Sandspire.Gameplay.Unity::";
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly (string Path, string Sha256)[] Pins =
        {
            ("Assets/Scripts/HeroController.cs",
                "048fbc060509a0923d880eea486d5a943f70fbc1a41a33bd11f750938476e49a"),
            ("Assets/Scripts/HeroController.cs.meta",
                "d3476a6bbd5d038ecdc5ed107be64bca13197c1c3a9b24bf05396367ca5be82c"),
            ("Assets/Scripts/Core/DashModel.cs",
                "8613cd9800e7d76b4307047187683c92941d51a1507d82e3f37adaca0ae94d0e"),
            ("Assets/Scripts/Core/DashModel.cs.meta",
                "ac3f3c6c75c7ec104134a5d92e4afe597ac15fb6d42940bb94340c08503d11a1"),
            ("Assets/Scripts/Target.cs",
                "f8958da6be54b00de036ae16a5026ab8cfa42bada57cad4674d94fcc93e2a0b0"),
            ("Assets/Scripts/Target.cs.meta",
                "990c470baaa66218ea3c2959d08dbc8a36d680d90b7f0c2720ecea9fba34bd8e"),
            ("Assets/Scripts/DashSettings.cs",
                "ddabc5e9cea36c8e8c2817ee9ada4e309e0373ccd364fcd40df010191a1ff6fe"),
            ("Assets/Scripts/DashSettings.cs.meta",
                "ab485841825f16d7f0b334dd0686b7549fe849adc39697da45bf44cd926ac358"),
            ("Assets/Scenes/Ascent.unity",
                "752beeb260d14e8eb34b19dae9b6d1f2845b7937d7bfcc2cffbe5f9ac69dc3bc"),
            ("Assets/Scenes/Ascent.unity.meta",
                "19549af40dfd7c8426f79ab8e7d043211a39563e734b6a5e489fdc1f0d18c850"),
            ("Assets/Settings/DashSettings.asset",
                "cc8c94eb60f0abbfb76ea0f410bc114dcbd40d3180a9a8bfd2ef729d62052619"),
            ("Assets/Settings/DashSettings.asset.meta",
                "d5fb1111a4be7a13937f120d568586523eaf7fc2d1da7b3cb6294b0692862d84"),
            ("ProjectSettings/DynamicsManager.asset",
                "785919ec02924b9125bd572087d9e3ceb1844b1cceb3ff6144c1c1f56cd79047"),
            ("ProjectSettings/TimeManager.asset",
                "3396f52fdc16d445024e01d7a2d99db6f0a37569d1d73c0302e9ffb857d90287"),
            ("ProjectSettings/TagManager.asset",
                "996628fdc904025b83606bbfbda4fe08c0bbe916475146110e77cdc2f22c2013"),
            ("ProjectSettings/ProjectVersion.txt",
                "506de9a75cce597f4b897deace2de3e4a1958bc71b788bec3630d82620d996c3"),
        };

        /// <summary>Validate all pinned inputs before extracting or running the Built-in oracle.</summary>
        public static void Validate(string projectRoot, bool relocated)
        {
            using var sha256 = SHA256.Create();
            foreach (var pin in Pins)
            {
                string mapped = RelocatedPath(pin.Path);
                string expected = relocated ? mapped : pin.Path;
                string alternate = relocated ? pin.Path : mapped;
                string fullPath = Path.Combine(projectRoot, expected);
                if (expected != alternate)
                    RejectAlternate(projectRoot, expected, alternate, fullPath);

                byte[] raw = ReadInput(fullPath, expected);
                byte[] normalized = relocated ? Normalize(raw, pin.Path, expected) : raw;
                string actual = BitConverter.ToString(sha256.ComputeHash(normalized)).Replace("-", "");
                if (!string.Equals(actual, pin.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw Invalid(expected,
                        $"SHA-256 mismatch. Expected {pin.Sha256}, got {actual.ToLowerInvariant()}.");
            }
        }

        private static string RelocatedPath(string original)
        {
            bool meta = original.EndsWith(".meta", StringComparison.Ordinal);
            string source = meta ? original.Substring(0, original.Length - 5) : original;
            string name = source switch
            {
                Hero => "HeroController.cs",
                "Assets/Scripts/Core/DashModel.cs" => "DashModel.cs",
                "Assets/Scripts/Target.cs" => "Target.cs",
                Settings => "LegacyDashSettings.cs",
                _ => null
            };
            return name == null ? original : Legacy + name + (meta ? ".meta" : "");
        }

        private static void RejectAlternate(string root, string expected, string alternate, string fullPath)
        {
            string alternatePath = Path.Combine(root, alternate);
            if (!File.Exists(alternatePath) && !Directory.Exists(alternatePath))
                return;
            string reason = File.Exists(fullPath) ? "ambiguous mapping" : "mixed or incorrect layout";
            throw Invalid(expected, $"{reason}. Remove the input at '{alternate}' for this mode.");
        }

        private static byte[] ReadInput(string fullPath, string relativePath)
        {
            try
            {
                return File.ReadAllBytes(fullPath);
            }
            catch (IOException ex)
            {
                throw Invalid(relativePath, $"Cannot read required input. {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                throw Invalid(relativePath, $"Cannot read required input. {ex.Message}");
            }
        }

        private static byte[] Normalize(byte[] raw, string original, string expected)
        {
            try
            {
                return original switch
                {
                    Hero => Utf8.GetBytes(Reverse(Utf8.GetString(raw), expected,
                        ("    public LegacyDashSettings settings;", "    public DashSettings settings;"))),
                    Settings => Utf8.GetBytes(Reverse(Utf8.GetString(raw), expected,
                        ("public class LegacyDashSettings : ScriptableObject",
                            "public class DashSettings : ScriptableObject"))),
                    Scene => Utf8.GetBytes(NormalizeScene(Utf8.GetString(raw), expected)),
                    SettingsAsset => Utf8.GetBytes(Reverse(Utf8.GetString(raw), expected,
                        (Field + RelocatedAssembly + "LegacyDashSettings", Field + OriginalAssembly + "DashSettings"))),
                    _ => raw
                };
            }
            catch (DecoderFallbackException)
            {
                throw Invalid(expected, "Relocated text is not valid UTF-8.");
            }
        }

        private static string NormalizeScene(string source, string path)
        {
            foreach (string type in new[] { "CameraTarget", "HeroController", "HeroVisual", "HudOverlay",
                         "Metrics", "SwordTrail", "Target" })
                source = ReverseIdentifier(source, path, type, type == "Target" ? 3 : 1);
            return source;
        }

        private static string ReverseIdentifier(string source, string path, string type, int count)
        {
            return Reverse(source, path,
                (Field + RelocatedAssembly + type, Field + OriginalAssembly + type), count);
        }

        private static string Reverse(string source, string path, (string From, string To) mapping, int count = 1)
        {
            var pattern = new Regex("^" + Regex.Escape(mapping.From) + "(?=\\r?$)", RegexOptions.Multiline);
            if (pattern.Matches(source).Count != count)
                throw Invalid(path, $"Expected {count} relocated occurrence(s) of '{mapping.From.TrimStart()}'.");
            return pattern.Replace(source, mapping.To);
        }

        private static InvalidDataException Invalid(string path, string reason)
        {
            return new InvalidDataException($"{path}: {reason}");
        }
    }
}
