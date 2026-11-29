# Local delivery gate

Run from the repository root after committing the delivery and obtaining an independent review:

```sh
python tools/ci/check_pr.py --report /tmp/delivery.json --base main --spec docs/tasks/PR-005B.md
```

The gate compares committed changes from the merge base of the explicit base and HEAD, not the working tree.
It prints resolved commits, counts additions plus deletions in Git's rename-aware numstat, and checks both
rename paths. Files include deleted paths and both rename endpoints. Allowed paths are literal files or directory
prefixes ending in `/`; Windows separators in spec and report inputs are normalized; exact Git names take precedence, including literal
backslashes and glob characters in report filenames. Git names remain literal. The task spec itself is allowed when its path matches
its ID. Binary numstat entries, Git LFS pointer sides, `*.g.cs`, paths in `tools/ci/generated_baseline.json`, and the
rendered `docs/PR_PLAN.md` are excluded from the count, but still checked for scope. Each side of a rename is
classified separately; a pointer replaced by text counts the text side. Other text, including text in a
directory named `Generated`, counts unless it is a known generated output. All other text,
including documentation, task specs and committed evidence, counts. Evidence may instead be an external reference.

When `docs/plan/plan.json` is absent, the gate matches the task ID and module in the Markdown plan and uses
`cap_for` in `tools/plan/plan.py` for the corresponding generator row. When JSON is present, the gate requires
integer schema version 6, strict UTF-8, and unique object keys and row IDs. It verifies the SHA-256 of
`docs/PR_PLAN.md` after converting CRLF to LF. The first line of the task spec must match the full row ID
(`PR-` followed by three digits and zero or more uppercase ASCII letters) and exact module text, including composite
modules such as `CI + Tools`. The heading may append a parenthesized phase label after the full module name.
The matched JSON row supplies the explicit delivery cap. Invalid JSON or a missing Markdown companion fails the check.
The generated-file fast check continues to verify FoundationGenerator outputs in both modes.

For synthetic deliveries, pass `--contract /path/to/contract.json` in place of `--spec`. The controller
supplies a strict UTF-8 JSON object with unique keys `id`, `module`, `cap`, and `paths`. The ID and module are
nonblank strings without surrounding whitespace. The cap is a positive integer. Paths is a nonempty array of
literal files or directory prefixes written with forward slashes. For example, a synthetic delivery can use
`{"id":"PLAN-FIXTURE","module":"CI + Tools","cap":800,"paths":["tools/ci/"]}`.
The gate uses these values without a plan lookup. Every changed path must be allowed by the contract.

The controller is responsible for the truth of the
review statement and reviewer identity; this gate validates consistency, not identity or review quality. Visual
changes require human visual evaluation (Architecture 10.1). Set applicability explicitly and provide a reference
for each applicable Android build, Android run, or visual evidence; otherwise provide a reason. An applicable
Android build requires a PASS build status.

The following JSON illustrates the delivery report. Replace the SHA, files, sizes, checks and evidence with actual values.
`actual_size` is the counted diff and `estimate_delta` equals actual minus estimate. Record at least one required
check. The delivery status must be PASS, all required checks must PASS, and the build must pass or be not applicable. `remaining`
must state issues or `none`.

```json
{
  "task": "PR-005B", "scope": "local CI", "author": "writer",
  "delivery_sha": "0123456789012345678901234567890123456789",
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
