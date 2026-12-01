# Hosted Unity EditMode gate

## Decision

Local Unity remains the default release gate. This ADR supersedes the local-only
Unity rule and authorizes one additional controller-owned workflow,
`.github/workflows/unity-editmode.yml`. The PR-005C fast-check exception still applies.
Writer PRs may never change `.github/`.

The owner delegates bootstrap approvals and operation to the supervisor through
the existing controller plan, protection, and review procedures. The dedicated
controller identity alone dispatches on protected main. Attempt one uses a
GitHub-hosted Windows runner and the main-only `Unity ID` environment.
Sonnet and Codex review the exact head. Hosted authority additionally binds local
evidence and the hosted result to the candidate, base, controller attempt and run.

## Controller workflow pin

The separate controller-authored PR-005F row owns the workflow. The pinned
replacement is 34,264 bytes and 618 lines within the row's 800-line cap.
Its SHA-256 digest is
`7552e9f1c0168f5d6bc6175033c57aab30250bc030c0e8e6edd8d30ced840885`.

## Licensing and isolation

The verified Editor-bundled Licensing Client uses a dedicated disposable Personal
account without 2FA. The single-use runner may pass the credentials on argv to
`Unity.Licensing.Client --activate-ulf --username --password --include-personal`.
The bootstrap workflow deviates from the v24 design's pinned buildalon action.
It invokes the same argv directly using the client from a SHA-256-pinned standalone
Editor installer and verifies the client digest separately. This removes the
action's fallback downloads and post-job hook from the activation path. The direct
path requires supervisor qualification on the hosted image before enablement.
Verify the standalone installer before execution. Its pin covers the Editor and
bundled runtime dependencies. Installation uses the standalone installer exclusively.
Verify the bundled client before activation and again before return.
Activation runs before candidate checkout. The activation step suppresses client output.
Keep Unity account secrets exclusively in the main-only `Unity ID` environment.
Expose credentials only to the activation step and rotate the account on suspicion.
Audit installer and executable provenance, diagnostics, storage and checkout post
hooks before authorizing activation. Review and remove historical experiment logs
or artifacts with exposure and retire the experiment and its repository secrets.

Run the entire EditMode suite under a separate non-admin account with outbound
access blocked. Keep the runner, activation state and upload step outside that
account's authority. Verify activation storage, ACLs and the per-user outbound
block before staging. Warm the package cache from protected-main manifests in a
package-only project before the offline candidate run. Terminate the candidate's
processes before processing the fresh result. Parse and serialize NUnit results
in the existing trusted PowerShell process and upload fixed metadata and passing
counters. Resolve checkout cleanup from protected Git and runner paths.

An always-run step returns the license on both test and recovery dispatches.
This replaces the Buildalon `return-license: always` post hook, whose exit status
could mask a failed return. A separate trusted step queries the pinned Licensing
Client on the same runner without credentials using `--showEntitlements` and
uploads the empty-seat receipt for both dispatch purposes. Bind the receipt to the
workflow run and controller attempt. Query failures report the exit code when
available. A seat verification failure reports the lowercase output digest and
whether the grant exists. Raw client output stays in the runner process.
Use the controller runbook for qualification and receipt validation.
Qualify the absolute PowerShell path on the hosted image. Verify its candidate
deny ACL before launching any process under the candidate account. On return,
disable that account and sweep its remaining processes before invoking the
license client. Qualify the runner-bound grant and residual grant exposure.

The Editor and tests share a process. An artifact can bind a report to a run,
but the process supplies the counters. Trust depends on the qualified base,
unchanged executable and test closure, and the tested inert-input allowlist
relative to that base. This includes project configuration and importers.
Keep all other candidates on the local gate.

## Seat and budget

One job-level concurrency group and a durable controller lease protect the
hosted seat. Queue admission expires after 15 minutes, and the job has a
30-minute timeout. The configurable UTC-day occupancy cap starts at 120
runner-minutes. Reservations include teardown, cancellation and UTC overlap.
The persistent kill switch fences submissions, disables the workflow and
cancels active and queued work. Unproven hosted attempts switch the controller
to fresh local checks. Uncertain license state also quarantines the hosted seat. The local gate
and Android retain independent resource guards. A candidate-free probe can
clear the hosted quarantine before the operator re-enables remote mode.

A compromised runner could forge the seat check. OBS-1 accepts that risk with
a single-use runner, the disabled candidate account and process sweep, trusted
paths, controller-side occupancy accounting, the budget cap, kill switch and
automatic local fallback.

## Qualification record

Run 46313705135 is the single observed experiment, with 14 passing tests in about
14 minutes on 6000.6.10f1. Keep hosted mode disabled pending qualification.

- Independent hosted entitlement, qualified post-return Licensing Client query,
  occupied control and candidate-free activation and return receipt — pending.
- Activation provenance, cleanup, isolation, suite parity and adversarial rollout — pending.
- Controller-exclusive main and dispatch, strict required gate, close/merge exclusion,
  allocation expiry, complete run listings and occupancy bounds — pending.
- Historical EditMode count from the controller tier analyzer, inert-cohort overlap
  and go/no-go — pending. Fifty merges per day is a pipeline goal.
