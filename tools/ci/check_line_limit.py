"""R1: no C# file over 600 lines."""
import pathlib, sys
LIMIT = 350  # TODO TASK-0001: per-type limits (ARCHITECTURE section 1)
bad = []
for f in pathlib.Path("Assets").rglob("*.cs"):
    n = sum(1 for _ in f.open(encoding="utf-8", errors="ignore"))
    if n > LIMIT:
        bad.append((n, f))
for n, f in sorted(bad, reverse=True):
    print(f"FAIL {f}: {n} lines (limit {LIMIT})")
print("line_limit:", "FAIL" if bad else "PASS")
sys.exit(1 if bad else 0)
