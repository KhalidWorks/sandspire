import hashlib
import io
import json
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path
from dependency_gate import LOCK, MANIFEST, POLICY, main
from toolchain_locks import ANALYZER, TESTS

ROOT = Path(__file__).resolve().parents[2]
DLL = "Assets/Runtime/Example.DLL"
AAR = "Packages/com.example.sdk/Android/Example.AAR"
FRAMEWORK = "Assets/Plugins/Example.FRAMEWORK"

class PluginInventoryTests(unittest.TestCase):
    def setUp(self):
        self.root = Path(self.enterContext(tempfile.TemporaryDirectory()))
        self.pins, self.approvals = {}, {}
        for name in (MANIFEST, LOCK):
            self.write(name, b'{"dependencies": {}}')
        self.toolchain = json.loads((ROOT / POLICY).read_text(encoding="utf-8"))["toolchain"]
        for name in ("global.json", "ProjectSettings/ProjectVersion.txt", "requirements.txt",
                     "THIRD_PARTY_NOTICES.md", "tools.lock.json", ANALYZER, TESTS):
            self.write(name, (ROOT / name).read_bytes())
        for project in (ANALYZER, TESTS):
            lock = Path(project).with_name("packages.lock.json")
            self.write(lock, (ROOT / lock).read_bytes())

    def write(self, name, data=b"fixture"):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)

    def register(self, name, fingerprint=None):
        self.pins[name] = {
            "kind": Path(name).suffix.lower()[1:], "identity": "com.example.sdk", "version": "1.0.0",
            "source": "https://example.invalid/sdk/1.0.0", "license": "MIT",
            "sha256": fingerprint or hashlib.sha256(b"fixture").hexdigest(),
        }
        self.approvals[name] = {"license": "MIT", "approval": "Fixture ADR and owner approval"}

    def run_gate(self, name=None, reason=None):
        policy = {
            "defaultRegistry": "https://packages.unity.com", "scopedRegistries": [],
            "builtinModules": {"version": "1.0.0", "direct": [], "transitive": []},
            "packages": {}, "edges": {}, "plugins": self.pins, "pluginLicenseApprovals": self.approvals,
            "toolchain": self.toolchain,
        }
        self.write(POLICY, json.dumps(policy).encode())
        output = io.StringIO()
        with redirect_stdout(output), redirect_stderr(output):
            status = main(self.root)
        expected = "PASS" if name is None else f"{name}: {reason}"
        self.assertEqual(status, int(name is not None))
        self.assertIn(f"DependencyGate: {expected}", output.getvalue())

    def test_empty_inventory_ignores_cache_and_build_outputs(self):
        self.write("Library/PackageCache/Ignored.dll")
        self.write("Builds/Android/Ignored.so")
        self.run_gate()

    def test_registered_dll_and_native_plugin_then_changed_binary(self):
        for name in (DLL, AAR):
            self.write(name)
            self.register(name)
        self.run_gate()
        self.write(DLL, b"changed")
        self.run_gate(DLL, "SHA-256 fingerprint mismatch")

    def test_unregistered_dll_and_native_plugin(self):
        for name in (DLL, AAR):
            self.write(name)
            self.run_gate(name, "unregistered plug-in")
            (self.root / name).unlink()

    def test_missing_and_unapproved_license(self):
        self.write(DLL)
        self.register(DLL)
        self.approvals[DLL]["license"] = "BSD-3-Clause"
        self.run_gate(DLL, "unapproved plug-in license")
        del self.approvals[DLL]
        self.run_gate(DLL, "missing approved license record")

    def test_container_is_one_item_and_covers_extensionless_members(self):
        member = f"{FRAMEWORK}/Example"
        self.write(member)
        row = f'["Example","file","{hashlib.sha256(b"fixture").hexdigest()}"]\n'
        self.register(FRAMEWORK, hashlib.sha256(row.encode()).hexdigest())
        self.run_gate()
        self.write(member, b"changed")
        self.run_gate(FRAMEWORK, "SHA-256 fingerprint mismatch")

if __name__ == "__main__":
    unittest.main()
