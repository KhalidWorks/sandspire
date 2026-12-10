"""Offline tests for UPM policy and lock consistency."""

import hashlib
import json
import tempfile
import unittest
from pathlib import Path

from dependency_gate import ADDRESSABLES, LOCALIZATION, LOCK, MANIFEST, POLICY, GateError, check

CAMERA = "com.unity.cinemachine"
TESTS = "com.unity.test-framework"
EXTRA = "com.example.extra"
REGISTRY = "https://packages.unity.com"


class DependencyGateTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.policy = {
            "defaultRegistry": REGISTRY,
            "scopedRegistries": [],
            "plugins": {},
            "pluginLicenseApprovals": {},
            "builtinModules": {"version": "1.0.0", "direct": [], "transitive": []},
            "packages": {
                CAMERA: {"source": "builtin", "version": "6.6.0", "request": "3.1.8"},
                TESTS: {"source": "builtin", "version": "1.8.0"},
            },
            "edges": {CAMERA: {TESTS: "1.4.6"}},
        }
        self.manifest = {"dependencies": {CAMERA: "3.1.8"}}
        self.records = {
            CAMERA: self.record("6.6.0", 0, {TESTS: "1.4.6"}),
            TESTS: self.record("1.8.0", 1),
        }

    def write(self, filename, value):
        path = self.root / filename
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(value), encoding="utf-8")

    @staticmethod
    def record(version, depth, dependencies=None, **fields):
        return {"version": version, "depth": depth, "source": "builtin", "dependencies": dependencies or {}} | fields

    def write_project(self):
        self.write(POLICY, self.policy)
        self.write(MANIFEST, self.manifest)
        self.write(LOCK, {"dependencies": self.records})

    def rejected(self, message):
        self.write_project()
        with self.assertRaisesRegex(GateError, message):
            check(self.root)

    def pin_localization_fixture(self):
        self.manifest["dependencies"][LOCALIZATION] = "1.5.14"
        self.policy["packages"][LOCALIZATION] = {"source": "registry", "version": "1.5.14", "request": "1.5.14"}
        self.policy["packages"][ADDRESSABLES] = {"source": "registry", "version": "2.11.2"}
        self.policy["edges"][LOCALIZATION] = {ADDRESSABLES: "1.25.0"}
        self.records[LOCALIZATION] = self.record("1.5.14", 0, self.policy["edges"][LOCALIZATION],
                                                 source="registry", url=REGISTRY)
        self.records[ADDRESSABLES] = self.record("2.11.2", 1, source="registry", url=REGISTRY)
        self.write_project()
        self.policy["p0LocalizationResolution"] = {
            field: hashlib.sha256((self.root / filename).read_bytes()).hexdigest()
            for filename, field in ((MANIFEST, "manifestSha256"), (LOCK, "lockSha256"))
        }

    def test_p0_localization_locked_resolution(self):
        self.pin_localization_fixture()
        self.write_project()
        check(self.root)
        self.policy["packages"][TESTS]["version"] = "1.8.1"
        self.records[TESTS]["version"] = "1.8.1"
        self.rejected(r"packages-lock\.json: P0 Localization full-resolution mismatch")

    def test_p0_rejects_direct_addressables(self):
        self.pin_localization_fixture()
        self.manifest["dependencies"][ADDRESSABLES] = "2.11.2"
        self.rejected(r"manifest\.json com\.unity\.addressables: P0 forbids a direct Addressables root")

    def test_p0_rejects_other_addressables_edge(self):
        self.pin_localization_fixture()
        self.records[CAMERA]["dependencies"][ADDRESSABLES] = "1.25.0"
        self.rejected(r"com\.unity\.cinemachine -> com\.unity\.addressables: unapproved edge")

    def test_accepts_approved_graph_with_distinct_requests_and_resolutions(self):
        self.write_project()
        check(self.root)

    def test_rejects_unknown_direct_package(self):
        self.manifest["dependencies"]["com.unity.modules.extra"] = "1.0.0"
        self.rejected(r"manifest\.json.*unapproved package 'com\.unity\.modules\.extra'")

    def test_rejects_unknown_transitive_package(self):
        self.records[EXTRA] = self.record("1.0.0", 1)
        self.rejected(r"packages-lock\.json.*unapproved package 'com\.example\.extra'")

    def test_rejects_undeclared_embedded_package(self):
        self.write(f"Packages/{EXTRA}/package.json", {"name": EXTRA, "version": "1.0.0"})
        self.rejected(r"package\.json.*unapproved package 'com\.example\.extra'")

    def test_approved_embedded_package_is_a_root_without_a_manifest_request(self):
        self.policy["packages"][EXTRA] = {"source": "embedded", "version": "1.0.0", "folder": EXTRA}
        self.records[EXTRA] = self.record(f"file:{EXTRA}", 0, source="embedded")
        self.write(f"Packages/{EXTRA}/package.json", {"name": EXTRA, "version": "1.0.0"})
        self.write_project()
        check(self.root)
        self.write(f"Packages/{EXTRA}/package.json", {"name": EXTRA, "version": "2.0.0"})
        with self.assertRaisesRegex(GateError, r"package\.json.*version.*2\.0\.0"):
            check(self.root)

    def test_rejects_unapproved_scoped_registry(self):
        self.manifest["scopedRegistries"] = [{"name": "custom", "url": "https://example.com", "scopes": ["com.unity"]}]
        self.rejected(r"manifest\.json.*unapproved scoped registry.*https://example\.com")

    def test_rejects_default_registry_override(self):
        self.manifest["registry"] = "https://example.com"
        self.rejected(r"manifest\.json registry.*https://example\.com")

    def test_registry_lock_url_must_match_the_approved_manifest_route(self):
        url = "https://example.com"
        registry = {"name": "custom", "url": url, "scopes": ["com.unity.cinemachine"]}
        self.policy["scopedRegistries"] = [registry]
        self.manifest["scopedRegistries"] = [registry]
        self.policy["packages"][CAMERA].update(source="registry", url=url)
        self.records[CAMERA].update(source="registry", url=url)
        self.write_project()
        check(self.root)
        self.records[CAMERA]["url"] = REGISTRY
        self.rejected(r"packages-lock\.json.*cinemachine registry URL")
        self.records[CAMERA]["url"] = url
        del self.manifest["scopedRegistries"]
        self.rejected(r"packages-lock\.json.*cinemachine manifest registry route")

    def test_rejects_unapproved_sources(self):
        for source in ("git", "local", "local-tarball"):
            with self.subTest(source=source):
                self.records[CAMERA]["source"] = source
                self.rejected(rf"packages-lock\.json.*cinemachine source.*{source}")

    def test_rejects_floating_git_even_when_policy_lists_it(self):
        request = "https://example.com/camera.git#main"
        self.policy["packages"][CAMERA].update(source="git", request=request)
        self.manifest["dependencies"][CAMERA] = request
        self.rejected(r"manifest\.json.*Git requires a full commit.*#main")

    def test_pinned_git_must_match_lock_hash(self):
        commit = "1234567890abcdef" * 2 + "12345678"
        request = f"https://example.com/camera.git#{commit}"
        self.policy["packages"][CAMERA].update(source="git", request=request)
        self.manifest["dependencies"][CAMERA] = request
        self.records[CAMERA].update(source="git", version=request, hash=commit)
        self.write_project()
        check(self.root)
        self.records[CAMERA]["hash"] = "f" * 40
        self.rejected(r"packages-lock\.json.*cinemachine Git hash")

    def test_rejects_unapproved_edge_between_approved_packages(self):
        self.records[TESTS]["dependencies"][CAMERA] = "3.1.8"
        self.rejected(r"test-framework -> com\.unity\.cinemachine: unapproved edge request")

    def test_rejects_wrong_edge_request(self):
        self.records[CAMERA]["dependencies"][TESTS] = "1.8.0"
        self.rejected(r"cinemachine -> com\.unity\.test-framework request.*1\.8\.0.*1\.4\.6")

    def test_rejects_missing_approved_edge(self):
        self.records[CAMERA]["dependencies"].clear()
        self.rejected(r"cinemachine -> com\.unity\.test-framework: missing approved request")

    def test_rejects_absent_lock(self):
        self.write_project()
        (self.root / LOCK).unlink()
        with self.assertRaisesRegex(GateError, r"packages-lock\.json"):
            check(self.root)

    def test_rejects_invalid_lock_dependencies(self):
        self.write_project()
        self.write(LOCK, {"dependencies": []})
        with self.assertRaisesRegex(GateError, r"packages-lock\.json dependencies.*expected an object"):
            check(self.root)

    def test_rejects_missing_lock_record_field(self):
        del self.records[CAMERA]["dependencies"]
        self.rejected(r"packages-lock\.json.*cinemachine lock fields.*dependencies")

    def test_rejects_wrong_manifest_request(self):
        self.manifest["dependencies"][CAMERA] = "6.6.0"
        self.rejected(r"manifest\.json.*cinemachine request.*6\.6\.0.*3\.1\.8")

    def test_rejects_wrong_resolved_version(self):
        self.records[CAMERA]["version"] = "3.1.8"
        self.rejected(r"packages-lock\.json.*cinemachine resolved version.*3\.1\.8.*6\.6\.0")

    def test_rejects_wrong_depth(self):
        cases = [(CAMERA, 1), (TESTS, 2), (TESTS, 0), (TESTS, True)]
        for name, depth in cases:
            with self.subTest(name=name, depth=depth):
                self.records[name]["depth"] = depth
                self.rejected(rf"packages-lock\.json {name} depth")
                self.records[name]["depth"] = int(name == TESTS)

    def test_rejects_missing_edge_target(self):
        del self.records[TESTS]
        self.rejected(r"cinemachine -> com\.unity\.test-framework: missing lock target")

    def test_rejects_missing_direct_record(self):
        self.records.clear()
        self.rejected(r"cinemachine: missing lock record")

    def test_rejects_orphan_record(self):
        del self.manifest["dependencies"][CAMERA]
        self.rejected(r"cinemachine: orphan record")


if __name__ == "__main__":
    unittest.main()
