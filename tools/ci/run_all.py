"""Run every repo-level check. Agents must run this before opening a PR."""
import subprocess, sys, pathlib
here = pathlib.Path(__file__).parent
# test_asmdef_deps.py also runs check_asmdef_deps.py on the repository.
checks = ["check_line_limit.py", "check_readmes.py", "check_generated.py",
          "test_asmdef_deps.py", "check_content_ids.py", "test_fast_checks.py"]
fail = 0
for c in checks:
    fail |= subprocess.call([sys.executable, str(here / c)])
root = here.parent.parent.resolve()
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
