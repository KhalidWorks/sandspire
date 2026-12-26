using Sandspire.Gameplay.Unity.Build;
using UnityEngine;

namespace Sandspire.Infrastructure
{

public sealed class BuildShaLogger : MonoBehaviour
{
#if UNITY_ANDROID && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
#endif
    private static void StartLogging()
    {
        var logger = new GameObject("BuildShaLogger").AddComponent<BuildShaLogger>();
        DontDestroyOnLoad(logger.gameObject);
        _ = logger.ReadStamp();
    }

    private async Awaitable ReadStamp()
    {
        try
        {
            var stamp = await BuildShaReader.ReadAsync();
            Debug.Log("SANDSPIRE BUILD_SHA " + (stamp.Sha ?? "none"));
        }
        finally { Destroy(gameObject); }
    }
}
}
