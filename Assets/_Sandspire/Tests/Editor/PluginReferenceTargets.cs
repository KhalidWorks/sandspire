using System.IO;
using System.Linq;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Sandspire.Tests.Editor
{
    internal static class PluginReferenceTargets
    {
        internal static (bool editor, bool android)? Read(string path, string root, PackageInfo package = null)
        {
            string prefix = package == null ? "Assets/" : "Packages/" + package.name + "/";
            string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (!(AssetImporter.GetAtPath(prefix + relative) is PluginImporter importer)) return null;
            return (importer.GetCompatibleWithEditor(), importer.GetCompatibleWithPlatform(BuildTarget.Android));
        }

        internal static string Failure((bool metadata, (bool editor, bool android)? targets)[] candidates)
        {
            int editor = candidates.Count(item => item.targets?.editor ?? true);
            int android = candidates.Count(item => item.targets?.android ?? true);
            if (editor > 1 || android > 1) return "ambiguous reference";
            if (candidates.Any(item => !item.metadata)) return "missing metadata";
            if (editor == 0 || android == 0) return "missing reference";
            return null;
        }
    }
}
