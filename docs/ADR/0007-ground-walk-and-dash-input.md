# ADR-0007: Ground walk and dash input

Gate 0 contract for GDD §§4.1–4.3, 4.7–4.9, 11.4, 11.10–11.11, 14.2 and 15.4, 15.7–15.9.
Implementation and tuning are deferred to downstream rows; appearance and feel await phone acceptance.

## Movement

PlayerMotor owns horizontal ground motion, acceleration, braking, ledge departure and configured airborne carry.
Walking works with zero charges; it cannot initiate a sword hit, spend or refund a charge, or activate aim slowdown.
Walk intent cannot steer in air or override dash, wall response or hit-stop. At support loss preserve the resolved
horizontal departure velocity and any configured carry; no further walk acceleration applies in air. On release,
brake at the configured rate; collision blocks walls. Existing dash, hit and recharge rules remain unchanged.
PR-017B stores defaults and units in versioned balance settings: speed 4 units/s, acceleration 32 units/s² and
braking 48 units/s², initial values for device tuning, not hard-coded behavior. Any carry settings are versioned too.
The walk band is the lowest 28% of safe-area height, including its upper boundary; hold threshold starts at 0 s.
Both are versioned settings for PR-017B and device tuning; a longer hold threshold is a tuning option.

## Gesture transitions

One pointer is captured. At down, use the playable safe rectangle; its midpoint is `(xMin + xMax)/2`.
Use Unity 6000.6.10f1 `Screen.safeArea` and `Rect.Contains` at the adapter boundary: minimum edges are included,
maximum edges excluded. An outside or interactive UI down is rejected for that touch's lifetime; passive HUD is eligible.
Left of midpoint requests world left; midpoint and right request world right, fixed at down. Arabic and English keep
world directions and HUD positions unchanged. Other fingers cannot acquire or inherit capture until a fresh down.

| State and input | Transition |
| --- | --- |
| Eligible down | Capture; remember down position and side. Only a down in the lower band starts a hold timer. |
| Pending or walking, drift below drag threshold | Remain stationary for hold purposes while within configured drift tolerance of down; beyond tolerance reset the hold timer until stationary again. Active walk retains its side. |
| Pending in lower band, stationary time ≥ configured hold threshold | Enqueue quantized walk `-1` or `+1`; equality qualifies. |
| Pending or walking, displacement ≥ drag threshold | Enqueue neutral walk first if walking, then aim start; aim takes precedence over hold at the same sample. |
| Pending or walking, release below drag threshold | Enqueue neutral if walking; release capture, with no dash. |
| Aim, move | Enqueue quantized aim update; do not generate walk. |
| Aim, release | Enqueue one aim release and release capture; existing charge, buffering and rejection rules resolve it once. |
| Any captured state, cancel | Clear capture and walk/aim; never synthesize a dash release. A fresh down is required. |

Evaluate the release sample for drag before release, so a fast flick can promote and resolve once. Drag equality
qualifies from anywhere in the safe area, including the lower band. A down above the band never requests walk.
Thresholds, drift tolerance and their units belong to versioned balance settings and device acceptance.
Aim wins simultaneous walk/aim transitions; promotion's neutral command precedes aim start in the same sample.
A capture begun in air, on a wall or during dash may request walk, but motion waits for a grounded eligible step.

## Ordered simulation and lifecycle

Submit quantized walk and aim transitions through `ISimCommandSink` before the 120 Hz movement step. Preserve FIFO
arrival order and `InputSampleId` for all same-step transitions, zero-step frames and hit-stop; never silently discard.
Record each command's applied, rejected, replaced or dropped outcome, including overflow and lifecycle cleanup.
Walk is `-1/0/+1`; quantize aim displacement as signed 16-bit components in 1/4096 safe-area widths, rounded to
nearest with ties away from zero and saturated. `System.Math` supplies explicit quantization and `System.Array`
supplies bounded ordered buffers. Aim slowdown applies only to actual aim under its existing budget.

Release clears capture and walk, resolving aim once. Cancel, focus loss, pause, layout change, room exit and run
end clear capture, walk, queued stale input and buffered aim/dash without release; require a fresh touch on resume.
Room/run entry starts neutral. For training reset by fall or button, reset takes precedence over all same-boundary
input: drop and record stale commands, clear capture, walk intent and buffered aim/dash, restore entry motion and
both interpolation snapshots, then create the new `RoomAttemptId` before the first step. Rearm only on a fresh touch.

Downstream references at the task base: `Assets/_Sandspire/Runtime/Foundation/FixedStepClock.cs`
(`FixedStepClock.Advance`, `RequestHitStop`), `Assets/_Sandspire/Runtime/Gameplay.Unity/Legacy/DashModel.cs`
(`DashModel.TryDash`, legacy behavior), and `Assets/_Sandspire/Runtime/Gameplay.Unity/Build/BuildSha.cs`
(`BuildSha.IsValid`, SHA evidence). Preserve the stable-step 0 B and CPU budgets.

Aim correction publication and its phone tuning are governed by [ADR-0008](0008-aim-correction-publication.md).

## Replay checklist for PR-026C–E

- Record initial state, run seed, content, balance, generator and RNG versions and the pinned environment.
- Record every quantized command with step index, within-step ordinal, `InputSampleId`, and outcome: applied,
  rejected, replaced or dropped. Include resets, attempt IDs, applied settings and admitted timing including
  zero-step frames, pause, hit-stop and unscaled aim-budget timing.
- Replay commands in order without repeating touch classification or UI hit tests; compare resulting state and
  ordered outcomes in the pinned environment. Explicitly reject incompatible versions; do not claim cross-platform parity.
- PR-026C owns encoding. Cover promotion, hit-stop, reset and replay parity with fixed seeds and injected time.

## Device acceptance: PR-026F

On a real Android phone use ARM64 IL2CPP, min SDK 26, target 36 and portrait. Record device and OS, safe areas,
Arabic and English locales, effective settings, APK identity and matching session SHA, plus screenshot or video.
Exercise both directions at zero charges, neutral hold and release, UI isolation, dash promotion both directions,
braking at a ledge, target approach, and pause or reset while held. Test a hold above the band: no walk; drag dashes. Judge direction indicators, readability and feel.
Retain existing Gate 0 movement, charge and feel comparisons. Foundation Ascent comparison remains in ADR-0006.
