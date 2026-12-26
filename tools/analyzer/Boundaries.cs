using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public static class Boundaries
{
    internal static readonly HashSet<string> Pure = new(new[] {
        "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms",
        "Economy", "Progression", "Runs", "Content" }
        .Select(x => "Sandspire." + x), StringComparer.Ordinal);

    public static List<string> Check(string root, string[] files)
    {
        var errors = new List<string>();
        foreach (string file in files.OrderBy(x => x, StringComparer.Ordinal))
        {
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (!relative.StartsWith("Assets/_Sandspire/", StringComparison.Ordinal)) continue;
            string owner = Analysis.Assembly(root, file);
            if (!owner.StartsWith("Sandspire.", StringComparison.Ordinal))
            {
                errors.Add($"{relative}:1: source has no Sandspire assembly owner");
                continue;
            }
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file);
            CheckNamespaces(relative, owner, tree.GetRoot(), errors);
            if (Pure.Contains(owner)) CheckEngine(relative, tree.GetRoot(), errors);
        }
        return errors.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    static void CheckNamespaces(string path, string owner, SyntaxNode root, List<string> errors)
    {
        string expected = owner;
        string[] parts = path.Split('/');
        int feature = Array.IndexOf(parts, "Features");
        if (feature >= 0 && feature + 1 < parts.Length) expected = "Sandspire." + parts[feature + 1];
        foreach (var type in root.DescendantNodes().Where(t => t is BaseTypeDeclarationSyntax or
            DelegateDeclarationSyntax).Where(t => !t.Ancestors().OfType<BaseTypeDeclarationSyntax>().Any()))
        {
            string ns = string.Join(".", type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
                .Reverse().Select(n => n.Name.ToString()));
            if (ns != expected && !ns.StartsWith(expected + ".", StringComparison.Ordinal) &&
                !PreservedNamespace(path, owner, ns, type))
                Add(errors, path, type, $"namespace must be {expected} or a descendant");
            if (FeatureOwnerConflicts(parts, feature, expected, owner))
                Add(errors, path, type, $"feature {expected} conflicts with assembly {owner}");
        }
    }

    static bool PreservedNamespace(string path, string owner, string ns, SyntaxNode declaration)
    {
        const string gameplay = "Assets/_Sandspire/Runtime/Gameplay.Unity/";
        const string tests = "Assets/_Sandspire/Tests/Core/";
        string key = owner switch
        {
            "Sandspire.Gameplay.Unity" when path.StartsWith(gameplay, StringComparison.Ordinal) => "Gameplay/" +
                path[gameplay.Length..],
            "Sandspire.Tests.Core" when path.StartsWith(tests, StringComparison.Ordinal) =>
                "Tests/" + path[tests.Length..],
            _ => ""
        };
        string names = key switch
        {
            "Gameplay/Build/BuildSha.cs" => "Sandspire.Core.BuildSha",
            "Gameplay/Build/BuildShaLogger.cs" => "Sandspire.Infrastructure.BuildShaLogger",
            "Gameplay/Legacy/CameraTarget.cs" => "CameraTarget",
            "Gameplay/Legacy/DashModel.cs" =>
                "Sandspire.Core.DashTuning Sandspire.Core.HeroState Sandspire.Core.DashModel",
            "Gameplay/Legacy/Haptics.cs" => "Haptics",
            "Gameplay/Legacy/HeroController.cs" => "HeroController",
            "Gameplay/Legacy/HeroFrame.cs" => "HeroController",
            "Gameplay/Legacy/HeroVisual.cs" => "HeroVisual",
            "Gameplay/Legacy/HitStopRunner.cs" => "HitStop HitStopRunner HitStopDeadline",
            "Gameplay/Legacy/HudOverlay.cs" => "HudOverlay",
            "Gameplay/Legacy/LegacyDashSettings.cs" => "LegacyDashSettings",
            "Gameplay/Legacy/LegacyMovementTrace.cs" => "RoomState LegacyMovementTrace",
            "Gameplay/Legacy/Metrics.cs" => "Metrics",
            "Gameplay/Legacy/SwordTrail.cs" => "SwordTrail",
            "Gameplay/Legacy/Target.cs" => "Target FlyAway FadeLine",
            "Tests/BuildShaTests.cs" => "Sandspire.Tests.EditMode.BuildShaTests",
            "Tests/DashModelTests.cs" => "DashModelTests",
            "Tests/FoundationGateTests.cs" => "Sandspire.Tests.EditMode.FoundationGateTests",
            "Tests/HeroFrameTests.cs" => "HeroFrameTests",
            "Tests/OrdinaryHostedPassTests.cs" => "Sandspire.Tests.EditMode.OrdinaryHostedPassTests",
            _ => ""
        };
        if (declaration is not BaseTypeDeclarationSyntax type || type.Parent is BaseTypeDeclarationSyntax) return false;
        string identity = ns.Length == 0 ? type.Identifier.ValueText : ns + "." + type.Identifier.ValueText;
        return names.Split(' ').Contains(identity, StringComparer.Ordinal);
    }

    static bool FeatureOwnerConflicts(string[] parts, int feature, string expected, string owner) =>
        feature >= 0 && owner != FeatureOwner(parts, feature, expected);

    static string FeatureOwner(string[] parts, int feature, string expected)
    {
        if (feature + 2 >= parts.Length) return expected;
        return parts[feature + 2] switch
        {
            "Unity" => "Sandspire.Gameplay.Unity",
            "Tests" => "Sandspire.Tests.Core",
            _ => expected
        };
    }

    static void CheckEngine(string path, SyntaxNode root, List<string> errors)
    {
        foreach (var name in root.DescendantNodes().OfType<NameSyntax>())
        {
            if (name.Parent is NameSyntax) continue;
            string text = name.ToString().Replace("global::", "");
            if (new[] { "UnityEngine", "UnityEditor" }.Any(api =>
                text == api || text.StartsWith(api + ".", StringComparison.Ordinal)))
                Add(errors, path, name, $"{text}: Unity API forbidden in pure assembly");
        }
    }

    static void Add(List<string> errors, string path, SyntaxNode node, string message)
    {
        int line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        errors.Add($"{path}:{line}: {message}");
    }
}
