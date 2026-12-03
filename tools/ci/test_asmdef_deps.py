"""Exercise assembly graph validation using isolated project fixtures."""
import json
import pathlib
import shutil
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
        self.policy = self.root / "Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs"
        self.policy.parent.mkdir(parents=True)
        shutil.copy(CHECK.parents[2] / self.policy.relative_to(self.root), self.policy)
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
        self.assembly("Sandspire.Tests.EditMode"); self.assembly("Sandspire.Composition", ["Sandspire.Tests.EditMode"])
        self.assertIn("production assembly references tests", self.run_check().stdout)

    def test_ceiling(self):
        names = ["Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms", "Economy"]
        for name in names:
            self.assembly("Sandspire." + name)
        self.assembly("Sandspire.Runs", ["Sandspire." + name for name in names])
        self.assertIn("7 internal refs (max 6)", self.run_check().stdout)

    def test_baseline_policy_matches_current_edges(self):
        rows = [line.strip().strip('",').split("|") for line in self.policy.read_text().splitlines()
                if line.strip().startswith('"Sandspire.Tests.')]
        expected = set(
            "Core:Foundation PlayMode:Foundation PlayMode:Gameplay.Unity Editor:Foundation Editor:Editor".split())
        self.assertEqual({r[0][16:] + ":" + r[1][10:] for r in rows if r[2:] == ["PR-006EAA", "35"]}, expected)
        for _, target, _, _ in rows: self.assembly(target)
        for source in {row[0] for row in rows}: self.assembly(source, [r[1] for r in rows if r[0] == source])
        self.assertEqual(self.run_check().returncode, 0)

    def test_candidate_policy_controls_membership(self):
        self.assembly("Sandspire.Foundation"); self.assembly("Sandspire.Tests.Core", ["Sandspire.Foundation"])
        self.assertEqual(self.run_check().returncode, 0)
        self.policy.write_text(self.policy.read_text().replace('Core|Sandspire.Foundation|', 'Core|Sandspire.Rooms|'))
        self.assertNotEqual(self.run_check().returncode, 0)

    def test_invalid_policy_fails_closed(self):
        for content in (None, "corrupt", self.policy.read_text().replace("|35", "|zero")):
            if content is None: self.policy.unlink()
            else: self.policy.write_text(content)
            result = self.run_check()
            self.assertNotEqual(result.returncode, 0); self.assertIn("policy", result.stdout)

    def test_membership_governs_dag(self):
        targets = ["Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies", "Bosses"]
        for target in targets + ["Rooms"]: self.assembly("Sandspire." + target, guid=target)
        source = "Sandspire.Tests.Core"
        entries = ''.join(f'        "{source}|Sandspire.{target}|PR-TEST|35",\n' for target in targets[1:])
        self.policy.write_text(self.policy.read_text().replace('    };', entries + '    };'))
        self.assembly(source, ["GUID:" + target for target in targets])
        self.assertEqual(self.run_check().returncode, 0)
        self.assembly(source, ["GUID:" + target for target in targets[:-1] + ["Rooms"]])
        result = self.run_check(); self.assertNotEqual(result.returncode, 0)
        for text in (source, "Sandspire.Rooms", "membership"): self.assertIn(text, result.stdout)
        for target in ("Foundation", "Contracts"):
            self.assembly(source, ["Sandspire." + target])
            original = self.policy.read_text()
            self.policy.write_text(original.replace(f'{source}|Sandspire.{target}|', f'{source}|Sandspire.X|'))
            self.assertIn("membership", self.run_check().stdout)
            self.policy.write_text(original)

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
