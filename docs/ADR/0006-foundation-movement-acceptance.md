# ADR-0006: Foundation movement acceptance

- Date: 2026-12-19
- Status: Owner decision approved. Candidate qualification and acceptance evidence pending.
- Scope: PR-008ACAA under `phase.contracts`, with the phone check under `phase.foundation`.
- References: GDD §§4.1–4.2, 4.7–4.9, 14.2, 14.4, 14.9 and 15.6–15.7, Architecture §§1, 3, 6, 9 and 10.1, and ADR-0001 in Contracts §§1–2 and 4.

## Decision

At 03:25Z Khalid chose Path 2 on 2026-12-19 («الطريق الثاني، نفحصها بالعادي وأجرب على جوالي»).
At approximately 11:15Z he approved expanding ordinary checks («وافقت، وسّع الفحص العادي وكمل»).
The [hosted Unity EditMode ADR](hosted-unity-editmode.md) defines qualification and evidence.
The [one-time Lessons §13 exception](../LESSONS.md) permits these six exact deletions subject to that qualification.

## Archive and original locations

Archive commit: `55c01c955362eec1a6fc6d98180367cda163a023`.

The three retired scripts and their respective `.meta` companions are archived at these original paths:

- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs` and `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta`
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs` and `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs` and `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta`

Historical sources retained at their original paths, with existing Unity companions:

- Input pin inventory: `docs/tasks/PR-008AAA-input-lock.md` and `BuiltInOracleInputs.Validate` in `Assets/Editor/BuiltInOracleInputs.cs`.
- Replay recipe: `Assets/Tests/EditMode/BuiltInTraceInputs.json` and `Assets/Tests/EditMode/BuiltInTraceInputs.json.meta`.
- Oracle: `Assets/Editor/BuiltInHeroOracle.cs`, `Assets/Editor/BuiltInHitStopOracle.cs` and `Assets/Editor/BuiltInOracleObservations.cs`.
- Oracle rebuild recipe, patch and source audit: `docs/tasks/PR-008AAB-oracle-replay.md`.
- Scenario driver and capture: `BuiltInTraceScenario.Preflight` in `Assets/Editor/BuiltInTraceScenario.cs` and
  `BuiltInTraceCapture.Capture` in `Assets/Editor/BuiltInTraceCapture.cs`.

## Retired NUnit cases (29)

### BuiltInOracleInputTests (12)

- `OracleInputs_RejectDrift` with the following `scenario` arguments, one case each:
  `original`, `missing`, `behavior`, `shape`, `relocated`, `unauthorized`,
  `unrelated`, `scope`, `ambiguous`, `mixed`, `yaml`, `guid`.

### BuiltInOracleObservationTests (6)

- `Observations_ReportCompletedStepsInOrder`
- `Observations_ReportContactsAndResponsesInOrder(false)` and `Observations_ReportContactsAndResponsesInOrder(true)`
- `Observations_PreserveOracleBehavior`
- `ObservationBoundary_IsEditorOnly(false, "Step", "StepCompleted", fields)` with
  `Order:Int32 PreviousPosition:Vector3 Position:Vector3 Velocity:Vector2 State:HeroState Charges:Int32 MaxCharges:Int32 DashCount:Int32 UnlimitedCharges:Boolean DashTimeLeft:Single SlashTimeLeft:Single`.
- `ObservationBoundary_IsEditorOnly(true, "ContactResponse", "ContactResolved", fields)` with
  ``Order:ValueTuple`2 ColliderId:EntityId HitPoint:Vector3 RawNormal:Vector3 Landed:Boolean Remainder:Vector3 Velocity:Vector2``.

### BuiltInTraceTests (11)

- `Baseline_MatchesPinnedBuiltIn`
- `Capture_WritesCompleteTrace`
- `ChargeSpend_ConsumesOne`
- `Contact_ChangesMotion`
- `Kill_ChangesLivenessOnce`
- `Refund_ClampsAtCap`
- `StoppedSwipe_PreservesLegacyOrder`
- `Capture_ReplaysDeterministically`
- `Capture_RestoresStateOnFailure`
- `Capture_UsesExactEditorEntryPoint`
- `Capture_RejectsMissingOrInvalidSha`

## Acceptance evidence

Run the existing static checks and analyzer. The controller verifies installed qualification for the entire exact head-to-base diff
before dispatch and merge. Ordinary hosted EditMode workflow 436444862 runs from protected main on the exact candidate.
Require the full active suite's aggregate passing count, zero failures, zero skips and the independent seat receipt bound to head,
base, controller attempt and run. Exact-head source review establishes discovery and suite membership, including movement,
`DashModelTests` and `FoundationGateTests`. Hold the candidate until qualification and evidence are verified.
Historical capture, replay, preflight, sealed-reference comparison and individual hosted case receipts are outside acceptance.

## Owner phone check

Pending. After the chain through PR-008C merges, Khalid compares the pre-extraction 0.2 APK with the SHA-stamped post-chain
ARM64 APK on his phone under `phase.foundation`. Record both APK identities and his single verdict on whether Ascent looks the
same and movement feels the same across swipe, dash, slide, landing and control recovery after hit-stop. Capture a screenshot
or video for visual changes in the chain.

## Owner-authorized deferral
The owner-authorized Foundation deferral recorded in [PR-008D scope](../tasks/PR-008D.md) moves the pending
phone comparison to Gate 0; it does not grant a PASS or open `phase.foundation`. The exact computed prerequisite
rows and current trusted plan receipt are subject to the controller's keyed deferral; affected claims and merges
record the pending verdict. PR-018A, PR-026F, PR-026G, PR-026I and controller-gated successors remain outside it.
The single Ascent verdict above still compares the pre-extraction 0.2 APK and SHA-stamped post-PR-008C APK.
Retain both APK identities, reconciled build SHA, hosted receipts, exact-candidate qualification, full active suite,
seat receipt and the retired 29-case audit above. The separate [URP deferral](ADR-urp-acceptance-at-gate-0.md)
remains traceable to Gate 0; its obligations are not replaced by this deferral.
