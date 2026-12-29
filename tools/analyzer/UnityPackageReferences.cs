using System;
using System.IO;

namespace Sandspire.Analyzer;

internal static class UnityPackageReferences
{
    internal static string[] Newtonsoft()
    {
        const string staged = "/opt/sandspire-libs/unity-src/" +
            "com.unity.nuget.newtonsoft-json@3.2.2/Runtime/Newtonsoft.Json.dll";
        string supplied = Environment.GetEnvironmentVariable("SANDSPIRE_NEWTONSOFT_REFERENCE");
        string path = supplied ?? staged;
        if (supplied != null && (!Path.IsPathFullyQualified(path) ||
            Path.GetFileName(path) != "Newtonsoft.Json.dll" || !File.Exists(path)))
            throw new InvalidDataException(
                "SANDSPIRE_NEWTONSOFT_REFERENCE must name an existing absolute Newtonsoft.Json.dll path.");
        return File.Exists(path) ? [path] : [];
    }
}
