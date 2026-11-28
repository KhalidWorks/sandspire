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


if __name__ == "__main__":
    unittest.main()
