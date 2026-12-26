using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Sandspire.Core;
using UnityEngine;

namespace Sandspire.Gameplay.Unity.Build
{
    public enum BuildShaStatus { Missing, Unreadable, Invalid, Available }

    public readonly struct BuildShaReadResult
    {
        public BuildShaStatus Status { get; }
        public string Sha { get; }

        internal BuildShaReadResult(BuildShaStatus status, string sha = null)
        {
            Status = status;
            Sha = sha;
        }
    }

    public static class BuildShaReader
    {
        private const string Stamp = "sandspire-sha.txt";

        public static Task<BuildShaReadResult> ReadAsync() => ReadAsync(ReadStampAsync);

        public static async Task<BuildShaReadResult> ReadAsync(Func<Task<string>> read)
        {
            try
            {
                string sha = (await read())?.TrimEnd('\r', '\n');
                if (sha == null) return new BuildShaReadResult(BuildShaStatus.Missing);
                return BuildSha.IsValid(sha)
                    ? new BuildShaReadResult(BuildShaStatus.Available, sha)
                    : new BuildShaReadResult(BuildShaStatus.Invalid);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is InvalidDataException)
            {
                return new BuildShaReadResult(BuildShaStatus.Unreadable);
            }
        }

        private static async Task<string> ReadStampAsync()
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                using var apk = ZipFile.OpenRead(Application.dataPath);
                var entry = apk.GetEntry("assets/" + Stamp);
                if (entry == null) return null;
                using var reader = new StreamReader(entry.Open());
                return await reader.ReadToEndAsync();
            }
            try
            {
                using var reader = File.OpenText(Path.Combine(Application.streamingAssetsPath, Stamp));
                return await reader.ReadToEndAsync();
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
    }
}
