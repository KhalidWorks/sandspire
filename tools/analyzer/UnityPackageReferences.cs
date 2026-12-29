using System;
using System.IO;
using System.Reflection;

namespace Sandspire.Analyzer;

internal static class UnityPackageReferences
{
    internal static string[] Newtonsoft()
    {
        const string staged = "/opt/sandspire-libs/unity-src/" +
            "com.unity.nuget.newtonsoft-json@3.2.2/Runtime/Newtonsoft.Json.dll";
        string supplied = Environment.GetEnvironmentVariable("SANDSPIRE_NEWTONSOFT_REFERENCE");
        string path = supplied ?? staged;
        if (!Path.IsPathFullyQualified(path) || Path.GetFileName(path) != "Newtonsoft.Json.dll")
            throw new InvalidDataException("Expected an absolute Newtonsoft.Json.dll path: " + path);
        try
        {
            File.GetAttributes(path);
        }
        catch (IOException error) when (supplied == null &&
            error is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
        if (AssemblyName.GetAssemblyName(path).Name != "Newtonsoft.Json")
            throw new InvalidDataException("Expected Newtonsoft.Json assembly metadata: " + path);
        return [path];
    }
}
