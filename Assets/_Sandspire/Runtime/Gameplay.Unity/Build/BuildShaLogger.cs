using Sandspire.Gameplay.Unity.Build;
using UnityEngine;

namespace Sandspire.Infrastructure
{

public sealed class BuildShaLogger : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static async void StartLogging()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        var stamp = await BuildShaReader.ReadAsync();
        Debug.Log("SANDSPIRE BUILD_SHA " + (stamp.Sha ?? "none"));
    }
}
}
