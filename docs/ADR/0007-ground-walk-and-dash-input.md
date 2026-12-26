# ADR-0007 Ground walk and dash input

The owner approved charge-free ground walking for Gate 0 Gameplay. Tuning and phone acceptance remain pending.
Use the fixed-step input and collision contracts below. DashModel continues to own aim, charge and dash release.

## 1. Touch contract

Use the portrait **safe area** as the input rectangle and normalize it to `x,y ∈ [0,1]`, with `y=0`
at the bottom. The left walk zone is `x < 0.5` and `y ≤ 0.28`. The right zone is `x ≥ 0.5` and `y ≤
0.28`. Both zones reach the center so either thumb can reach both directions from a one-handed grip.
Direction is fixed at touch-down, including across the centerline. Arabic and English use the same
physical directions. Test bottom-band heights of 24%, 28%, and 32% with the same drag threshold.

### First gameplay touch down

An interactive UI hit at touch-down owns that finger through up or cancel. Otherwise, the first
touch starting inside the safe area owns gameplay. A low touch requests its side’s walk on the next
eligible simulation step. Touches higher up wait for drag. There is no hold timer.

### Move

At the first sample whose straight-line displacement from touch-down is **at least 4% of safe-area
width**, clear walk and enter aim in the same ordered input transaction. Aim stays latched until up
or cancel. Use the original down point for direction and length. Check the up sample too, so a fast
flick can cross the threshold and release between rendered frames. Apply dash sensitivity or
inversion after gesture classification.

### Up

Below threshold, release clears walk or ends an inert tap. In aim, release submits the existing dash
command with the quantized final aim. Existing charge, buffering, and rejection rules apply. Up and
down before the same simulation step produce no walk displacement.

### Additional fingers

Later fingers can operate interactive UI. They cannot steer, replace, or inherit gameplay ownership.
A finger already down must lift and start a new touch to acquire gameplay. A gameplay touch can
cross passive HUD or interactive controls without transferring ownership or clicking them.

### Cancel

OS cancel, focus loss, pause/modal opening, room exit/restart, or a safe-area/layout change clears
ownership and walk/aim. Require a fresh down. A cancel never synthesizes a dash release. Preserve
the host’s existing lifecycle rules for releases already submitted.

### Air, wall, active dash, or hit-stop

A low hold started airborne, wall-attached, or during a dash can remain held and begins walking only
on the first eligible grounded step. It can promote to aim at any time. During hit-stop, capture
touch transitions and release data in arrival order. Apply them at the next executed step. A hold
completed entirely during the stop produces no walk displacement.

### Aim slowdown

Only actual aim activates the existing budget. Low hold leaves the budget refilling at the ordinary
rate. Promotion stops walk immediately at the input boundary, even when the budget is exhausted or
the eventual release is rejected.


Keeping promotion in both walk zones preserves a quick dash from the same thumb position used to
reposition. Immediate walking makes the hold responsive. Its tradeoff is a small grounded step
before a slow drag crosses threshold, which should be measured on the phone.

## 2. Simulation and replay

Start with `groundWalkSpeed = 4.0 units/s`, `groundWalkAcceleration = 32 units/s²`, and
`groundWalkDeceleration = 48 units/s²` in versioned Balance data. Test speed `3–5`, acceleration
`24–48`, and deceleration `36–72`, changing one value at a time. The default reaches full speed in
15 steps at 120 Hz. Release brakes at the configured rate. Promotion to aim clears player-authored
walk velocity at the boundary. An accepted dash takes over movement under the existing dash rules.

- **Support and collision.** Resolve commands at the ordered input boundary. Give an active dash and
existing forced responses priority. Otherwise, apply walk only with valid ground support from the
preceding completed step. Sweep along the support tangent, block into solid walls, and resolve equal
contacts by existing time-of-contact and stable entity ordering. Ground walking into a wall stays
grounded and blocked. Existing airborne contact rules own wall attachment. Use a walkable slope
limit of **45°** from up and a **0.05-unit** downward support probe as initial config. A steeper
face cannot supply ground support. A walkable slope uses the same configured speed along its
tangent.
- **Ledges and platforms.** Allow walking off a ledge. At support loss, switch to the ordinary fall,
keep the resolved horizontal departure velocity, and apply no further walk acceleration in air. No
snap across gaps, step-up, or separate jump. Sample supporting platform motion at fixed-step
boundaries. Sweep the support carry delta through the same collision path before relative walking,
including at rest. Drop the support reference when contact is lost. On ordinary walk-off, carry the
platform’s horizontal step velocity into departure once. An accepted dash keeps its existing
velocity rule.
- **Combat, recharge, and landing.** Walk has no `dash_id`, sword sweep, hit, kill refund, or dash-
budget increment. Ordinary enemy contact and hazards still apply. Recharge runs on the existing
simulation clock at the existing rate, initially one charge per 144 executed steps below cap. Walk
neither resets nor accelerates it. Landing ends the movement chain only. Walking and standing leave
the existing score-chain timer and damage reset rules in force. Held walk can resume on the first
eligible step after landing. Only dash segments enter the training sword sweep.
- **Replay.** Record a versioned ordered command stream at execution boundaries. Walk intent is
`-1/0/+1`; aim stores a signed 16-bit pair of displacement components in units of `1/4096` safe-area
widths, rounded to nearest with ties away from zero and saturated. Classify gestures in the adapter
and record the resulting commands. Record executed-step index, within-step order, resets and applied
settings, plus the existing admitted timing, pause, hit-stop, and aim-budget inputs. Keep
`InputSampleId` for diagnostic correlation. Replay feeds the same commands without re-running touch
or UI hit testing. Compare ordered events and resulting state in the pinned reference environment,
including combined walk-to-aim, zero-step frames, platform motion, hit-stop, and reset. Keep the
existing 0 B stable-step and CPU budgets.


## Device acceptance

Use ADR-0006 for the post-extraction Ascent comparison. Record the stamped Gameplay APK SHA and active tuning.
On the owner's phone, walk both ways one-handed with no charges, observe recharge, and pass a target without
a hit. Dash from both zones. Verify UI isolation, cancellation, and control after landing and hit-stop.
At the calibrated reference pose, compare the player's back-wall shadow in wall-plane coordinates.
Accept displacement of at most 0.25 world units along each axis. Record the matched camera and pose.
