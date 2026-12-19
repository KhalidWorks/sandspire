# Hosted Unity EditMode gate

## Decision

Unity must never run on the owner PC, including as a default, fallback, parity,
or recovery check. The existing controller-owned `.github/workflows/unity-editmode.yml`
exception and the PR-005C fast-check exception still apply.
Writer PRs may never change `.github/`.

The owner delegates bootstrap approvals and operation to the supervisor through
the existing controller plan, protection, and review procedures. The dedicated
controller identity alone dispatches on protected main. Attempt one uses a
GitHub-hosted Windows runner and the main-only `Unity ID` environment.
Sonnet and Codex review the exact head. Hosted authority additionally binds local
evidence and the hosted result to the candidate, base, controller attempt and run.

## Path 2 candidate execution and merge

On 2026-12-19 at 03:25Z Khalid chose Path 2 («الطريق الثاني، نفحصها بالعادي وأجرب على جوالي»).
At approximately 11:15Z he approved expanding ordinary hosted checks («وافقت، وسّع الفحص العادي وكمل»).

The controller may dispatch ordinary hosted EditMode for a candidate that adds
or modifies regular runtime C#, Editor C# or EditMode test files when the
installed qualification covers the actual diff. The existing qualified
inert-input scope still applies. The expansion for retirement, relocation and
package changes is limited to the following cases.

- PR-008ACAA may retire fixtures at these six exact paths, subject to qualification
  covering the deletions and the resulting active suite.
  - `Assets/Tests/EditMode/BuiltInOracleInputTests.cs`
  - `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta`
  - `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs`
  - `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta`
  - `Assets/Tests/EditMode/BuiltInTraceTests.cs`
  - `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta`
- PR-008B may relocate assets atomically with their companion `.meta` files and
  preserve the GUIDs. Declare every exact source and destination pair, including
  the metadata paths, in the candidate scope. The installed qualification must
  cover those pairs and verify the moves and GUID preservation in the actual
  diff. Treat each move as a unit.
- The approved PR-007A URP transition of `Packages/manifest.json` and
  `Packages/packages-lock.json`, and any PR-007B package transition, are
  ineligible until a qualified candidate-package workflow is delivered through
  protected approval. The installed qualification must cover the actual package
  diff before dispatch and merge. The ordinary protected-main package cache
  procedure alone provides no authority for candidate package transitions.

Before dispatch and again before merge, the controller verifies that the
installed qualification covers the entire actual diff between the exact head
and base. The hosted receipt must report the passing count, zero failures and
zero skips for the full active EditMode suite on those exact SHAs. Sonnet and
Codex review the test sources at the exact head to establish suite membership.
The qualified workflow reports aggregate counters only. Individually named case
results are unnecessary.

The controller may merge under the existing protected merge procedures only
after the exact-head reviews, required local checks and hosted receipts are
verified, including the independent seat receipt and the binding to the
candidate, base, controller attempt and run. Khalid's merge approval still
applies. Any change of head or base invalidates that evidence for merge. Under
remote-only routing, hold any ineligible or unproven candidate, including when
the hosted route is unavailable.

For PR-008ACAA, PR-008ACA, PR-007A, PR-007B, PR-008B and PR-008C, Path 2 removes
sealed Built-in reference comparisons from movement acceptance. That acceptance
has no dependency on reference extraction, recorded-input replay, the five-case
comparison, `Compare_*` cases or `Baseline_MatchesPinnedBuiltIn`.

After the chain through PR-008C has merged, Khalid compares the pre-extraction
0.2 APK with the SHA-stamped post-chain APK on his phone. Record his single
verdict on whether movement feels the same under `phase.foundation`, with the
identity of both APKs.

## Licensing and isolation

The verified Editor-bundled Licensing Client uses a dedicated disposable Personal
account without 2FA. The single-use runner may pass the credentials on argv to
`Unity.Licensing.Client --activate-ulf --username --password --include-personal`.
The bootstrap workflow deviates from the v24 design's pinned buildalon action.
It invokes the same argv directly using the client from a SHA-256-pinned standalone
Editor installer and verifies the client digest separately. This removes the
action's fallback downloads and post-job hook from the activation path. The direct
path requires supervisor qualification on the hosted image before enablement.
Activation runs before candidate checkout. The activation step suppresses client output.
Keep credentials in the activation step and rotate the account on suspicion.
Audit installer and executable provenance, diagnostics, storage and checkout post
hooks before authorizing activation. Review and remove historical experiment logs
or artifacts with exposure and retire the experiment and its repository secrets.

Run the entire EditMode suite under a separate non-admin account with outbound
access blocked. Keep the runner, activation state and upload step outside that
account's authority. Warm the package cache from protected-main manifests in
a package-only project before the offline candidate run. Terminate the candidate's
processes before validating the fresh result in PowerShell and uploading fixed
metadata and passing counters. Resolve checkout cleanup from protected Git and
runner paths. Run license return on both dispatch purposes. Require a receipt
bound to the workflow run and controller attempt from a separate credential-less
Licensing Client query on the same runner using `--showEntitlements`. Query
failures report the exit code when available. A seat verification failure
reports the lowercase output digest and whether the grant exists. Raw client
output stays in the runner process.
Qualify the absolute PowerShell path on the hosted image. Verify its candidate
deny ACL before launching any process under the candidate account. On return,
disable that account and sweep its remaining processes before invoking the
license client. Qualify the runner-bound grant and residual grant exposure.

The Editor and tests share a process. An artifact can bind a report to a run,
but the process supplies the counters. Trust depends on the qualified base and
the installed qualification for the actual candidate diff, including its
effects on executable and test closure, project configuration and importers.
Inert-input eligibility still depends on the tested allowlist relative to the
qualified base.

## Seat and budget

One job-level concurrency group and a durable controller lease protect the
hosted seat. Queue admission expires after 15 minutes, and the job has a
30-minute timeout. The configurable UTC-day occupancy cap starts at 120
runner-minutes. Reservations include teardown, cancellation and UTC overlap.
The persistent kill switch fences submissions, disables the workflow and
cancels active and queued work. Unproven hosted attempts stay held. Uncertain license state also quarantines the hosted seat. Android retains its independent resource guard. A candidate-free probe can
clear the hosted quarantine before the operator re-enables remote mode.

A compromised runner could forge the seat check. OBS-1 accepts that risk with
a single-use runner, the disabled candidate account and process sweep, trusted
paths, controller-side occupancy accounting, the budget cap, kill switch and
fail-closed routing.

## Hosted reference extraction

PR-005N authorizes one additional controller-owned workflow,
`.github/workflows/unity-reference.yml`. It runs only by controller dispatch on
protected main. All other cloud CI paths stay deferred.

The credential-free, bounded hosted Windows preflight rehearses inert fixtures
and measures the pinned installer and binaries. It neither activates a Unity
license nor runs the Editor. The reference extraction job requires current
fixture or production authority. It shares the ordinary workflow's job-level
concurrency group and durable seat lease, daily occupancy cap, kill switch,
bounded activation and return, and quarantine controls.
The reference extraction job has a temporary 60-minute timeout, to be replaced
with the measured ceiling after the fixture cohort.

Protected delivery requires exact owner approval of the initial regular file
and its bounded preflight command. The foundation cap stays at 800 changed
lines. When the actual diff exceeds it, only the reviewed single-path delivery
tuple may use an exception for its exact predecessor or initial absence,
candidate blob, and measured additions and deletions. The protected proposal
records those counts and the exception for each approved delivery.

A protected successor uses the same path and fresh approval binding the exact
installed predecessor and reviewed successor. Turn reference routing off,
disable the workflow, and settle all reference allocations and preflight runs
before delivery. Retain historical readers and receipts. Repair uses newly
pinned runnable bytes and repeats verification. Revert uses reviewed inert bytes
with no activation or Unity execution.

## Qualification record

Bootstrap experiment 46313705135 recorded 14 passing tests in about 14 minutes
on 6000.6.10f1. Keep hosted mode disabled in the absence of an installed
qualification. Path 2 defines the eligible scope subject to that qualification.

- Independent hosted entitlement, qualified post-return Licensing Client query,
  occupied control and candidate-free activation and return receipt — pending.
- Activation provenance, cleanup, isolation, suite parity and adversarial rollout — pending.
- Controller-exclusive main and dispatch, strict required gate, close/merge exclusion,
  allocation expiry, complete run listings and occupancy bounds — pending.
- Historical EditMode count from the controller tier analyzer, inert-cohort overlap
  and go/no-go — pending. Fifty merges per day is a pipeline goal.
