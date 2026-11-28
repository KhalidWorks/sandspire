# Local delivery gate

Run from the repository root after committing the delivery and obtaining an independent review:

```sh
python tools/ci/check_pr.py --report /tmp/delivery.json --base main --spec docs/tasks/PR-005B.md
```

The gate compares committed changes from the merge base of the explicit base and HEAD, not the working tree.
It prints resolved commits, counts additions plus deletions in Git's rename-aware numstat, and checks both
rename paths. Files include deleted paths and both rename endpoints. Allowed paths are literal files or directory
prefixes ending in `/`; Windows separators in spec and report inputs are normalized; Git names remain literal. The task spec itself is allowed when its path matches
its ID. Binary numstat entries, complete Git LFS pointer files at either endpoint, `*.g.cs`, and paths containing a
`Generated` or `generated` directory are excluded from the count, but still checked for scope. All other text,
including documentation, task specs and committed evidence, counts. Evidence may instead be an external reference.

The task ID and module in the heading must match a row in `docs/PR_PLAN.md`; unknown tasks fail closed.
Contracts and tasks whose plan description names sensitive systems (including clocks, RNG, events, collision,
save, economy, purchases and generators) use the 600-line limit. Other modules use their plan category; Content
uses the conservative gameplay limit. The controller is responsible for the truth of the
review statement and reviewer identity; this gate validates consistency, not identity or review quality. Visual
changes require human visual evaluation (Architecture 10.1). Set applicability explicitly and provide a reference
for each applicable Android build, Android run, or visual evidence; otherwise provide a reason.

The following JSON illustrates the contract; replace the SHA, files, sizes, checks and evidence with actual values.
`actual_size` is the counted diff and `estimate_delta` equals actual minus estimate. Record at least one required
check. The delivery status must be PASS, all required checks must PASS, and the build must pass or be not applicable. `remaining`
must state issues or `none`.

```json
{
  "task": "PR-005B", "scope": "local CI", "author": "writer",
  "delivery_sha": "0123456789012345678901234567890123456789", "category": "tools",
  "status": "PASS", "build": "NOT APPLICABLE", "remaining": "none",
  "files": ["tools/ci/check_pr.py"], "actual_size": 10, "estimate": 450, "estimate_delta": -440,
  "checks": [{"command": "python tools/ci/run_all.py", "result": "PASS", "required": true}],
  "review": {"reviewer": "independent reviewer", "sha": "0123456789012345678901234567890123456789",
             "result": "PASS", "p0": "CLOSED", "p1": "CLOSED"},
  "evidence": {
    "android_build": {"applicable": false, "reason": "local tools only"},
    "android_run": {"applicable": false, "reason": "local tools only"},
    "visual": {"applicable": false, "reason": "no visual change"}
  }
}
```

A new commit invalidates both SHA fields and requires a new review. The aggregate runner executes the gate's
unit tests, not a delivery gate invocation; it needs no report or review to run.
