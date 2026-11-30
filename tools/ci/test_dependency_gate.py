"""Exercise the UPM gate with temporary, deterministic package inputs."""
from copy import deepcopy
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

from dependency_gate import GateError, LOCK, MANIFEST, check

CAMERA = "com.example.camera"
MATH = "com.example.math"
TOOL = "com.example.tool"
UNITY = "https://packages.unity.com"
SCOPED = {"name": "Example", "url": "https://packages.example.com", "scopes": ["com.example"]}


def record(version, depth, source="builtin", **fields):
    return {"version": version, "depth": depth, "source": source, "dependencies": {}, **fields}


class DependencyGateTests(unittest.TestCase):
    def setUp(self):
        temporary = TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.policy = {
            "defaultRegistry": UNITY,
            "scopedRegistries": [],
            "packages": {CAMERA: ["builtin", "6.6.0", "3.1.8"], MATH: ["builtin", "1.4.0", None]},
            "dependencies": {CAMERA: {MATH: "1.3.3"}},
        }
        self.requests = {CAMERA: "3.1.8"}
        self.records = {CAMERA: record("6.6.0", 0, dependencies={MATH: "1.3.3"}), MATH: record("1.4.0", 1)}
        self.manifest = {"dependencies": self.requests}

    def write(self, path, value):
        path = self.root / path
        path.parent.mkdir(exist_ok=True, parents=True)
        path.write_text(json.dumps(value), encoding="utf-8")

    def prepare(self):
        self.write("dependency-allowlist.json", self.policy)
        self.write(MANIFEST, self.manifest)
        self.write(LOCK, {"dependencies": self.records})

    def reject(self, pattern):
        self.prepare()
        with self.assertRaisesRegex(GateError, pattern):
            check(self.root)

    def test_accepts_pinned_request_and_distinct_builtin_resolution(self):
        self.prepare()
        self.assertEqual(check(self.root), 2)

    def test_rejects_unapproved_direct_request(self):
        self.requests[TOOL] = "1.0.0"
        self.reject(r"manifest.json: com.example.tool: unapproved direct")

    def test_rejects_unapproved_transitive_package(self):
        self.records[CAMERA]["dependencies"][TOOL] = "1.0.0"
        self.records[TOOL] = record("1.0.0", 1)
        self.reject(r"packages-lock.json: .*edge to com.example.tool")
        del self.records[CAMERA]["dependencies"][TOOL]
        self.reject(r"com.example.tool: unapproved resolved package")

    def test_rejects_undeclared_embedded_package(self):
        path = f"Packages/{TOOL}/package.json"
        self.write(path, {"name": TOOL, "version": "1.0.0"})
        self.reject(r"package.json: unapproved embedded package com.example.tool")
        self.policy["packages"][TOOL] = ["embedded", "1.0.0", None]
        self.reject(r"missing root record: rejected 'com.example.tool'")
        self.records[TOOL] = record(f"file:{TOOL}", 0, "embedded")
        self.prepare()
        self.assertEqual(check(self.root), 3)

    def test_scoped_registry_must_match_policy_and_lock(self):
        self.manifest["scopedRegistries"] = [deepcopy(SCOPED)]
        self.reject(r"manifest.json: scoped registry")
        self.policy["scopedRegistries"] = [SCOPED]
        self.requests[TOOL] = "1.0.0"
        self.policy["packages"][TOOL] = ["registry", "1.0.0", "1.0.0"]
        self.records[TOOL] = record("1.0.0", 0, "registry", url=UNITY)
        self.reject(r"com.example.tool: registry URL")
        self.records[TOOL]["url"] = SCOPED["url"]
        self.prepare()
        self.assertEqual(check(self.root), 3)
        self.manifest["scopedRegistries"][0]["scopes"].append("com.other")
        self.reject(r"manifest.json: scoped registry")
        del self.manifest["scopedRegistries"]
        self.reject(r"com.example.tool: configured registry")

    def test_omitted_registry_uses_unitys_default(self):
        alternate = SCOPED["url"]
        self.policy["defaultRegistry"] = alternate
        self.requests[TOOL] = "1.0.0"
        self.policy["packages"][TOOL] = ["registry", "1.0.0", "1.0.0"]
        self.records[TOOL] = record("1.0.0", 0, "registry", url=alternate)
        self.reject(r"manifest.json: registry .*rejected 'https://packages.unity.com'")
        self.manifest["registry"] = alternate
        self.prepare()
        self.assertEqual(check(self.root), 3)

    def test_rejects_conflicting_registry_scopes_without_a_registry_package(self):
        registries = [SCOPED, {**SCOPED, "name": "Other", "url": "https://other.example.com"}]
        self.policy["scopedRegistries"] = registries
        self.manifest["scopedRegistries"] = registries
        self.reject(r"manifest.json: duplicate registry scope: rejected 'com.example'")

    def test_rejects_local_and_archive_sources(self):
        for request in ("file:../outside", "file:tool.tgz", "https://example.com/tool.tar.gz"):
            with self.subTest(request=request):
                self.requests[CAMERA] = request
                self.reject(r"manifest.json: com.example.camera: direct version request")
        self.requests[CAMERA] = "3.1.8"
        self.records[CAMERA]["source"] = "local"
        self.reject(r"com.example.camera: source")

    def test_git_requires_a_full_commit_and_matching_lock_hash(self):
        remote = "https://example.com/tool.git"
        sha = "a" * 40
        pin = f"{remote}#{sha}"
        self.policy["packages"][TOOL] = ["git", "1.0.0", pin]
        for request in (remote, f"{remote}#main", f"{remote}#{sha[:12]}", f"git+{remote}#main#{sha}"):
            with self.subTest(request=request):
                self.policy["packages"][TOOL][2] = request
                self.requests[TOOL] = request
                self.reject(r"manifest.json: com.example.tool: Git request needs a full commit SHA")
        self.requests[TOOL] = f"https://[malformed/tool.git#{sha}"
        self.reject(r"com.example.tool: invalid Git remote")
        archive = f"https://example.com/tool.tgz#{sha}"
        self.policy["packages"][TOOL][2] = archive
        self.requests[TOOL] = archive
        self.reject(r"com.example.tool: Git remote")
        self.policy["packages"][TOOL][2] = pin
        self.requests[TOOL] = pin
        self.records[TOOL] = record(pin, 0, "git", hash="b" * 40)
        self.reject(r"com.example.tool: Git lock hash")
        self.records[TOOL]["hash"] = sha
        self.prepare()
        self.assertEqual(check(self.root), 3)

    def test_rejects_unapproved_edge_between_approved_packages(self):
        self.records[MATH]["dependencies"][CAMERA] = "6.6.0"
        self.reject(r"com.example.math: edge to com.example.camera")

    def test_rejects_non_version_edges_even_if_listed_in_policy(self):
        for request in ("https://example.com/math.git#main", "file:math.tgz", "^1.3.3", "1.3.3-01"):
            with self.subTest(request=request):
                self.records[CAMERA]["dependencies"][MATH] = request
                self.policy["dependencies"][CAMERA][MATH] = request
                self.reject(r"com.example.camera: edge to com.example.math requires a version")

    def test_rejects_invalid_embedded_version_even_if_listed_in_policy(self):
        self.write(f"Packages/{TOOL}/package.json", {"name": TOOL})
        self.policy["packages"][TOOL] = ["embedded", None, None]
        self.reject(r"package.json: embedded version for com.example.tool: rejected None")

    def test_rejects_missing_and_malformed_lock(self):
        self.prepare()
        (self.root / LOCK).unlink()
        with self.assertRaisesRegex(GateError, r"packages-lock.json"):
            check(self.root)
        self.write(LOCK, {"dependencies": []})
        with self.assertRaisesRegex(GateError, r"packages-lock.json: dependencies"):
            check(self.root)

    def test_rejects_unknown_lock_fields_and_invalid_json_constants(self):
        self.prepare()
        self.write(LOCK, {"dependencies": self.records, "extra": {}})
        with self.assertRaisesRegex(GateError, r"packages-lock.json: lock fields"):
            check(self.root)
        (self.root / LOCK).write_text('{"dependencies": NaN}', encoding="utf-8")
        with self.assertRaisesRegex(GateError, r"packages-lock.json: invalid JSON constant 'NaN'"):
            check(self.root)

    def test_rejects_symlinked_manifest_and_lock(self):
        self.prepare()
        for name in (MANIFEST, LOCK):
            with self.subTest(file=name):
                path = self.root / name
                with patch.object(Path, "is_symlink", lambda candidate: candidate == path):
                    with self.assertRaisesRegex(GateError, rf"{path.name}: JSON file symlink"):
                        check(self.root)

    def test_rejects_inconsistent_resolutions_and_depths(self):
        for name, field, value in ((CAMERA, "version", "3.1.8"), (CAMERA, "version", None), (CAMERA, "depth", 1),
                                   (MATH, "depth", 0), (MATH, "depth", True), (MATH, "depth", 2)):
            with self.subTest(package=name, field=field, value=value):
                original = self.records[name][field]
                self.records[name][field] = value
                self.reject(rf"{name}: .*{field}")
                self.records[name][field] = original

    def test_rejects_missing_edge_target_and_missing_direct_record(self):
        del self.records[MATH]
        self.reject(r"edge to missing resolved target com.example.math")
        del self.records[CAMERA]
        self.reject(r"missing root record: rejected 'com.example.camera'")

    def test_depth_uses_shortest_path_from_any_direct_package(self):
        self.requests[TOOL] = "1.0.0"
        self.policy["packages"][TOOL] = ["builtin", "1.0.0", "1.0.0"]
        self.policy["dependencies"][TOOL] = {CAMERA: "6.6.0"}
        self.records[TOOL] = record("1.0.0", 0, dependencies={CAMERA: "6.6.0"})
        self.prepare()
        self.assertEqual(check(self.root), 3)

    def test_rejects_orphaned_record(self):
        del self.records[CAMERA]["dependencies"][MATH]
        del self.policy["dependencies"][CAMERA][MATH]
        self.reject(r"com.example.math: orphan record")


if __name__ == "__main__":
    unittest.main()
