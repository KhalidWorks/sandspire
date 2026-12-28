"""Check the approved local toolchain and dependency locks without invoking a package manager."""

import hashlib
import re
import os
import subprocess
import sys
import zipfile
from pathlib import Path

ANALYZER = "tools/analyzer/Analyzer.csproj"
TESTS = "tools/analyzer/tests/Analyzer.Tests.csproj"
PROJECTS = {
    ANALYZER: "f096793c1039c34e4b688c1db28bcdb5fe1eddba3f3b7146be698a4aad781aea",
    TESTS: "e109ed7a0edf7259e6cef46a208eb79efa58ec6680f96b55f235b0c761c60983",
}
RESTORE_OVERRIDES = {"nuget.config", "directory.build.props", "directory.build.targets",
                     "directory.build.rsp", "directory.packages.props"}
PYTHON_PIN = re.compile(r"[a-zA-Z0-9][\w.-]*==[0-9]+(?:\.[0-9]+)+(?:[a-z]+[0-9]+)? --hash=sha256:[0-9a-f]{64}")

def extract_wheels(root, target, wheels):
    lines = (root / "requirements.txt").read_text(encoding="utf-8").splitlines()
    for line in lines:
        pin = line.strip()
        if not pin or pin.startswith("#"):
            continue
        if not PYTHON_PIN.fullmatch(pin):
            raise ValueError(f"Invalid requirement: {pin}")
        digest = pin.rsplit(":", 1)[1]
        wheel = next((p for p in sorted(wheels.glob("*.whl"))
                      if hashlib.sha256(p.read_bytes()).hexdigest() == digest), None)
        if wheel is None:
            raise ValueError(f"No matching wheel for {pin}")
        with zipfile.ZipFile(wheel) as archive:
            for member in archive.namelist():
                path = Path(member)
                if path.is_absolute() or ".." in path.parts or "\\" in member:
                    raise ValueError(f"Unsafe wheel member in {pin}: {member}")
            archive.extractall(target)


def prepare_python(root, target):
    wheels = Path("/opt/sandspire-libs/python-wheels")
    if wheels.is_dir():
        extract_wheels(root, target, wheels)
        return
    command = [sys.executable, "-m", "pip", "install", "--require-hashes", "--only-binary=:all:",
               "--no-deps", "--target", str(target), "-r", str(root / "requirements.txt")]
    env = os.environ.copy()
    env.pop("PYTHONPATH", None)
    subprocess.run(command, env=env, check=True)


def compare(actual, expected, entry):
    if type(actual) is not type(expected):
        raise ValueError(f"{entry}: expected {type(expected).__name__}, got {type(actual).__name__}")
    if isinstance(expected, dict):
        for key in sorted(actual.keys() | expected.keys()):
            if key not in expected:
                raise ValueError(f"{entry} {key}: unapproved entry")
            if key not in actual:
                raise ValueError(f"{entry} {key}: missing entry")
            compare(actual[key], expected[key], f"{entry} {key}")
    elif actual != expected:
        raise ValueError(f"{entry}: expected {expected!r}, got {actual!r}")

def nuget_records(packages, project):
    csharp = "Microsoft.CodeAnalysis.CSharp"
    common, analyzers = "Microsoft.CodeAnalysis.Common", "Microsoft.CodeAnalysis.Analyzers"
    records = {name: {"type": "Transitive", "resolved": version, "contentHash": digest}
               for name, (version, digest) in packages.items()}
    edges = {analyzers: records[analyzers]["resolved"]}
    request = "[{0}, {0}]".format(records[csharp]["resolved"])
    records[common]["dependencies"] = edges
    records[csharp]["dependencies"] = edges | {common: f"[{records[common]['resolved']}]"}
    if project == ANALYZER:
        records[csharp].update(type="Direct", requested=request)
    else:
        records["analyzer"] = {"type": "Project", "dependencies": {csharp: request}}
    return {"version": 1, "dependencies": {"net10.0": records}}

def check_nuget(root, packages, read_object):
    for project, pin in PROJECTS.items():
        path = root / project
        compare(hashlib.sha256(path.read_text(encoding="utf-8").encode()).hexdigest(), pin,
                f"{project} project declaration (SDK, requests, references and restore settings)")
        lock = path.with_name("packages.lock.json")
        compare(read_object(lock), nuget_records(packages, project), lock.relative_to(root).as_posix())
    for directory in (root, root / "tools", (root / ANALYZER).parent, (root / TESTS).parent):
        for path in directory.iterdir():
            if path.name.lower() in RESTORE_OVERRIDES:
                raise ValueError(f"{path.relative_to(root).as_posix()}: unapproved NuGet source or MSBuild override")

def check_python(path, approved):
    lines = path.read_text(encoding="utf-8").splitlines()
    entries = [line.strip() for line in lines if line.strip() and not line.lstrip().startswith("#")]
    for entry in entries:
        if not PYTHON_PIN.fullmatch(entry) or entry not in approved:
            raise ValueError(f"{path}: unapproved or unlocked requirement {entry!r}")
    compare(sorted(entries), sorted(approved), str(path))

def check_toolchain(root, policy, read_object):
    tools = policy["tools"]
    compare(read_object(root / "tools.lock.json"), tools, "tools.lock.json")
    pin = read_object(root / "global.json")
    compare(pin, {"sdk": {"version": policy["sdkVersion"], "rollForward": "disable"}}, "global.json")
    unity = tools["Unity Editor"]
    editor = root / "ProjectSettings/ProjectVersion.txt"
    compare(editor.read_text(encoding="utf-8").splitlines(),
            [f"m_EditorVersion: {unity['version']}",
             f"m_EditorVersionWithRevision: {unity['version']} ({unity['revision']})"],
            "ProjectSettings/ProjectVersion.txt")
    check_python(root / "requirements.txt", policy["pythonRequirements"])
    notices = root / "THIRD_PARTY_NOTICES.md"
    if not policy.get("nugetLicense"):
        raise ValueError("dependency-allowlist.json toolchain nugetLicense: missing approved license")
    licenses = dict.fromkeys(policy["nugetPackages"], policy["nugetLicense"])
    for name, data in tools.items():
        if not isinstance(data, dict) or not data.get("license"):
            raise ValueError(f"tools.lock.json {name} license: missing approved license in dependency-allowlist.json")
        licenses[name] = data["license"]
    for entry in policy["pythonRequirements"]:
        name = entry.split("==", 1)[0]
        licenses[name] = "PSF-2.0" if name == "typing-extensions" else "MIT"
    rows = notices.read_text(encoding="utf-8").splitlines()
    for name, license_id in licenses.items():
        compare([row for row in rows if row.startswith(f"| {name} |")],
                [f"| {name} | {license_id} |"], f"{notices} {name}")
    check_nuget(root, policy["nugetPackages"], read_object)
