"""Validate the project's Unity package graph and local plug-ins against the ADR-0005 allowlist."""

import hashlib
import json
import re
import sys
from collections import deque
from pathlib import Path

from plugin_inventory import InventoryError, check_plugins
from toolchain_locks import check_toolchain

POLICY = "dependency-allowlist.json"
MANIFEST = "Packages/manifest.json"
LOCK = "Packages/packages-lock.json"
LOCALIZATION = "com.unity.localization"
ADDRESSABLES = "com.unity.addressables"
VERSION = re.compile(r"[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?")
COMMIT = re.compile(r"[0-9a-fA-F]{40}")


class GateError(ValueError):
    pass


def require(condition, message):
    if not condition:
        raise GateError(message)


def match(actual, expected, context):
    require(actual == expected, f"{context}: got {actual!r}, expected {expected!r}")


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, f"duplicate key {key!r}")
        result[key] = value
    return result


def object_value(value, context):
    require(isinstance(value, dict), f"{context}: expected an object, got {value!r}")
    return value


def read_object(path):
    try:
        value = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique_object)
    except (OSError, ValueError) as exc:
        raise GateError(f"{path}: {exc}") from exc
    return object_value(value, path)


def package_policy(policy):
    packages = dict(policy["packages"])
    modules = policy["builtinModules"]
    version = modules["version"]
    for role in ("direct", "transitive"):
        for module in modules[role]:
            name = f"com.unity.modules.{module}"
            require(name not in packages, f"{POLICY}: duplicate package {name}")
            packages[name] = {"source": "builtin", "version": version}
            if role == "direct":
                packages[name]["request"] = version
    return packages


def registry_entry(entry, context):
    entry = object_value(entry, context)
    match(set(entry), {"name", "url", "scopes"}, f"{context} fields")
    for field in ("name", "url"):
        value = entry[field]
        require(isinstance(value, str) and value, f"{context} {field}: invalid value {value!r}")
    scopes = entry["scopes"]
    require(isinstance(scopes, list) and scopes, f"{context} scopes: invalid value {scopes!r}")
    for scope in scopes:
        require(isinstance(scope, str) and scope, f"{context}: invalid scope {scope!r}")
    match(len(scopes), len(set(scopes)), f"{context} unique scope count")
    return (entry["name"], entry["url"], tuple(sorted(scopes)))


def configured_registries(manifest, policy):
    default = policy["defaultRegistry"]
    match(manifest.get("registry", default), default, f"{MANIFEST} registry")
    enabled = manifest.get("enableLockFile", True)
    require(enabled is True, f"{MANIFEST} enableLockFile: got {enabled!r}, expected true")
    allowed = {registry_entry(entry, POLICY) for entry in policy["scopedRegistries"]}
    entries = manifest.get("scopedRegistries", [])
    require(isinstance(entries, list), f"{MANIFEST} scopedRegistries: expected an array, got {entries!r}")
    routes = {}
    names = set()
    for entry in entries:
        normalized = registry_entry(entry, f"{MANIFEST} scopedRegistries")
        name, url, scopes = normalized
        require(normalized in allowed, f"{MANIFEST} unapproved scoped registry {entry!r}")
        require(name not in names, f"{MANIFEST} duplicate registry name {name!r}")
        names.add(name)
        for scope in scopes:
            require(scope not in routes, f"{MANIFEST} duplicate registry scope {scope!r}")
            routes[scope] = url
    return routes


def registry_url(name, routes, default):
    parts = name.split(".")
    for size in range(len(parts), 0, -1):
        scope = ".".join(parts[:size])
        if scope in routes:
            return routes[scope]
    return default


def package_pin(packages, name, context):
    require(name in packages, f"{context}: unapproved package {name!r}")
    return packages[name]


def git_commit(request, context):
    url, separator, revision = request.rpartition("#")
    require(url and separator and COMMIT.fullmatch(revision), f"{context}: Git requires a full commit in {request!r}")
    return revision


def check_request(request, pin, context):
    require(isinstance(request, str), f"{context}: invalid request {request!r}")
    source = pin["source"]
    if source == "git":
        git_commit(request, context)
    elif source in {"builtin", "registry"}:
        require(VERSION.fullmatch(request), f"{context}: unapproved package version or source {request!r}")
    match(request, pin.get("request"), f"{context} request")


def check_localization_resolution(root, policy, records):
    if LOCALIZATION not in records and ADDRESSABLES not in records:
        return
    # Pin the entire approved Unity resolution, including the unchanged baseline.
    digests = object_value(policy.get("p0LocalizationResolution"), f"{POLICY} p0LocalizationResolution")
    for filename, field in ((MANIFEST, "manifestSha256"), (LOCK, "lockSha256")):
        actual = hashlib.sha256((root / filename).read_bytes()).hexdigest()
        match(actual, digests[field], f"{filename}: P0 Localization full-resolution mismatch (SHA-256)")


def embedded_packages(root, packages, edges):
    embedded = {}
    for path in sorted((root / "Packages").glob("*/package.json")):
        context = str(path.relative_to(root))
        data = read_object(path)
        name = data.get("name")
        require(isinstance(name, str) and name, f"{context}: invalid package name {name!r}")
        pin = package_pin(packages, name, context)
        match(pin["source"], "embedded", f"{context} {name} source")
        match(data.get("version"), pin["version"], f"{context} {name} version")
        match(path.parent.name, pin["folder"], f"{context} {name} folder")
        require(name not in embedded, f"{context}: duplicate embedded package {name}")
        dependencies = object_value(data.get("dependencies", {}), f"{context} {name} dependencies")
        check_edges(dependencies, edges.get(name, {}), f"{context} {name}")
        embedded[name] = path.parent.name
    return embedded


def check_edges(actual, expected, context):
    for target in sorted(actual.keys() | expected.keys()):
        edge = f"{context} -> {target}"
        require(target in expected, f"{edge}: unapproved edge request {actual.get(target)!r}")
        require(target in actual, f"{edge}: missing approved request {expected.get(target)!r}")
        match(actual[target], expected[target], f"{edge} request")


def check_lock_source(name, record, pin, registry):
    context = f"{LOCK} {name}"
    source = record.get("source")
    match(source, pin["source"], f"{context} source")
    version = pin["version"]
    fields = {"version", "source", "depth", "dependencies"}
    if source == "registry":
        fields.add("url")
        match(record.get("url"), pin.get("url", registry[0]), f"{context} registry URL")
        match(record.get("url"), registry_url(name, registry[1], registry[0]), f"{context} manifest registry route")
    elif source == "git":
        fields.add("hash")
        version = pin.get("request")
        require(isinstance(version, str), f"{POLICY} {name}: missing Git request")
        match(record.get("hash"), git_commit(version, context), f"{context} Git hash")
    elif source == "embedded":
        version = f"file:{pin['folder']}"
    else:
        match(source, "builtin", f"{context} supported source")
    match(record.get("version"), version, f"{context} resolved version")
    match(set(record), fields, f"{context} lock fields")


def check_records(records, packages, edges, registry):
    for name, value in records.items():
        context = f"{LOCK} {name}"
        pin = package_pin(packages, name, context)
        record = object_value(value, context)
        check_lock_source(name, record, pin, registry)
        depth = record["depth"]
        require(type(depth) is int and depth >= 0, f"{context} depth: invalid value {depth!r}")
        dependencies = object_value(record["dependencies"], f"{context} dependencies")
        check_edges(dependencies, edges.get(name, {}), context)
        for target, request in dependencies.items():
            require(target in records, f"{context} -> {target}: missing lock target for {request!r}")


def check_depths(records, roots):
    # Unity lock depth is the shortest path from a direct or embedded package.
    depths = dict.fromkeys(roots, 0)
    queue = deque(roots)
    while queue:
        name = queue.popleft()
        require(name in records, f"{LOCK} {name}: missing lock record for a direct or embedded package")
        for target in records[name]["dependencies"]:
            if target not in depths:
                depths[target] = depths[name] + 1
                queue.append(target)
    for name, record in records.items():
        depth = record["depth"]
        require(name in depths, f"{LOCK} {name}: orphan record at depth {depth}")
        match(depth, depths[name], f"{LOCK} {name} depth")


def check(root):
    policy = read_object(root / POLICY)
    manifest = read_object(root / MANIFEST)
    lock = read_object(root / LOCK)
    requests = object_value(manifest.get("dependencies"), f"{MANIFEST} dependencies")
    records = object_value(lock.get("dependencies"), f"{LOCK} dependencies")
    packages = package_policy(policy)
    edges = policy["edges"]
    registry = (policy["defaultRegistry"], configured_registries(manifest, policy))
    embedded = embedded_packages(root, packages, edges)
    for name, request in requests.items():
        context = f"{MANIFEST} {name}"
        require(name != ADDRESSABLES, f"{context}: P0 forbids a direct Addressables root")
        check_request(request, package_pin(packages, name, context), context)
    check_records(records, packages, edges, registry)
    for name in records:
        if packages[name]["source"] == "embedded":
            require(name in embedded, f"{LOCK} {name}: missing embedded package.json")
    check_depths(records, dict.fromkeys([*requests, *embedded]))
    check_localization_resolution(root, policy, records)

    try:
        check_plugins(root, policy)
    except (InventoryError, OSError) as exc:
        raise GateError(str(exc)) from exc
    return policy


def main(root=None):
    try:
        root = Path(__file__).resolve().parents[2] if root is None else root
        check_toolchain(root, object_value(check(root).get("toolchain"), f"{POLICY} toolchain"), read_object)
    except (ValueError, OSError, KeyError, TypeError) as exc:
        print(f"DependencyGate: {exc}", file=sys.stderr)
        return 1
    print("DependencyGate: PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
