"""Run every repo-level check. Agents must run this before opening a PR."""
import subprocess, sys, pathlib
here = pathlib.Path(__file__).parent
checks = ["check_line_limit.py", "check_readmes.py", "check_generated.py",
          "check_asmdef_deps.py", "check_content_ids.py"]
fail = 0
for c in checks:
    fail |= subprocess.call([sys.executable, str(here / c)])
print("ALL:", "FAIL" if fail else "PASS")
sys.exit(fail)
