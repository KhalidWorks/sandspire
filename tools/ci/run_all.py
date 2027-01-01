"""Run every repo-level check. Agents must run this before opening a PR."""
import subprocess, sys, pathlib, os, tempfile
from toolchain_locks import prepare_python
here = pathlib.Path(__file__).parent
checks = ["dependency_gate.py", "check_line_limit.py", "check_readmes.py", "check_generated.py",
          "check_asmdef_deps.py", "test_asmdef_deps.py",
          "check_content_schemas.py", "test_content_schemas.py",
          "check_content_index.py", "test_content_index.py",
          ["content_manifest.py", "--check"], "test_content_manifest.py",
          "test_fast_checks.py", "test_pr_checks.py",
          "test_dependency_gate.py", "test_toolchain_locks.py", "test_plugin_inventory.py"]
fail = 0
root = here.parent.parent.resolve()
gate_env = os.environ.copy()
gate_env.pop("PYTHONPATH", None)
gate = subprocess.call([sys.executable, str(here / checks[0])], env=gate_env)
if gate:
    sys.exit(gate)
try:
    with tempfile.TemporaryDirectory() as target:
        prepare_python(root, target)
        os.environ["PYTHONPATH"] = target + os.pathsep + os.environ.get("PYTHONPATH", "")
        for c in checks[1:]:
            script, *args = [c] if isinstance(c, str) else c
            fail |= subprocess.call([sys.executable, str(here / script), *args])
except (OSError, ValueError, subprocess.CalledProcessError) as exc:
    print("Locked Python package installation failed:", exc, file=sys.stderr)
    sys.exit(1)
fail |= subprocess.call([sys.executable, str(root / "tools/analyzer/tests/runner_test.py")], cwd=root)
project = root / "tools" / "analyzer" / "Analyzer.csproj"
try:
    restore = subprocess.call(["dotnet", "restore", str(project), "--locked-mode"], cwd=root)
    fail |= restore
    if not restore:
        fail |= subprocess.call(["dotnet", "run", "--project", str(project), "--no-restore",
                                 "--", str(root)], cwd=root)
except OSError as exc:
    print("Analyzer startup failed:", exc, file=sys.stderr)
    fail = 1
print("ALL:", "FAIL" if fail else "PASS")
sys.exit(fail)
