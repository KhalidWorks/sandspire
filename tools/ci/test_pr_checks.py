import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

import check_pr

SCRIPT = Path(__file__).with_name("check_asmdef_deps.py").resolve()


class Checks(unittest.TestCase):
    def test_delivery_fields_scope_and_shas(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            task = root / "task.md"
            task.write_text("## Allowed paths\n- `tools/`\n## Tests\n", encoding="utf-8")
            report = root / "report.json"
            review = root / "review.json"
            fields = ("task", "scope", "implementer", "implementation_sha", "files", "tests", "results",
                      "build", "evidence", "remaining")
            data = {field: "provided" for field in fields}
            data.update(task=str(task), implementation_sha="abc")
            report.write_text(json.dumps(data), encoding="utf-8")
            review.write_text(json.dumps(dict.fromkeys(
                ("reviewer", "status", "review_sha", "p0_p1", "manual_coverage"), "abc")), encoding="utf-8")
            args = type("Args", (), dict(task=str(task), report=str(report), review=str(review),
                                          base="base", head="head"))()
            def fake_git(*cmd):
                if cmd[0] == "rev-parse":
                    return "abc" if cmd[1] != "base^{commit}" else "def"
                if cmd[1] == "--name-status":
                    return "M\0tools/file.py\0"
                return "1\t0\ttools/file.py\n"
            with mock.patch.object(check_pr, "git", side_effect=fake_git):
                self.assertEqual(check_pr.check(args), [])
                data.pop("build")
                data["implementation_sha"] = "old"
                report.write_text(json.dumps(data), encoding="utf-8")
                errors = check_pr.check(args)
                self.assertTrue(any("report.build" in error for error in errors))
                self.assertTrue(any("implementation_sha" in error for error in errors))

    def test_asmdef_flag_guid_and_cycle(self):
        with tempfile.TemporaryDirectory() as directory:
            assets = Path(directory) / "Assets"
            assets.mkdir()
            def write(name, refs, pure=True):
                path = assets / (name + ".asmdef")
                path.write_text(json.dumps({"name": "Sandspire." + name, "references": refs,
                                            "noEngineReferences": pure}), encoding="utf-8")
                path.with_suffix(".asmdef.meta").write_text("guid: " + name.lower(), encoding="utf-8")
            write("Foundation", [])
            write("Contracts", ["GUID:foundation"])
            def run():
                return subprocess.run([sys.executable, str(SCRIPT)], cwd=directory, capture_output=True, text=True)
            self.assertEqual(run().returncode, 0)
            write("Foundation", ["Sandspire.Contracts"], False)
            result = run()
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("dependency cycle", result.stdout)
            self.assertIn("noEngineReferences", result.stdout)


if __name__ == "__main__":
    unittest.main()
