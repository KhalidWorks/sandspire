using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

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
        logger.StartCoroutine(logger.ReadStamp());
    }

    private IEnumerator ReadStamp()
    {
        using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/sandspire-sha.txt");
        yield return request.SendWebRequest();
        string sha = request.result == UnityWebRequest.Result.Success
            ? request.downloadHandler.text.TrimEnd('\r', '\n') : "none";
        Debug.Log("SANDSPIRE BUILD_SHA " + sha);
        Destroy(gameObject);
    }
}
}
