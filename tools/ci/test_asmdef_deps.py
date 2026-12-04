"""Exercise assembly graph validation using isolated project fixtures."""
import json
import pathlib
import subprocess
import sys
import tempfile
import unittest

CHECK = pathlib.Path(__file__).with_name("check_asmdef_deps.py").resolve()


class AssemblyChecks(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self.temp.name)
        (self.root / "Assets").mkdir()
        self.addCleanup(self.temp.cleanup)
        self.external_policy([("Sandspire.Foundation", "references", "External")])
        self.policy([(f"Sandspire.Tests.{source}", f"Sandspire.{target}") for source, target in (
            ("Core", "Foundation"), ("Core", "Movement"), ("Core", "Combat"),
            ("PlayMode", "Foundation"), ("PlayMode", "Gameplay.Unity"),
            ("Editor", "Foundation"), ("Editor", "Editor"))])

    def external_policy(self, entries):
        path = self.root / "Assets/_Sandspire/Editor/Generators/FoundationLayout.cs"
        path.parent.mkdir(parents=True, exist_ok=True)
        rows = "".join(f'("{c}", "{f}", "{t}"),\n' for c, f, t in entries)
        path.write_text("public static readonly (string Consumer, string Field, string Target)[] "
                        "ExternalReferences = {" + rows + "};", encoding="utf-8")
        return path

    def policy(self, entries):
        path = self.root / "Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs"
        path.parent.mkdir(parents=True, exist_ok=True)
        rows = "".join(f'("{source}", "{target}", "fixture", 1, "fixture"),\n' for source, target in entries)
        path.write_text("namespace Sandspire.Editor.Generators { public static class TestAssemblyReferenceAllowlist {"
                        " public static readonly (string SourceAssembly, string TargetAssembly, string ConsumingRow,"
                        " int Quota, string BaselineRow)[] Entries = {" + rows + "}; } }", encoding="utf-8")
        return path

    def assembly(self, name, refs=(), pure=True, guid=None):
        path = self.root / "Assets" / (name + ".asmdef")
        path.write_text(json.dumps({"name": name, "references": refs, "noEngineReferences": pure}))
        if guid:
            pathlib.Path(str(path) + ".meta").write_text("guid: " + guid + "\n")

    def run_check(self):
        return subprocess.run(
            [sys.executable, str(CHECK), str(self.root)], cwd=CHECK.parent, capture_output=True, text=True
        )

    def test_names_and_guids(self):
        self.assembly("Sandspire.Foundation", guid="abc")
        self.assembly("Sandspire.Contracts", ["GUID:abc"])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly("Sandspire.Contracts", ["Sandspire.Foundation"])
        self.assertEqual(self.run_check().returncode, 0)

    def test_missing_and_engine_flag(self):
        self.assembly("Sandspire.Content", ["Sandspire.Foundation"], pure=False)
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("missing or ambiguous internal reference", result.stdout)
        self.assertIn("noEngineReferences", result.stdout)
        self.assembly("Sandspire.Content", ["GUID:missing"])
        self.assertIn("unresolved or ambiguous", self.run_check().stdout)

    def test_cycles_and_forbidden(self):
        self.assembly("Sandspire.Foundation", ["Sandspire.Presentation"])
        self.assembly("Sandspire.Presentation", ["Sandspire.Foundation"])
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("dependency cycle", result.stdout)
        self.assertIn("forbidden refs", result.stdout)

        self.assembly("Sandspire.Foundation", ["Sandspire.Tests.Core"])
        self.assembly("Sandspire.Presentation")
        self.assembly("Sandspire.Tests.Core")
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("forbidden refs: ['Sandspire.Tests.Core']", result.stdout)
        self.assertIn("Sandspire.Foundation.asmdef", result.stdout)
    def test_ceiling(self):
        names = ["Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms", "Economy"]
        for name in names:
            self.assembly("Sandspire." + name)
        self.assembly("Sandspire.Runs", ["Sandspire." + name for name in names])
        self.assertIn("7 internal refs (max 6)", self.run_check().stdout)

    def test_test_assembly_targets(self):
        for name in ("Foundation", "Movement", "Combat", "Presentation"):
            self.assembly("Sandspire." + name)
        self.assembly("Sandspire.Tests.Core", ["Sandspire.Foundation", "Sandspire.Movement", "Sandspire.Combat"])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly("Sandspire.Tests.Core", ["Sandspire.Presentation"])
        self.assertIn("forbidden test refs", self.run_check().stdout)

    def test_playmode_and_editor_targets(self):
        for name in ("Foundation", "Gameplay.Unity", "Editor", "Presentation"):
            self.assembly("Sandspire." + name)
        for area in ("PlayMode", "Editor"):
            name = "Sandspire.Tests." + area
            target = "Sandspire.Gameplay.Unity" if area == "PlayMode" else "Sandspire.Editor"
            self.assembly(name, ["Sandspire.Foundation", target])
            self.assertEqual(self.run_check().returncode, 0)
            self.assembly(name, ["Sandspire.Presentation"])
            self.assertIn("forbidden test refs", self.run_check().stdout)
            self.assembly(name, [target])

    def test_candidate_policy_swap(self):
        self.assembly("Sandspire.Foundation")
        self.assembly("Sandspire.Tests.Core", ["Sandspire.Foundation"])
        self.policy([("Sandspire.Tests.Core", "Sandspire.Foundation")])
        self.assertEqual(self.run_check().returncode, 0)
        self.policy([])
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        for text in ("Sandspire.Tests.Core", "Sandspire.Foundation",
                     "missing policy membership", "forbidden test refs"):
            self.assertIn(text, result.stdout)

    def test_invalid_policy_fails(self):
        for reason in ("missing", "unreadable", "malformed"):
            with self.subTest(reason=reason):
                path = self.policy([])
                if reason == "missing":
                    path.unlink()
                elif reason == "unreadable":
                    path.unlink()
                    path.mkdir()
                else:
                    path.write_text("invalid", encoding="utf-8")
                result = self.run_check()
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(str(path), result.stdout)
                self.assertIn(reason, result.stdout)
                if path.is_dir():
                    path.rmdir()

    def test_listed_dag(self):
        source = "Sandspire.Tests.Core"
        targets = ["Sandspire." + name for name in (
            "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies", "Bosses")]
        for target in targets:
            self.assembly(target)
        self.assembly(source, targets)
        self.policy([(source, target) for target in targets])
        self.assertEqual(self.run_check().returncode, 0)

    def test_membership_with_same_edge_count(self):
        source = "Sandspire.Tests.Core"
        listed, unlisted = "Sandspire.Movement", "Sandspire.Combat"
        for target in (listed, unlisted):
            self.assembly(target)
        self.policy([(source, listed)])
        self.assembly(source, [listed])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly(source, [unlisted])
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        for text in (source, unlisted, "missing policy membership"):
            self.assertIn(text, result.stdout)

    def test_foundation_and_contracts_require_membership(self):
        source = "Sandspire.Tests.Core"
        targets = ["Sandspire.Foundation", "Sandspire.Contracts"]
        for target in targets:
            self.assembly(target)
        self.assembly(source, targets)
        self.policy([(source, target) for target in targets])
        self.assertEqual(self.run_check().returncode, 0)
        for omitted in targets:
            with self.subTest(omitted=omitted):
                self.policy([(source, target) for target in targets if target != omitted])
                result = self.run_check()
                self.assertNotEqual(result.returncode, 0)
                for text in (source, omitted, "missing policy membership"):
                    self.assertIn(text, result.stdout)

    def test_legacy_editmode_path(self):
        path = self.root / "Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef"
        path.parent.mkdir(parents=True)
        path.write_text(json.dumps({"name": "Sandspire.Tests.EditMode", "references": ["Sandspire.Missing"]}))
        result = self.run_check()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef", result.stdout)
        self.assertIn("Sandspire.Missing", result.stdout)
    def test_package_guid(self):
        package = self.root / "Packages"
        package.mkdir()
        (package / "External.asmdef").write_text(json.dumps({"name": "External"}))
        (package / "External.asmdef.meta").write_text("guid: abc\n")
        self.assembly("Sandspire.Foundation", ["GUID:abc"])
        self.assertEqual(self.run_check().returncode, 0)

    def test_ambiguous_guid(self):
        self.assembly("Sandspire.Foundation", guid="abc")
        self.assembly("Sandspire.Contracts", guid="abc")
        self.assembly("Sandspire.Content", ["GUID:abc"])
        self.assertIn("ambiguous", self.run_check().stdout)

    def test_external_policy(self):
        grants = [("Sandspire.UI", "references", "Unity.Localization"),
                  ("Sandspire.Content", "precompiledReferences", "nunit.framework.dll")]
        self.external_policy(grants)
        self.assembly("Sandspire.UI", ["Unity.Localization"])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly("Sandspire.Presentation", ["Unity.Localization"])
        result = self.run_check()
        for part in ("Sandspire.Presentation", "references", "Unity.Localization", "unauthorized"):
            self.assertIn(part, result.stdout)
        self.assembly("Sandspire.Presentation", ["Unity.Addressables"])
        self.assertIn("unknown external", self.run_check().stdout)

    def test_external_policy_uses_candidate_source(self):
        self.assembly("Sandspire.UI", ["Unity.Localization"])
        path = self.external_policy([("Sandspire.UI", "references", "Unity.Localization")])
        self.assertEqual(self.run_check().returncode, 0)
        self.external_policy([])
        self.assertNotEqual(self.run_check().returncode, 0)
        for reason in ("missing", "unreadable", "malformed", "ambiguous"):
            path = self.external_policy([])
            if reason == "missing":
                path.unlink()
            elif reason == "unreadable":
                path.unlink()
                path.mkdir()
            elif reason == "malformed":
                path.write_text("invalid")
            else:
                path.write_text(path.read_text() * 2)
            result = self.run_check()
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(str(path), result.stdout)
            self.assertIn(reason, result.stdout)
            if path.is_dir():
                path.rmdir()

    def test_reference_resolution(self):
        self.external_policy([("Sandspire.UI", "references", "External")])
        self.assembly("External", guid="abc")
        for ref in ("External", "GUID:abc"):
            self.assembly("Sandspire.UI", [ref])
            self.assertEqual(self.run_check().returncode, 0)
            self.assembly("Sandspire.Presentation", [ref])
            self.assertIn("unauthorized", self.run_check().stdout)
            self.assembly("Sandspire.Presentation")
        self.assembly("Sandspire.UI", ["GUID:missing"])
        self.assertIn("unresolved or ambiguous", self.run_check().stdout)
        self.assembly("Other", guid="abc")
        self.assembly("Sandspire.UI", ["GUID:abc"])
        self.assertIn("ambiguous", self.run_check().stdout)

    def test_external_refs_excluded_from_counts(self):
        names = ["Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms", "Economy", "Progression",
                 "Runs", "Content", "Presentation"]
        for name in names:
            self.assembly("Sandspire." + name)
        self.external_policy([("Sandspire.Gameplay.Unity", "references", "External")])
        for count in (10, 11):
            self.assembly("Sandspire.Gameplay.Unity", ["Sandspire." + n for n in names[:count]] + ["External"])
            output = self.run_check().stdout
            self.assertEqual("11 internal refs (max 10)" in output, count == 11)
        self.assembly("Sandspire.Runs", ["Sandspire." + n for n in names[:7]])
        self.assertIn("7 internal refs (max 6)", self.run_check().stdout)
        self.assembly("Sandspire.Content", ["Sandspire." + n for n in names[:5]])
        self.assertIn("5 internal refs (max 4)", self.run_check().stdout)

    def test_production_to_test_references(self):
        self.assembly("Sandspire.Tests.EditMode")
        for source in ("Sandspire.Foundation", "Sandspire.Editor", "Sandspire.Composition"):
            self.assembly(source, ["Sandspire.Tests.EditMode"])
            output = self.run_check().stdout
            for part in (source, "Sandspire.Tests.EditMode", "production-to-test"):
                self.assertIn(part, output)
            self.assembly(source)

    def test_external_refs_excluded_from_dag(self):
        self.external_policy([("Sandspire.Presentation", "references", "External")])
        self.assembly("Sandspire.Foundation")
        self.assembly("Sandspire.Presentation", ["Sandspire.Foundation", "External"])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly("Sandspire.Foundation", ["Sandspire.Presentation"])
        self.assertIn("dependency cycle", self.run_check().stdout)

    def test_no_engine_references(self):
        self.external_policy([("Sandspire.Content", "references", "Unity.Newtonsoft.Json")])
        self.assembly("Sandspire.Content", ["Unity.Newtonsoft.Json"])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly("Sandspire.Content", ["Unity.Newtonsoft.Json"], pure=False)
        self.assertIn("noEngineReferences", self.run_check().stdout)
        path = self.root / "Assets/Sandspire.Content.asmdef"
        data = json.loads(path.read_text())
        del data["noEngineReferences"]
        path.write_text(json.dumps(data))
        self.assertIn("noEngineReferences", self.run_check().stdout)


if __name__ == "__main__":
    unittest.main()
