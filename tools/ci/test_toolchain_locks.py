from contextlib import redirect_stderr, redirect_stdout
from io import StringIO; import json
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase, main as run_tests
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
if __name__ == "__main__":
    run_tests()
