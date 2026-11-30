"""Validate the pinned Unity package graph offline against ADR-0005."""
from collections import deque
import json
from pathlib import Path
import re
import sys
from urllib.parse import urlsplit

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = "Packages/manifest.json"
LOCK = "Packages/packages-lock.json"
UNITY_REGISTRY = "https://packages.unity.com"
NUMBER = r"(?:0|[1-9][0-9]*)"
PRERELEASE = rf"(?:{NUMBER}|[0-9]*[A-Za-z-][0-9A-Za-z-]*)"
BUILD = r"[0-9A-Za-z-]+"
VERSION = re.compile(
    rf"{NUMBER}\.{NUMBER}\.{NUMBER}(?:-{PRERELEASE}(?:\.{PRERELEASE})*)?(?:\+{BUILD}(?:\.{BUILD})*)?"
)
COMMIT = re.compile(r"[0-9a-fA-F]{40}")


class GateError(ValueError):
    pass


def require(condition, location, field, value):
    if not condition:
        raise GateError(f"{location}: {field}: rejected {value!r}")


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, "JSON", "duplicate key", key)
        result[key] = value
    return result


def reject_constant(value):
    raise GateError(f"invalid JSON constant {value!r}")


def read_object(path):
    require(not path.is_symlink(), path, "JSON file symlink", path)
    try:
        value = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_object,
                           parse_constant=reject_constant)
    except (OSError, ValueError) as exc:
        raise GateError(f"{path}: {exc}") from exc
    require(isinstance(value, dict), path, "expected JSON object", value)
    return value


def dependency_map(value, location):
    require(isinstance(value, dict), location, "dependencies", value)
    for name, request in value.items():
        require(isinstance(request, str), location, f"dependency {name}", request)
    return value


def check_edges(actual, expected, location):
    for name in sorted(actual.keys() | expected.keys()):
        request = actual.get(name)
        require(request == expected.get(name), location,
                f"edge to {name} (expected {expected.get(name)!r})", request)
        require(isinstance(request, str) and VERSION.fullmatch(request),
                location, f"edge to {name} requires a version", request)


def matching_registry(name, registries, default):
    matches = [scope for scope in registries if name == scope or name.startswith(scope + ".")]
    return registries[max(matches, key=len)] if matches else default


def registry_routes(registries, location):
    routes = {}
    for registry in registries:
        for scope in registry["scopes"]:
            require(scope not in routes, location, "duplicate registry scope", scope)
            routes[scope] = registry["url"]
    return routes


def check_registries(manifest, policy):
    default = policy["defaultRegistry"]
    actual = manifest.get("registry", UNITY_REGISTRY)
    require(actual == default, MANIFEST, f"registry (expected {default})", actual)
    scoped = manifest.get("scopedRegistries", [])
    require(isinstance(scoped, list), MANIFEST, "scopedRegistries", scoped)
    for registry in scoped:
        require(registry in policy["scopedRegistries"], MANIFEST, "scoped registry", registry)
        require(scoped.count(registry) == 1, MANIFEST, "duplicate scoped registry", registry)
    return registry_routes(scoped, MANIFEST)


def git_commit(request, location):
    remote, _, commit = request.partition("#")
    require(bool(remote) and COMMIT.fullmatch(commit), location, "Git request needs a full commit SHA", request)
    try:
        url = urlsplit(remote)
    except ValueError as exc:
        raise GateError(f"{location}: invalid Git remote {remote!r}") from exc
    scheme = url.scheme.removeprefix("git+")
    require(scheme in {"https", "http", "ssh", "git"} and bool(url.hostname),
            location, "Git remote", remote)
    if scheme in {"https", "http"}:
        require(url.scheme.startswith("git+") or url.path.endswith(".git"), location, "Git remote", remote)
    return commit


def check_direct(requests, packages):
    for name, request in requests.items():
        location = f"{MANIFEST}: {name}"
        approved = packages.get(name)
        require(approved is not None, location, "unapproved direct package request", request)
        source, _, direct = approved
        if source == "git":
            git_commit(request, location)
        else:
            require(VERSION.fullmatch(request), location, "direct version request", request)
        require(request == direct, location, f"direct request (expected {direct!r})", request)


def check_embedded(root, policy):
    embedded = set()
    for path in sorted((root / "Packages").glob("*/package.json")):
        require(not path.parent.is_symlink(), path, "embedded package directory symlink", path.parent)
        package = read_object(path)
        name = path.parent.name
        version = package.get("version")
        approved = policy["packages"].get(name)
        require(package.get("name") == name, path, f"embedded name (expected {name})", package.get("name"))
        require(approved is not None, path, f"unapproved embedded package {name}", version)
        require(isinstance(version, str) and VERSION.fullmatch(version), path, f"embedded version for {name}", version)
        require(approved[:2] == ["embedded", version], path, f"embedded source/version for {name}", version)
        edges = dependency_map(package.get("dependencies", {}), path)
        check_edges(edges, policy["dependencies"].get(name, {}), path)
        embedded.add(name)
    return embedded


def check_registry_record(name, record, policy, scoped):
    location = f"{LOCK}: {name}"
    default = policy["defaultRegistry"]
    expected = matching_registry(name, policy["registryRoutes"], default)
    actual = matching_registry(name, scoped, default)
    require(actual == expected, location, f"configured registry (expected {expected})", actual)
    require(record.get("url") == expected, location, f"registry URL (expected {expected})", record.get("url"))


def check_resolution(name, record, policy, scoped):
    location = f"{LOCK}: {name}"
    approved = policy["packages"].get(name)
    require(approved is not None, location, "unapproved resolved package", record)
    require(isinstance(record, dict), location, "lock record", record)
    source, version, direct = approved
    require(record.get("source") == source, location, f"source (expected {source})", record.get("source"))
    allowed = {"depth", "dependencies", "source", "version"}
    if source == "registry":
        allowed.add("url")
        check_registry_record(name, record, policy, scoped)
    elif source == "embedded":
        version = f"file:{name}"
    elif source == "git":
        allowed.add("hash")
        commit = git_commit(direct, location)
        require(record.get("hash") == commit, location, f"Git lock hash (expected {commit})", record.get("hash"))
        version = direct
    else:
        require(source == "builtin", location, "unsupported source", source)
    if source in {"builtin", "registry"}:
        resolved = record.get("version")
        require(isinstance(resolved, str) and VERSION.fullmatch(resolved), location, "resolved version", resolved)
    require(record.keys() == allowed, location, "lock fields", sorted(record))
    require(record["version"] == version, location, f"resolved version (expected {version})", record["version"])


def check_records(records, policy, scoped, embedded):
    for name, record in sorted(records.items()):
        check_resolution(name, record, policy, scoped)
        location = f"{LOCK}: {name}"
        if record["source"] == "embedded":
            require(name in embedded, location, "missing embedded package.json", name)
        edges = dependency_map(record["dependencies"], location)
        check_edges(edges, policy["dependencies"].get(name, {}), location)
        for target, request in sorted(edges.items()):
            require(target in records, location, f"edge to missing resolved target {target}", request)


def check_depths(records, roots):
    # Multi-source breadth-first traversal gives Unity's minimum dependency depth.
    depths = dict.fromkeys(roots, 0)
    pending = deque(sorted(roots))
    while pending:
        name = pending.popleft()
        require(name in records, LOCK, "missing root record", name)
        for target in records[name]["dependencies"]:
            if target not in depths:
                depths[target] = depths[name] + 1
                pending.append(target)
    for name, record in sorted(records.items()):
        depth = record["depth"]
        location = f"{LOCK}: {name}"
        require(name in depths, location, "orphan record at depth", depth)
        if record["source"] == "git":
            require(name in roots, location, "Git package requires a direct request", name)
        require(type(depth) is int and depth == depths[name], location, f"depth (expected {depths[name]})", depth)


def check(root):
    root = root.resolve()
    packages_directory = root / "Packages"
    require(not packages_directory.is_symlink(), packages_directory, "package directory symlink", packages_directory)
    policy = read_object(root / "dependency-allowlist.json")
    manifest = read_object(root / MANIFEST)
    require(manifest.get("enableLockFile", True) is True, MANIFEST, "enableLockFile", manifest.get("enableLockFile"))
    requests = dependency_map(manifest.get("dependencies"), MANIFEST)
    scoped = check_registries(manifest, policy)
    policy["registryRoutes"] = registry_routes(policy["scopedRegistries"], "dependency-allowlist.json")
    check_direct(requests, policy["packages"])
    embedded = check_embedded(root, policy)
    lock = read_object(root / LOCK)
    require(lock.keys() == {"dependencies"}, LOCK, "lock fields", sorted(lock))
    records = lock.get("dependencies")
    require(isinstance(records, dict), LOCK, "dependencies", records)
    check_records(records, policy, scoped, embedded)
    check_depths(records, requests.keys() | embedded)
    return len(records)


def main():
    try:
        count = check(ROOT)
    except GateError as exc:
        print(f"dependency_gate: FAIL: {exc}", file=sys.stderr)
        return 1
    print(f"dependency_gate: PASS ({count} resolved packages)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
