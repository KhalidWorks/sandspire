# Hosted Unity EditMode as the primary gate for all checks

- Date: 2026-12-05
- Status: Accepted
- Affected GDD section: None.
- Decision reference: Khalid, 2026-12-05, supervision session, verbatim «موافق والفترة يكون ثلاث فحوصات فقط» (recorded in the supervisor STATE and the controller journal).

## Context

The existing ADR says “Local Unity remains the default release gate” and “Keep all other candidates on the local gate,” which includes executable-changing candidates. [Hosted Unity EditMode gate](hosted-unity-editmode.md)

The local machine runs one Unity check at a time and repeatedly hits `LOW_MEMORY` holds, as recorded in the journal on 2026-12-02, 2026-12-03, and 2026-12-04.

## Decision

1. GitHub-hosted Unity EditMode becomes the primary gate for every candidate, including executable-changing candidates. Local Unity is the fallback when hosted checks are unavailable or quarantined, the kill switch is engaged, or the daily cap is reached.
2. Cutover requires a parity window of exactly three checks. For each of three candidates, the hosted and local results for the same head must have the same verdict and identical passed and failed test counts. Any disagreement blocks cutover and triggers an investigation. The window restarts after the investigation.
3. Until the controller records cutover, the existing local default remains in force, with executable-changing candidates on the local gate. At recorded cutover, this ADR supersedes the sentence “Keep all other candidates on the local gate.” [Hosted Unity EditMode gate](hosted-unity-editmode.md)
4. The persistent kill switch, daily occupancy cap, automatic local fallback, receipt verification and run binding, merge-intent fencing, protected-path approvals, idempotent keys, local fast gate, and Sonnet and Codex review remain in force. The owner never merges by hand.

## Alternatives

None.

## Consequences

More checks run on GitHub. The local machine is used for writing and as fallback. Hosted minutes are consumed faster, and checks fall back to local when the cap is reached.

Separate controller work to enforce parity and cutover will be reviewed and deployed in later tasks. No balance, gameplay or dependency change.
