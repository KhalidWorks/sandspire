using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Sandspire.Editor.Generators
{
    public static class FoundationGenerator
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        public static string ProjectRoot => Path.Combine(Application.dataPath, "_Sandspire");

        public static void Generate()
        {
            GenerateAt(ProjectRoot);
            AssetDatabase.Refresh();
            Debug.Log("Sandspire foundation generated.");
        }

        public static void GenerateAt(string root)
        {
            EnsureFolder(root, "");
            foreach (string folder in FoundationLayout.Folders())
                EnsureFolder(root, folder);

            foreach (var file in FoundationLayout.Files())
            {
                string path = Path.Combine(root, file.Key);
                EnsureFolder(root, file.Key.Substring(0, file.Key.LastIndexOf('/')));
                EnsureMeta(path, file.Key, false);
                byte[] bytes = Utf8.GetBytes(file.Value);
                if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))
                    File.WriteAllBytes(path, bytes);
            }
        }

        private static void EnsureFolder(string root, string relativePath)
        {
            string path = Path.Combine(root, relativePath);
            if (relativePath.Length != 0)
            {
                int separator = relativePath.LastIndexOf('/');
                EnsureFolder(root, separator < 0 ? "" : relativePath.Substring(0, separator));
            }

            Directory.CreateDirectory(path);
            EnsureMeta(path, relativePath, true);
        }

        private static void EnsureMeta(string path, string relativePath, bool folder)
        {
            string meta = path + ".meta";
            if (File.Exists(meta))
                return;

            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Utf8.GetBytes("Assets/_Sandspire/" + relativePath));
            string guid = BitConverter.ToString(hash, 0, 16).Replace("-", "").ToLowerInvariant();
            string marker = folder ? "folderAsset: yes\n" : "";
            File.WriteAllText(meta, $"fileFormatVersion: 2\nguid: {guid}\n{marker}", Utf8);
        }
    }
}
