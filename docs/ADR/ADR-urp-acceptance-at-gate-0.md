# ADR: URP acceptance at Gate 0

- Date: 2026-12-22
- Status: Approved by Khalid
- Scope: PR-007A and PR-026F
- References: GDD §§4.2, 4.8, 14.1, 14.9, 15.3 and 15.7–15.8, Architecture §9 and Dependencies §§6–7

## Context

PR-007A converts the 0.2 prototype from Built-in to URP. Its original per-row acceptance included a sealed Android ARM64 APK build, an Ascent run on Khalid's phone, a Built-in versus URP visual comparison and acceptance of movement feel.

## Decision

On 2026-12-22 Khalid decided «ناجلها للجولة 0». The sealed Android ARM64 APK build, the Ascent run on Khalid's phone, the visual comparison and movement-feel acceptance for the URP switch move from PR-007A to Gate 0 (PR-026F).

PR-007A retains all other requirements:

- Convert 0.2 to URP, lock the packages and update material selection in `ProjectSetup`.
- Update the generator's URP references for Gameplay.Unity and Presentation as needed, and refresh the generated fingerprints.
- Match Unity's actual package resolution exactly against the full approved, locked package set. Stop package admission and report `NEEDS_LIBRARY` on any difference.
- Require qualified candidate-package admission that covers the actual diff, protected approvals and merge reviews.
- Require the hosted full active EditMode receipt from workflow 436444862 on the exact candidate head and base, with the aggregate passing count, zero failures and zero skips. Review the test sources at that head to establish suite membership.

PR-026F adds the following checks to Gate 0:

1. Build the sealed Gate 0 Android ARM64 APK, install it on Khalid's phone and start Ascent without startup errors.
2. Match the candidate SHA to both the APK stamp and the Unity log from that same session. Attach a screenshot or video tied to the session.
3. Compare the pre-extraction Built-in 0.2 build with the Gate 0 URP build in Ascent using the same camera framing and play states. Record both APK identities and Khalid's verdict on look and movement feel across swipe, dash, slide, landing and control recovery after hit-stop.

This decision supersedes only PR-007A's per-row device and visual acceptance. The `phase.foundation` same-look and same-feel phone check still takes place on the merged Foundation APK before P0 opens, as specified in [ADR-0006](0006-foundation-movement-acceptance.md) and the [hosted Unity EditMode ADR](hosted-unity-editmode.md).

## Alternatives

The original plan placed the URP APK build, phone run, visual comparison and movement-feel acceptance in PR-007A. Khalid chose to defer that evidence to Gate 0.

## Consequences

URP rendering regressions can first surface at the Foundation phone check or at Gate 0. To roll back the URP conversion, revert the PR-007A merge.

A matching plan revision lands after this ADR and edits only the PR-007A and PR-026F rows in `docs/PR_PLAN.md` and `docs/plan/plan.json`.
