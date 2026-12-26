using System;
using System.Threading.Tasks;
using Sandspire.Core;
using UnityEngine;
using UnityEngine.Networking;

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
            catch (Exception)
            {
                return new BuildShaReadResult(BuildShaStatus.Unreadable);
            }
        }

        private static async Task<string> ReadStampAsync()
        {
            await Awaitable.MainThreadAsync();
            using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/" + Stamp);
            await Awaitable.FromAsyncOperation(request.SendWebRequest());
            if (request.result == UnityWebRequest.Result.Success) return request.downloadHandler.text;
            if (request.responseCode == 404) return null;
            throw new InvalidOperationException("Unable to read build stamp.");
        }
    }
}
