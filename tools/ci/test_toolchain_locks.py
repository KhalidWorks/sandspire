from contextlib import redirect_stderr, redirect_stdout
from io import StringIO; import json
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase, main as run_tests, mock
import os
import hashlib
import zipfile
import runpy
import subprocess
import sys
from dependency_gate import LOCK, MANIFEST, POLICY, main
from toolchain_locks import ANALYZER, TESTS
ROOT = Path(__file__).resolve().parents[2]
EDITOR, REQUIREMENTS = "ProjectSettings/ProjectVersion.txt", "requirements.txt"
TOOLS, NOTICES = "tools.lock.json", "THIRD_PARTY_NOTICES.md"
NUGET, TEST_LOCK = (Path(name).with_name("packages.lock.json").as_posix() for name in (ANALYZER, TESTS))
PIN = "sample==1.0 --hash=sha256:"
FILES = (POLICY, MANIFEST, LOCK, EDITOR, ANALYZER, TESTS, NUGET, TEST_LOCK, "global.json", REQUIREMENTS, TOOLS, NOTICES)
class ToolchainTests(TestCase):
    def test_gate(self):
        cases = (
            ("", "", "", "DependencyGate: PASS"), (NUGET, "", None, "No such file"),
            (NUGET, '"version": 1', '"version": true', "version"),
            (NUGET, '[5.9.0,', '[6.0.0,', "requested"), (TEST_LOCK, "7JGDA0", "ZZGDA0", "contentHash"),
            (NUGET, '"net10.0": {', '"net10.0": {"Unapproved.Package": {},', "Unapproved.Package"),
            (REQUIREMENTS, "", "sample>=1.0\n", "sample>=1.0"), (REQUIREMENTS, "", PIN + "b" * 64, PIN),
            (EDITOR, "6000.6.10f1", "6000.6.11f1", "m_EditorVersion"),
            (EDITOR, "40e81493c67d", "000000000000", "m_EditorVersionWithRevision"),
            (TOOLS, ', "license": "PSF-2.0"', "", "Python license"), (NOTICES, "| Python | PSF-2.0 |", "", "Python"),
            (TOOLS, ', "license": "PSF-2.0"', "", "missing approved license"),
            (ANALYZER, "", "<Project />", "project declaration"),
            ("global.json", "10.0.404", "10.0.405", "sdk version"),
            ("global.json", "disable", "latestPatch", "rollForward"),
            (REQUIREMENTS, "", "--index-url https://example.invalid", "--index-url"),
            *((name, "", "", "unapproved NuGet source or MSBuild override") for name in
              ("NuGet.Config", "tools/Directory.Build.props", "tools/analyzer/Directory.Build.rsp",
               "tools/analyzer/tests/Directory.Build.targets", "Directory.Packages.props")),
        )
        for name, before, after, diagnostic in cases:
            with self.subTest(file=name, diagnostic=diagnostic), TemporaryDirectory() as tmp:
                inputs = {file: (ROOT / file).read_text(encoding="utf-8") for file in FILES}
                inputs[REQUIREMENTS] = ""; policy = json.loads(inputs[POLICY])
                policy["toolchain"]["pythonRequirements"] = []
                inputs[POLICY] = json.dumps(policy)
                if diagnostic == PIN:
                    pins = f'"pythonRequirements": ["{PIN}{"a" * 64}"]'
                    inputs[POLICY] = inputs[POLICY].replace('"pythonRequirements": []', pins)
                if diagnostic == "missing approved license":
                    inputs[POLICY] = inputs[POLICY].replace(before, after)
                if after is None:
                    del inputs[name]
                elif name:
                    inputs[name] = inputs[name].replace(before, after, 1) if before else after
                root, output = Path(tmp), StringIO()
                for file, content in inputs.items():
                    (root / file).parent.mkdir(parents=True, exist_ok=True)
                    (root / file).write_text(content, encoding="utf-8")
                with redirect_stdout(output), redirect_stderr(output):
                    self.assertEqual(main(root), int(bool(name)))
                self.assertIn(name, output.getvalue().replace("\\", "/"))
                self.assertIn(diagnostic, output.getvalue())
    def test_python_schema_lock(self):
        from toolchain_locks import check_python
        pin = PIN + "a" * 64
        with TemporaryDirectory() as tmp:
            path = Path(tmp) / REQUIREMENTS
            for text, approved, valid in [(pin, [pin], True), ("", [pin], False),
                                          (pin + "b", [pin], False), (pin, [], False)]:
                path.write_text(text, encoding="utf-8")
                if valid: check_python(path, approved)
                else:
                    with self.assertRaises(ValueError): check_python(path, approved)
    def test_locked_install_sources_and_failure(self):
        from toolchain_locks import prepare_python
        with mock.patch.object(Path, "is_dir", return_value=False):
            with mock.patch("subprocess.run") as install, mock.patch.dict(os.environ, {"PYTHONPATH": "bad"}):
                prepare_python(ROOT, "/tmp/target")
            args, kwargs = install.call_args
            self.assertIn("--require-hashes", args[0])
            self.assertIn("--only-binary=:all:", args[0])
            self.assertIn("--no-deps", args[0])
            self.assertNotIn("--no-index", args[0])
            self.assertNotIn("--find-links", args[0])
            self.assertNotIn("PYTHONPATH", kwargs["env"])
            self.assertTrue(kwargs["check"])
        script = ROOT / "tools/ci/run_all.py"
        with mock.patch("subprocess.call", return_value=0), mock.patch(
                "toolchain_locks.prepare_python", side_effect=subprocess.CalledProcessError(1, "pip")):
            with redirect_stderr(StringIO()) as error, self.assertRaises(SystemExit) as result:
                runpy.run_path(str(script), run_name="__main__")
        self.assertEqual(result.exception.code, 1)
        self.assertIn("Locked Python package installation failed", error.getvalue())
        with mock.patch("subprocess.call", return_value=0), mock.patch(
                "toolchain_locks.prepare_python", side_effect=ValueError("bad wheel")):
            with redirect_stderr(StringIO()) as error, self.assertRaises(SystemExit) as result:
                runpy.run_path(str(script), run_name="__main__")
        self.assertEqual(result.exception.code, 1)
        self.assertIn("Locked Python package installation failed", error.getvalue())

    def test_gate_precedes_installation(self):
        from toolchain_locks import check_python
        script = ROOT / "tools/ci/run_all.py"
        approved = PIN + "a" * 64
        with TemporaryDirectory() as tmp:
            path = Path(tmp) / REQUIREMENTS
            for pin in (approved, PIN.replace("sample", "other") + "a" * 64,
                        PIN.replace("1.0", "2.0") + "a" * 64, PIN + "b" * 64):
                path.write_text(pin, encoding="utf-8")
                events = []
                def gate(*args, **kwargs):
                    events.append("gate")
                    self.assertNotIn("PYTHONPATH", kwargs["env"])
                    try:
                        check_python(path, [approved])
                        return 0
                    except ValueError:
                        return 1
                def prepare(*args):
                    events.append("prepare")
                    raise ValueError("stop after preparation")
                with mock.patch("subprocess.call", side_effect=gate), mock.patch(
                        "toolchain_locks.prepare_python", side_effect=prepare), mock.patch(
                        "subprocess.run") as pip, mock.patch("toolchain_locks.extract_wheels") as extract:
                    with redirect_stderr(StringIO()), self.assertRaises(SystemExit):
                        runpy.run_path(str(script), run_name="__main__")
                self.assertEqual(events, ["gate", "prepare"] if pin == approved else ["gate"])
                pip.assert_not_called()
                extract.assert_not_called()

    def test_staged_wheel_extraction(self):
        from toolchain_locks import extract_wheels
        with TemporaryDirectory() as tmp:
            root = Path(tmp); wheels = root / "wheels"; wheels.mkdir()
            wheel = wheels / "sample.whl"; target = root / "target"
            for member in ("sample/module.py", "../escape", "/absolute"):
                with zipfile.ZipFile(wheel, "w") as archive:
                    archive.writestr(member, "content")
                digest = hashlib.sha256(wheel.read_bytes()).hexdigest()
                (root / REQUIREMENTS).write_text(PIN + digest, encoding="utf-8")
                if member == "sample/module.py":
                    extract_wheels(root, target, wheels)
                    self.assertEqual((target / member).read_text(), "content")
                    (root / REQUIREMENTS).write_text(PIN + "0" * 64, encoding="utf-8")
                    with self.assertRaisesRegex(ValueError, "sample==1.0"):
                        extract_wheels(root, target, wheels)
                else:
                    with self.assertRaisesRegex(ValueError, "Unsafe wheel member"):
                        extract_wheels(root, target, wheels)
if __name__ == "__main__":
    run_tests()
