# ملخص لخالد

- هذا العقد المعتمد يحدد ترتيب المحاكاة ومسؤولية كل نظام قبل بدء التنفيذ.
- تبقى السحبة أثناء توقف الضربة محفوظة وتُنفذ عند أول فرصة متاحة.
- القتال يملك القلوب والحصانة والحاجز؛ الحركة تملك الموضع والسرعة والاندفاع.
- تُحسب الأخطار والضرر قبل نتيجة الغرفة؛ موت اللاعب ينهي الجولة حتى لو اكتمل الهدف في الخطوة نفسها.
- المكافآت والمشتريات تُسجل مع الرصيد في حفظ ذري، ولا تظهر مكافأة قبل نجاحه.
- في اللعب العادي، إغلاق التطبيق والعودة إليه يعيدان الغرفة الحالية من حالة دخولها المحفوظة، أو يكملان من الغرفة التالية عند الإغلاق بين الغرف؛ وإرساله للخلفية أثناء القتال يعيد الغرفة من حالة دخولها؛ الإيقاف اليدوي يحتفظ بالحالة. في التحدي اليومي المصنف، الخلفية توقف اللعب تلقائيًا ويستأنف من اللحظة نفسها دون إعادة الغرفة، وإغلاق التطبيق أو قتله من اللاعب أو النظام ينهي المحاولة بالنقاط المحققة. الموت المسجل لا يُلغى.
- إذا أُغلق التطبيق بعد وقوع الموت وقبل تأكيد حفظه الدائم، تبقى فجوة يجب أن يغلقها PR-048 وPR-067 قبل ضمان عدم التراجع عن الموت.
- النقاط المكتسبة بعد آخر حفظ عند دخول الغرفة تضيع إذا قُتل التطبيق.
- قرارات التطبيق المعتمدة موجودة في آخر الوثيقة.

# ADR-0001 — Unified contracts

Status: Accepted (Khalid, 2026-11-26) · Date: 2026-11-26

قاعدة إتاحة Foundation لكل assembly معتمدة من خالد 2026-11-26، ضمن ADR-0001.

Scope: Tower 1 and the foundations needed to implement it; Architecture §§3–10.1,
GDD §§4, 5.3, 8, 13, 14, 15.6–15.7. Khalid approved ADR-0001 before TASK-0001.
Configuration values below are initial GDD values, not hard-coded constants.

## 1. Simulation and time

- A single simulation clock advances in fixed 1/120 s steps. `Runs.SimulationHost` feeds the Foundation `FixedStepClock`, accumulates elapsed frame time and executes whole steps. Presentation interpolates
  between the previous and current completed snapshots; interpolation never changes state. Composition owns one app-lifetime `SimulationHost`; its frame driver calls the Unity input adapter (PR-022) to convert touches into aim start/update/cancel/release commands and enqueue them through `ISimCommandSink` in Contracts, owned by SimulationHost; UI pause/resume buttons enqueue pause commands through the same sink. The driver calls `Tick(elapsed)` every frame in all app states, passing elapsed time only. Tick first drains the out-of-step event queue on the main thread, then advances simulation only with an active run, not paused and not waiting for a durable save.
- Admit at most 50 ms of elapsed time per frame and execute at most 6 steps per frame. Retain any fractional remainder; time above the admission limit and whole steps beyond
  the 6-step cap are dropped and reported as `simulation_overrun`, never silently hidden. At 60 FPS expect 2
  steps, at 30 FPS 4. A sustained overload slows simulated time relative to real time; do not enlarge the step or skip simulated steps to catch up.
- Combat requests hit-stop through `IHitStopRequester` in Contracts, implemented by Runs and wired by Composition. Resolved direct sword hits request hit-stop, including killing sword hits; boss defeat requests hit-stop regardless of damage source (GDD §4.8). Other burn ticks, indirect damage, hazards and damage to the player do not request it. Hit-stop
  uses unscaled elapsed time; overlapping requests use the maximum of remaining stop time and the new request, never add durations. A hit requests 60 ms, a killing hit
  100 ms (initial values); boss defeat uses the existing killing-hit value. The current step completes; all pending whole steps and the fractional remainder
  already in the accumulator are retained. While stopped, admit no time to the accumulator and freeze simulation timers. Consume stop time using the full unscaled
  elapsed frame time, without the normal admission clamp. If stop expires mid-frame, process only the leftover frame time under the normal clamp and slow-motion rules;
  retained steps execute before newly admitted steps; whole steps beyond the per-frame cap are dropped and reported as `simulation_overrun`. Pause freezes the accumulator and
  remaining stop time; neither is consumed until resume. The input adapter captures releases during the stop in arrival order, including their
  aim data; enqueue and record them for the next executed step. DashModel buffers a swipe during a dash for the first eligible moment; queue versus replacement is deferred
  to PR-018. No stopped time is simulated.
- Aiming slow motion is ×0.5 initially, with a 2.0 s budget replenished by 1 s per 3 s (GDD §4.1). On each frame outside hit-stop and pause, first clamp unscaled
  elapsed time to 50 ms; use that admitted simulation time from `FixedStepClock` (unscaled by hit-stop) to drain the budget while slow motion is active, or refill it otherwise, capped at its maximum. Split a frame
  at budget exhaustion: scale only the portion with budget, then admit the remainder at normal speed. Scale after clamping, before adding to the accumulator. Neither
  discarded time nor stopped/paused time drains or refills the budget.
- Commands enter only through `ISimCommandSink`. At the start of the next step, the host applies queued commands in arrival order: aim start/update/cancel/release to `Movement.DashModel`, pause/resume to the `Runs.RunManager` pause state, and re-center through Rooms. Pause and aim-active are owned by those respective models; others read them through read-only Contracts views. Every accepted release waits for the next executed step, including across zero-step frames and hit-stop. While paused, a control boundary at the start of a prospective step processes pause/resume requests without advancing simulation; aim input while paused is rejected. The queue is cleared on room exit or restart, run end and durable-save wait; input is rejected when no run is active or during that wait.
- `Runs.SimulationHost` executes each step, in order: **input → movement/dash (including swept collision) → combat (including synchronous skill modifiers) → enemies → bosses → projectiles → hazards → rooms → runs → events flush**.
  At the start of combat, Combat calls `ISkillRuntime.Tick(step)` through Contracts: Skills advances all skill runtime timers and skill-created area effects, including trails, applying their damage through Combat in stable order. Then CombatResolver calls each target owner in stable entity_id order to advance status and defense timers, including burn ticks, mark/freeze expiry and
  invulnerability; burn damage resolves synchronously before the remaining combat actions. Enemy and boss systems advance their own AI and attack timers, enqueueing projectile
  spawns before the projectile phase. Combat advances all projectiles, including new spawns, and resolves impacts before hazards. Rooms owns hazard state and
  advances hazards through its contract; Composition wires other producers to Combat. Every damage or kill from skills, enemies, bosses, projectiles or hazards calls
  CombatResolver synchronously, completing its consequences before continuing. Combat synchronously invokes modifiers, resolves deaths and kill charge restoration before
  hazards and room evaluation. No event listener decides combat. If player death and room clear coincide, death takes precedence: Runs fails the run and Rooms does not
  commit a clear or its reward for that step.
- Use swept collision over the whole movement/sword path, not just the endpoint; respect walls and moving targets. Order simultaneous candidates by time of impact,
  then stable `entity_id`; one direct sword hit per target per `dash_id`.
- Resolve: candidate → validity → deduplication → direct damage and skill modifiers → caps → apply → hit/death → kill effects → combo and charge restoration → enqueue
  notifications. `IHitModifier` implementations and secondary effects execute in ordinal order of their skill `content_id`. Secondary effects retain the original dash ID and cannot retrigger themselves. Merge effects from the same source in CombatResolver. Charge restoration
  on kill is a direct part of combat flow, not an event listener.
- Direct damage is `base × permanent multiplier × min(3, 1 + sum(skill bonuses))`; indirect damage is capped at 50% of direct damage per target per dash. Other caps:
  one barrier, 4 charges, recharge interval at least 0.8 s, normal enemy freeze at most 0.8 s per activation, no boss freeze, burn/cold marks 3 each and electric marks 2.
  Boss marks become weakness capped at +15% in exposed windows. Burn refreshes rather than stacks; synergies do not automatically duplicate effects (GDD §8).
- Dash initially consumes one charge on release, not on aim or rejected input; start with 2, recover one every 1.2 s and one per kill up to the cap. Initial distance is
  1.5–6.5 units at 26 units/s. These and other movement values come from balance data.
- `DeterministicRng` has a specified, versioned algorithm. The run seed is a recorded input supplied from outside simulation as `RunStartRequest.seed`; Runs records it at run creation in save and replay. Daily seed derivation is deferred. At room entry it derives `room_seed` from (run seed, room_index), saves it, and derives each stream from (`room_seed`, stream name): collectively (run seed, room_index, stream name). All four streams are room-scoped; no run-scoped stream exists. On a room restart, validate the saved `room_seed` against run seed and room_index, report any mismatch and do not silently continue; re-derive the streams from the saved `room_seed`. Restarted rooms begin from entry; no mid-room draws or actions are replayed. A Daily Challenge resumed from background continues with its existing stream states. Given the same inputs and draw order, a restarted room produces the same draws as its original attempt. Presentation cannot access these streams.

  | Stream | Scope | Sole drawing consumer and mutator |
  | --- | --- | --- |
  | Room templates | Room | Rooms |
  | Enemies | Room | Enemies |
  | Skills | Room | Skills |
  | Rewards | Room | Rewards (Economy) |

  Runs saves prior template and generator choices and passes them to Rooms as recorded input, including on resume, to enforce run-wide generation rules. Runs owns stream lifecycle only: it creates and disposes the instances; Composition supplies each only to its named consumer. Room exit occurs only after the cleared room’s rewards and any skill draft offer are drawn and durably saved: Rewards draws reward grants first, then Skills draws the draft offer after rooms 3, 6 and 9. Only then are the room streams disposed. Simulation code must not use
  `UnityEngine.Random`, `UnityEngine.Time`, `System.Random`, `System.Threading`, `Task`, `Guid.NewGuid`, `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`,
  `System.Security.Cryptography.RandomNumberGenerator`, PLINQ (`AsParallel`), `Environment.TickCount`, `Environment.TickCount64` or `Stopwatch`. Calls to
  `GetHashCode` or `HashCode` are forbidden outside `GetHashCode` overrides. Ordered iteration is mandatory for `Dictionary` and `HashSet`: everyone uses
  `Sandspire.Foundation.Ordered.CopyKeys`, which PR-011 (Foundation utilities) builds to copy keys into a caller-owned buffer and sort in place without allocation. Until PR-011 merges, no feature PR may enumerate `Dictionary` or `HashSet` in simulation code. Once available, only its body may enumerate these collections; ban `foreach`
  and LINQ over them and their key/value, `IDictionary` or `IEnumerable` views elsewhere. Every simulation sort must use a deterministic total, tie-free order between distinct items, including the Ordered comparers;
  tests cover this and indirect enumeration. Presentation callbacks cannot decide outcomes. Roslyn enforcement belongs in PR-005A; it does not yet exist. Scope: Sandspire.Foundation, Sandspire.Contracts, Sandspire.Movement, Sandspire.Combat, Sandspire.Skills, Sandspire.Enemies, Sandspire.Bosses,
  Sandspire.Rooms, Sandspire.Runs, Sandspire.Economy, Sandspire.Progression and Sandspire.Content. Simulation-facing Sandspire.Gameplay.Unity adapters, including collision candidates and
  spawning, follow the same rules and are reviewed for them. Checks reject banned symbols and collection enumeration in scope; aliased views and total ordering require
  review where not mechanically checkable. Dependency checks reject Presentation references from simulation.
- Determinism inputs include initial state, run seed, content, balance, generator and RNG versions, the ordered input command stream including aim transitions, pause/resume and re-center commands, and admitted timing including hit-stop, pause and unscaled aim-budget timing. The
  reference environment uses repository-pinned Unity and packages, the same OS, architecture, scripting backend and build configuration; no cross-platform parity
  is assumed. Defer replay trace format to the replay task. TASK-0002 compares the state and outcomes exposed by both 0.2 and the port under the same inputs and
  reference environment for Architecture §10.1's five golden scenarios.
- Stable steps, dashes, hits and event dispatch allocate 0 B; budget ≤1.5 ms CPU per step and ≤3 ms/frame at 60 FPS. The single simulation event bus has two capacity partitions: combat 128 events/step and a room queue of 512 events; the bus owns both partitions and SimulationHost manages their simulation lifecycle. Secondary-effect depth is 4. Overflow is a critical test failure; never silently drop damage or death. High-level AI runs at 10–20 Hz, target search at
  5–10 Hz, while movement, collision and combat timers run at 120 Hz.

The adapter submits quantized walk and aim transitions through `ISimCommandSink` before the 120 Hz movement step.
SimulationHost preserves FIFO arrival and `InputSampleId`, including same-step transitions, zero-step frames and hit-stop.
Record each command as applied, rejected, replaced or dropped; no silent overflow. ADR-0007 defines precedence and cleanup.
Release, cancel, focus loss, pause and room/run boundaries clear capture and intent as specified there. Training reset clears
stale queue and buffered aim/dash, restores entry motion and both snapshots before a fresh touch in the new `RoomAttemptId`.
Replay records step and within-step ordinal, quantized payload, initial state, seed, versions, timing, resets and applied settings;
it requires matching outcomes in the pinned environment and explicitly rejects incompatible versions. Encoding is PR-026C.

## 2. State ownership and identifiers

One owner mutates each state; readers receive readonly views/snapshots. Requests are
explicit calls through Contracts interfaces or orchestrated by Runs/Composition, not
shared mutable references. Application → Profile → Run → Room → Entity scopes end
in that order of containment; references and subscriptions cannot outlive their scope.

| Mutable state | Owner (module/type) | Readers | Change request |
| --- | --- | --- | --- |
| Simulation clock, accumulator and hit-stop | Runs / SimulationHost owning the Foundation FixedStepClock instance | Movement, Combat, Runs, Presentation | Composition wires `IHitStopRequester`, implemented by Runs; Composition frame driver calls `SimulationHost.Tick` with elapsed time only |
| Aim slow-motion budget | Movement / slow-motion budget (PR-020) | Runs | Composition frame driver passes elapsed time to `SimulationHost.Tick`; Movement reads aim-active from DashModel through a read-only Contracts view and receives admitted simulation time from FixedStepClock, unscaled by hit-stop; Runs applies its budget decision to the clock |
| RNG stream lifecycle | Runs / SimulationHost | Rooms, Enemies, Skills, Economy | Host creates room streams at room entry and disposes them at room exit; each named consumer above alone draws from and mutates its stream |
| Player hearts, alive state, invulnerability and barrier | Combat / PlayerState | Movement, Skills, Rooms, Runs, Presentation, UI | CombatResolver applies damage/heal and defense changes through player contract |
| Player position, velocity, walk intent and support carry | Movement / PlayerMotor | Combat, Enemies, Bosses, Rooms, Runs, Presentation, UI | Input, collision and movement commands |
| Pending input-command queue | Runs / SimulationHost | Movement, Rooms, Runs | The adapter, UI and re-center request enqueue commands through `ISimCommandSink`; the host applies them at the input boundary as specified in §1; DashModel owns any swipe buffered during a dash |
| Aim, dash, charges and recharge | Movement / DashModel | Combat, Skills, Runs, Presentation, UI | Input commands; Combat directly requests kill restoration; Skills supplies movement modifiers through a Contracts interface wired by Composition when needed |
| Player last safe point | Movement / PlayerMotor | Combat, Rooms, Runs | Motor records collision-validated safe positions; Rooms initializes the entry point; Rooms alone requests return through Contracts after pit damage or re-center |
| Enemy position, velocity, AI state and attack timers | Enemies / EnemyState | Combat, Skills, Rooms, Presentation | Enemy logic advances state; Combat or Skills requests collision-checked displacement through Contracts |
| Boss position, velocity, AI state and attack timers | Bosses / BossState | Combat, Skills, Rooms, Presentation | Boss logic advances state; Combat or Skills requests collision-checked displacement through Contracts, subject to boss immunity |
| Enemy health, status and life | Enemies / EnemyState | Combat, Skills, Rooms, Presentation | Combat applies resolved damage/status through enemy contract |
| Boss health, status and phase | Bosses / BossState | Combat, Rooms, Presentation, UI | Combat applies resolved damage/status; boss logic requests phase transitions |
| Hazards and their state | Rooms / hazard system | Combat, Runs, Presentation | Room plan creates them; hazard system advances them and calls Combat for damage through a Contracts interface wired by Composition |
| Projectile state | Combat / projectile system | Enemies, Bosses, Skills, Rooms, Presentation | Enemies and other producers request spawns through Contracts; Combat advances and resolves impact |
| Entity spawn sequence | Runs / SimulationHost per-attempt allocator state | Movement, Combat, Enemies, Bosses, Skills, Rooms | Runs implements `IEntityIdAllocator` in Contracts; Composition wires it to spawners, which request IDs in deterministic order; reset at attempt start |
| Simulation event bus partitions and event sequence | Contracts / TypedEventBus owns both partitions; Runs / SimulationHost manages their simulation lifecycle | All publishers and subscribers | Composition supplies the one app-lifetime bus to Runs and out-of-run systems; publishers enqueue through Contracts; bus assigns sequence and flushes in order |
| Training target state, colliders and hit registry (temporary, room attempt) | Gameplay.Unity / training step participant | Presentation via copied snapshots | Direct hit and kill resolution and charge restoration; reset via `ITrainingResetParticipant.ResetTraining(RoomAttemptId)` before the first step; PR-013AE, PR-023C and PR-023D |
| Hit registry, damage and combo resolution | Combat / CombatResolver | Skills, Runs, Presentation, UI | ApplyHit or hazard request; registered modifiers via contract |
| Player skill levels and all skill runtime state, including timed buffs and skill-created area effects | Skills / SkillSystem | Combat, Runs, UI | Run selection; Combat calls `ISkillRuntime.Tick(step)` through Contracts at the start of combat |
| Room plan, objective and completion | Rooms / RoomManager | Runs, Presentation, UI | Run starts room; direct combat outcome/objective calls |
| Run score and combo | Combat / ScoreTracker and ComboTracker (PR-029) | Runs, UI, Infrastructure | Combat owns scoring and combo; Runs reads score only through the read-only Contracts `IScoreView` for room-entry save and Daily end |
| Run phase, pause state, seed and choices | Runs / RunManager | Rooms, Skills, UI, Infrastructure | Explicit start, choice, pause and outcome commands |
| Currency balances, XP and player level | Economy / EconomyService | Progression, Runs, UI, Infrastructure | Ledger-authorized credit/debit; no direct balance writes; XP and level details deferred to PR-063/PR-077 |
| Reward and purchase transaction records | Economy / RewardLedger | Economy, Runs, Infrastructure, UI via Contracts readonly view | Grant/purchase with stable idempotency key; duplicate returns prior result |
| Permanent progression | Progression / ProgressionService | Runs, UI, Infrastructure | Explicit unlock/upgrade request; purchases through ledger |
| Durable profile and save bytes | Infrastructure / SaveRepository | Run/progression via save contract | Atomic durable commit or load through Contracts; acknowledge only after success |

| ID | Format and scope | Lifetime and generator |
| --- | --- | --- |
| `content_id` | Stable uppercase documented ID, e.g. `E01`; unique across catalog | Permanent; authored in source JSON, never derived from display name |
| `run_id` | Opaque unique ID | One run and its persisted records; requested once at run creation from `IIdGenerator`, recorded in replay/save |
| `room_instance_id` | `(run_id, room_index)` | One room visit; Runs derives from persisted run and room sequence index |
| `room_attempt_id` | `(room_instance_id, attempt_id)` | Runs requests a fresh opaque unique attempt ID from `IIdGenerator` at each room start or restart; records it in trace and save before play |
| `entity_id` | `(room_attempt_id, spawn_sequence)` | Per-attempt entity allocator assigns in deterministic order; sequence resets each attempt, IDs never reused |
| `dash_id` | `(room_attempt_id, dash_sequence)` | DashModel increments per accepted dash; sequence resets on room restart |
| `event_id` | `(room_attempt_id, step_index, event_sequence)` | Clock resets step index on each attempt; event bus resets sequence each step and assigns in enqueue order |
| `transaction_id` | Opaque unique record ID | Ledger requests from `IIdGenerator` once for a new record and persists it; retries return the existing record ID |
| `reward_key` | Typed entitlement key, unique within profile | Initiator derives and reuses on retry; ledger enforces uniqueness durably |
| `operation_id` | Opaque unique ID | Initiator requests from `IIdGenerator` for an out-of-step operation and reuses on retry |
| `save_request_id` | Opaque unique ID | Save caller requests from `IIdGenerator` per logical save request and reuses on retry |

PR-013A, **Runs: minimal SimulationHost**, follows PR-012/013 and precedes PR-020:
it owns room RNG stream lifecycle and the FixedStepClock instance, feeds the clock and executes the ordered step, and implements
`IHitStopRequester`, `IEntityIdAllocator` and `ISimCommandSink`; it also includes the pause-state part of RunManager, with a pause flag behind a read-only Contracts view. Composition wires these to their consumers. Full RunManager remains in PR-048.

`IIdGenerator` is declared in Contracts, implemented by Infrastructure outside the
scanned assemblies, and injected by Composition into callers including Runs and Economy. Its opaque IDs are unique;
they are recorded inputs, never derived from simulation state or used to decide outcomes.
`IUtcClock` is declared in Contracts, implemented by Infrastructure and injected by
Composition; its UTC value is a recorded input for ledger timestamps only. Mission-day selection is deferred to its task (PR-080). Foundation implements no Contracts interface.

Typed ID value types are defined in `Sandspire.Foundation` (PR-010); tuple components are encoded without
ambiguity. Compare numeric components numerically and string components ordinally.
IDs are not reused for pooled objects. Effects and marks on a target belong to that
target's state owner; Skills owns player skill levels and all skill runtime state, including timed buffs and skill-created area effects.
Reward keys identify entitlements independently of transaction IDs, are unique and
are reused on retry or room restart. `room_index` is 1-based; first-clear keys use
`first:<tower_id>`. Encoding details are deferred to PR-063; GDD §13.5 shows the
example `run123:T01:R05:complete`, which is not prescribed here as a format.

For shield knockback Combat requests player displacement from PlayerMotor through
Contracts; the motor collision-checks the path and prevents a pit fall. For S03 Skills
requests displacement from the enemy owner through Contracts; boss immunity applies.
A pit applies damage through Combat before Rooms requests a safe-point return if the
player survives. Re-center is a recorded command enqueued through `ISimCommandSink` and applied at the next input boundary; it requests the same return through Rooms. Owners alone mutate
positions, and the return uses the motor's last collision-validated safe point.

**Resume (GDD §§5.3, 13.4):** Runs owns resume decisions and requests an
atomic durable room-entry save before play. In normal play, closure between rooms resumes at the
next room; closure during combat or a boss encounter, then return, restarts the current room from its saved entry state, as does app backgrounding during combat or a boss encounter. The entry state includes all GDD §13.4 fields, plus barrier, persistent skill runtime state including cross-room counters, and score read through `IScoreView`; PR-067 defines their encoding. The Daily attempt id is `run_id`; details are deferred to PR-113. Manual pause is separate and retains the current state. Skill selection restores the same three saved cards; a fork
restores the same choice or the committed path. An ended run remains ended. Rewarded
revive is deferred to a later ADR (GDD §13.1.1). For the ranked Daily Challenge, backgrounding automatically pauses and resumes at the exact same moment without restarting the room. This is an approved override of GDD §§5.3 and 13.4 for ranked Daily only (Khalid approved 2026-11-26). Closing or killing the app, whether by the player or OS, ends the ranked attempt. On relaunch with an open Daily attempt, PR-113 ends it with the score from the last durable save; score earned after that save is lost.

Combat reports death synchronously to Runs through Contracts in the step where it
occurs. Runs publishes `RunEnded` with `run_id` in the same step as `PlayerDied`; both flush during that step. Immediately after that step Runs hands the death record to Infrastructure
outside simulation and waits for durable acknowledgement before another step or an
end-of-run screen; UI must not open that screen from `RunEnded`. After acknowledgement RunManager exposes a read-only end-screen-ready state through Contracts for UI. Disk I/O never blocks inside the step. Save failure is shown visibly and retried; PR-048 and PR-067 own the mechanics. Once acknowledged,
closing the app cannot undo death. An abrupt closure before acknowledgement remains
a durability gap: PR-048 and PR-067 must specify and verify recovery that meets GDD
§13.4, including this window, before claiming that guarantee. Infrastructure owns
durable storage. PR-063 specifies
ledger and clear-commit recovery; all commits remain atomic and retries idempotent.

Economy owns balances and ledger decisions; Infrastructure owns durable bytes.
The Contracts commit boundary makes balance changes and ledger records atomic. A purchased
entitlement (upgrade, equipment or cosmetic unlock) commits durably with the debit and
ledger record in one transaction, or is derived on load from the committed ledger record;
PR-063 specifies the mechanics. Only committed rewards are exposed or shown, and retries
with the same key cannot grant twice. Eligibility and nonnegative balances remain invariants (GDD §§13.2, 13.5).
Save and economy tasks specify storage mechanics, failure handling and recovery.

## 3. Content contract

- JSON is the source of truth; ScriptableObjects/catalogs are generated derivatives, never mutable run state. Under `Assets/_Sandspire/Content/Data/`, use
  `Towers/`, `Enemies/`, `Skills/`, `Bosses/`, `Rooms/`, `Balance/`, `Economy/`; add other content-type directories when needed. Each definition file is named
  `<ID>_<snake_case>.json`, e.g. `E01_sword_qarin.json`. Each definition stores its `content_id` in the `"id"` property, required by its schema. Balance/manifest files are named for their data, not given invented content IDs.
- IDs are unique and stable: T01–T10, E01–E28, M01–M10, B01–B10, L/F/I/D/S01–08, SYN01–12, W01–W06, ARM00–ARM03, C01–C06, A01–A36.
  Room template IDs follow GDD §6.6, from `T01-01` through `T10-12`; §13.3 is a save example, not a format definition.
  References use IDs, never localized names; content text uses localization keys.
- Place one JSON Schema per data type in `Assets/_Sandspire/Content/Schemas/`. Reject unknown properties (`additionalProperties: false`), invalid types, ranges,
  IDs and required fields. CI validates all JSON with the approved pinned validator, then checks uniqueness, references and room reachability/solvability. Schemas and
  semantic checks evolve with the content types; no runtime schema validation.
- Editor `ContentCatalogGenerator` validates then sorts by ID and emits deterministic catalog and behavior manifests under `Assets/_Sandspire/Generated/`. Preserve
  GUIDs, stable ordering and bytes; omit timestamps and random values. Two consecutive generations from identical inputs must produce zero Git diff. Do not hand-edit output;
  runtime discovery via reflection, `Type.GetType` or `Activator.CreateInstance` is forbidden. CI checks validation and regeneration drift when generators exist.
- `content-manifest.json` records file fingerprints and five independent versions: `schema_version` (JSON shape), `content_version` (definitions), `balance_version`
  (tuning), `generator_version` (generator behavior), `save_schema_version` (save format). Record relevant versions with saves and traces; never silently reinterpret
  old data with a new version.
- Version migrations are explicit and one-way; unsupported versions fail visibly, and the original is retained until migration commits (GDD §13.2). Migration tasks
  define their fixtures and tests.

## 4. Events

Event interfaces, payloads and the Unity-free TypedEventBus live in Sandspire.Contracts; the bus is the PR-013 exception to Architecture §2. Composition creates
one app-lifetime instance and passes it to Runs and out-of-run systems including
Economy and Infrastructure. Calls requiring a result or changing combat state are
direct calls through Contracts interfaces wired by Composition. Typed events only
notify facts already committed; they are `readonly struct`, synchronous at the ordered
flush, allocation-free and reflection-free. The composition root wires an explicit
listener order and subscriptions end with their scope. At most 5 listeners per sim
event and 30 sim event types; listeners cannot synchronously republish. A listener
requests later work through an explicit command, never mutates combat during dispatch.
Within a step flush in enqueue order; each event's consumers run in the table order,
omitting absent consumers. Save completion is an infrastructure notification outside
simulation; it cannot change a completed simulation step. Publishers enqueue out-of-step events on
the main thread; Infrastructure marshals async completions to the main thread (details PR-013). At
the start of every Tick, SimulationHost drains all queued out-of-step events on the main thread
after their operations complete, including RewardGranted, SaveCompleted and shop/menu events. This
runs with no active run, during pause and during the durable-save wait; dispatch never interrupts a
step. The combat partition carries DashStarted, HitResolved, EnemyKilled, training hit and kill
notifications, PlayerDamaged and PlayerDied. The room partition carries RoomCleared, RunEnded,
RewardGranted and SaveCompleted, including out-of-step events. Payload fields are values copied at
publish time, not references to mutable or pooled entities.

| Event | Single publisher | Consumers in order | Payload fields | Raised when |
| --- | --- | --- | --- | --- |
| DashStarted | Movement / DashModel | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, dash_id, player entity_id | Accepted dash starts and charge decision commits |
| TrainingHitConfirmed | Gameplay.Unity / training step participant | Presentation | event_id, room_attempt_id, dash_id, target entity_id, applied damage | Once per target and dash after confirmed hit and its consequences, including a killing hit |
| TrainingTargetKilled | Gameplay.Unity / training step participant | Presentation | event_id, room_attempt_id, dash_id, target entity_id | Once when death and its consequences commit, after the confirmed hit notification is enqueued |
| HitResolved | Combat / CombatResolver | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, dash_id if present, target entity_id, applied damage | A valid hit has been applied |
| EnemyKilled | Combat / CombatResolver | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, dash_id if present, enemy entity_id, enemy content_id | Death and kill consequences commit, including E, M and B content IDs (enemies, mini-bosses and bosses) |
| PlayerDamaged | Combat / CombatResolver | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, player entity_id, source type (always set), source content_id if present, source entity_id if present, applied damage, remaining health | Damage is applied after defenses |
| PlayerDied | Combat / CombatResolver | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, player entity_id, source type (always set), source content_id if present, source entity_id if present | Player death commits |
| RoomCleared | Rooms / RoomManager | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id, room_instance_id | Objective completes, after combat/hazards |
| RewardGranted | Economy / RewardLedger | Presentation, UI, Infrastructure / LocalAnalyticsService | operation_id, transaction_id, reward_key, reward and amount | A new entitlement is committed once; retry emits no new grant |
| RunEnded | Runs / RunManager | Presentation, UI, Infrastructure / LocalAnalyticsService | event_id for in-step ending or operation_id for out-of-step ending, run_id, outcome | Run completes, fails, or withdrawal is confirmed |
| SaveCompleted | Infrastructure / SaveRepository | UI, Infrastructure / LocalAnalyticsService | save_request_id | Durable save succeeds |

The temporary training participant publishes copied target snapshots and notifications after direct resolution;
CombatResolver replaces it in P1. Composition registers movement then training for steps, and movement,
aim-slowing policy then training for reset (PR-023C). Each reset restores targets, colliders and hit registry
under the new attempt ID. Presentation listens to DashStarted and TrainingHitConfirmed and calls
`IHapticsService`; a killing hit follows the same hit notification path for one pulse, not a second kill pulse.
Pulse durations and implementation are in PR-024D; PR-027E resolves the GDD §§4.8/12.8 conflict with Khalid.

Room, run and economy transitions that affect gameplay are direct orchestration calls;
notifications are not the mechanism for objective progress, charge restoration or
persistence. Grant requests arising in a step are handed off after the step; Economy
commits outside simulation and publishes RewardGranted with an operation_id only after
durable success. Failure returns to the caller as a typed result outside the step.

## Owner decisions (approved 2026-11-26)

1. تُستعاد شحنة القتل باستدعاء مباشر من القتال حسب Architecture §4 بدل حدث GDD §14.4.
2. يُعتمد تنظيم الميزات والتبعيات في Architecture §§2–3 عند اختلافه مع رسم GDD §§14.3–14.4.
3. تُعتمد حدود الملفات وسياسة الاختبارات في Architecture §§1 و10.1 عند اختلافها مع GDD §§14.9 و14.12.
4. يُعتمد توقف الضربة لضربات السيف المباشرة بما فيها القاضية، وهزيمة الزعيم مهما كان مصدر الضرر بمدة 100 ms، دون سائر الحرق والضرر غير المباشر والأخطار وضرر اللاعب، مع قواعد التداخل ورصيد الإبطاء وأولوية الموت المذكورة أعلاه.
5. تُعتمد صيغة قوالب الغرف في GDD §6.6 مثل `T01-01`، وتُحدّث قائمة AGENTS.md وفحص CI وفقها.
6. يُضاف فحص الحتمية المذكور أعلاه إلى PR-005A، بما يشمل Content ومحولات Gameplay.Unity المتصلة بالمحاكاة، مع مراجعة ما لا يمكن فحصه آليًا؛ الفحص لم يُنفذ بعد.
7. يُضاف PR-013A الصغير من P0 بعنوان Runs: minimal SimulationHost بعد PR-012 وPR-013 وقبل PR-020، لامتلاك الساعة وتيارات العشوائية وتنفيذ IHitStopRequester وIEntityIdAllocator وترتيب الخطوة وتغذية الساعة وواجهة أوامر المحاكاة وجزء حالة الإيقاف من RunManager، ويُستكمل RunManager في PR-048.
8. يملك PR-011 (Foundation utilities) تنفيذ `Sandspire.Foundation.Ordered.CopyKeys`.
