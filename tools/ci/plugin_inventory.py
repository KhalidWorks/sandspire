"""Check local Unity plug-ins against exact pins and per-path license approvals."""

import hashlib
import json
import re
from pathlib import Path, PurePosixPath

ROOTS = ("Assets", "Packages")
CONTAINERS = {".bundle", ".framework", ".xcframework"}
EXTENSIONS = {".dll", ".aar", ".jar", ".so", ".dylib", ".a"} | CONTAINERS
PIN_FIELDS = {"kind", "identity", "version", "source", "sha256", "license"}


class InventoryError(ValueError):
    pass


def check(condition, path, reason):
    if not condition:
        raise InventoryError(f"{path}: {reason}")


def walk_error(error):
    raise error


def inventory(root):
    for name in ROOTS:
        base = root / name
        check(not base.is_symlink(), name, "symbolic link in project inputs")
        if not base.exists():
            continue
        for parent, dirs, files in base.walk(on_error=walk_error):
            for name in sorted(dirs + files):
                path = parent / name
                extension = path.suffix.lower()
                relative = path.relative_to(root).as_posix()
                check(not path.is_symlink(), relative, "symbolic link outside a plug-in container")
                if name in dirs and extension in CONTAINERS:
                    dirs.remove(name)
                    yield relative, path
                elif name in files and extension in EXTENSIONS:
                    yield relative, path
            dirs.sort()


def file_digest(path):
    check(path.is_file(), path, "expected a regular file")
    with path.open("rb") as source:
        return hashlib.file_digest(source, "sha256").hexdigest()


def container_entry(path, container):
    if path.is_symlink():
        target = path.readlink()
        internal = not target.is_absolute() and path.resolve(strict=True).is_relative_to(container)
        check(internal, path, "symbolic link must resolve inside the plug-in container")
        return "link", target.as_posix()
    if path.is_dir():
        return "directory", ""
    return "file", file_digest(path)


def fingerprint(path):
    if not path.is_dir():
        return file_digest(path)
    # SHA-256 of JSON lines [relative path, entry type, value] in sorted walk order.
    digest = hashlib.sha256()
    for parent, dirs, files in path.walk(on_error=walk_error):
        dirs.sort()
        for name in sorted(dirs + files):
            entry = parent / name
            kind, value = container_entry(entry, path)
            row = json.dumps([entry.relative_to(path).as_posix(), kind, value], separators=(",", ":"))
            digest.update((row + "\n").encode("utf-8"))
    return digest.hexdigest()


def policy_paths(rows, label):
    check(isinstance(rows, dict), label, "expected an object keyed by project-relative path")
    seen = set()
    for name in rows:
        path = PurePosixPath(name)
        check(path.as_posix() == name and not path.is_absolute(), name, f"invalid {label} path")
        check(path.parts and path.parts[0] in ROOTS and ".." not in path.parts, name, f"invalid {label} path")
        check("\\" not in name and path.suffix.lower() in EXTENSIONS, name, f"invalid {label} path")
        key = name.casefold()
        check(key not in seen, name, f"duplicate {label} path")
        seen.add(key)
    return rows


def nonblank(value):
    return isinstance(value, str) and bool(value.strip())


def check_pin(name, pin, approval):
    check(isinstance(pin, dict), name, "expected a plug-in registration object")
    check(nonblank(pin.get("license")), name, "missing plug-in license")
    check(pin.keys() == PIN_FIELDS, name, "incomplete or invalid plug-in registration fields")
    for field in sorted(PIN_FIELDS):
        check(nonblank(pin[field]), name, f"invalid plug-in {field}")
    check(pin["kind"] == PurePosixPath(name).suffix.lower()[1:], name, "plug-in kind does not match extension")
    check(re.fullmatch(r"[0-9a-f]{64}", pin["sha256"]), name, "invalid SHA-256 fingerprint")
    check(isinstance(approval, dict), name, "missing approved license record")
    check(approval.keys() == {"license", "approval"}, name, "invalid license approval fields")
    check(nonblank(approval["approval"]), name, "missing license approval reference")
    check(approval["license"] == pin["license"], name, "unapproved plug-in license")


def check_plugins(root, policy):
    pins = policy_paths(policy.get("plugins"), "plug-in registrations")
    approvals = policy_paths(policy.get("pluginLicenseApprovals"), "plug-in license approvals")
    for name, pin in pins.items():
        check_pin(name, pin, approvals.get(name))
    for name in sorted(approvals.keys() - pins.keys()):
        raise InventoryError(f"{name}: license approval has no plug-in registration")
    found = set()
    for name, path in inventory(root):
        check(name in pins, name, "unregistered plug-in")
        try:
            actual = fingerprint(path)
        except (OSError, RuntimeError) as exc:
            raise InventoryError(f"{name}: cannot fingerprint plug-in: {exc}") from exc
        check(actual == pins[name]["sha256"], name, "SHA-256 fingerprint mismatch")
        found.add(name)
    for name in sorted(pins.keys() - found):
        raise InventoryError(f"{name}: registered plug-in missing from project inputs")
