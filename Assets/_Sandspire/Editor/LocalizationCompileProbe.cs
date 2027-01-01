using UnityEngine.Localization;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Sandspire.Editor
{
    internal static class LocalizationCompileProbe
    {
        internal static AsyncOperationHandle<string> Read(LocalizedString value)
        {
            return value.GetLocalizedStringAsync();
        }
    }
}
