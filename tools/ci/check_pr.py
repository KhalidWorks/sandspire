"""Validate delivery and independent review JSON against a Git range and task scope."""
import argparse
import json
import pathlib
import re
import subprocess
import sys


def git(*args):
    return subprocess.check_output(["git", *args], stderr=subprocess.STDOUT).decode("utf-8")


def check(args):
    errors = []
    task = pathlib.Path(args.task)
    text = task.read_text(encoding="utf-8")
    report = json.loads(pathlib.Path(args.report).read_text(encoding="utf-8"))
    review = json.loads(pathlib.Path(args.review).read_text(encoding="utf-8"))
    head = git("rev-parse", "--verify", args.head + "^{commit}").strip()
    base = git("rev-parse", "--verify", args.base + "^{commit}").strip()
    if head != git("rev-parse", "HEAD").strip():
        errors.append("head: supplied head is not the actual HEAD")
    fields = ("task", "scope", "implementer", "implementation_sha", "files", "tests", "results",
              "build", "evidence", "remaining")
    for field in fields:
        if not report.get(field):
            errors.append(f"report.{field}: required")
    for field in ("reviewer", "status", "review_sha", "p0_p1", "manual_coverage"):
        if not review.get(field):
            errors.append(f"review.{field}: required")
    if report.get("task") != str(task):
        errors.append("report.task: must match task path")
    if report.get("implementation_sha") != head:
        errors.append("report.implementation_sha: must match HEAD")
    if review.get("review_sha") != head:
        errors.append("review.review_sha: must match HEAD")
    section = re.search(r"(?ms)^## Allowed paths\s*\n(.*?)(?=^## |\\Z)", text)
    if not section:
        raise ValueError("task: missing Allowed paths section")
    allowed = re.findall(r"`([^`]+)`", section.group(1)) + [str(task)]
    raw = git("diff", "--name-status", "-z", "-M", base, head).split("\0")
    changed, i = [], 0
    while i < len(raw) and raw[i]:
        status = raw[i]
        count = 2 if status.startswith(("R", "C")) else 1
        changed.extend(raw[i + 1:i + 1 + count])
        i += count + 1
    for path in sorted(set(changed)):
        if not any(path.startswith(a) if a.endswith("/") else path == a for a in allowed):
            errors.append(f"{path}: outside task allowed paths")
    totals = git("diff", "--numstat", "-M", base, head).splitlines()
    lines = 0
    for row in totals:
        added, deleted, _ = row.split("\t", 2)
        if added == "-" or deleted == "-":
            errors.append("diff: binary change cannot be counted")
        else:
            lines += int(added) + int(deleted)
    if lines > 800:
        errors.append(f"diff: {lines} changed lines exceeds 800")
    return sorted(errors)


def main():
    parser = argparse.ArgumentParser()
    for name in ("task", "base", "head", "report", "review"):
        parser.add_argument("--" + name, required=True)
    try:
        errors = check(parser.parse_args())
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError) as exc:
        print(f"check_pr: unable to inspect inputs: {exc}", file=sys.stderr)
        return 2
    for error in errors:
        print("FAIL", error)
    print("check_pr:", "FAIL" if errors else "PASS")
    return bool(errors)


if __name__ == "__main__":
    sys.exit(main())
