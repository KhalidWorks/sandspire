# PR-014ZQ — Save / Docs

<!-- Controller spec SHA-256: a78b759428fb23fa60d1aadbb8c605130ca07070758786b787cfb38b53af2c2b -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimate 80 code lines and 0 test lines.

## Scope

Write a synthetic normal-run checkpoint recovery walkthrough for GDD §§5.3–5.4, 8.4 and 13.4. For each closure point, show the last durable record, expected destination on reopen and concrete values to compare. Use clearly labeled fictional values in Markdown. Cover a cleared room transition, a live encounter including the boss restart rule, pending skill choice, pending and committed fork choices, terminal death and confirmed abandonment.

Follow `docs/CONTRACTS.md` §1 for seeded room recovery and §2 for Runs ownership, durable room entry, terminal acknowledgement and the Economy and Infrastructure commit boundary. Use GDD §§13.2 and 13.5 for atomicity and reward idempotency. Between rooms, use the next room and the committed clear state. During an encounter, use the current room's entry snapshot. Explain the documented pre-acknowledgement death durability gap without claiming recovery for that window.

Approved implementation APIs are Unity built-ins and the .NET BCL within their existing runtime limits. Markdown requires no API calls or project code reuse. The walkthrough cites `docs/CONTRACTS.md` for the `IScoreView`, `RunEnded` and `RewardLedger` contracts. Verification reuses the existing `tools/ci/run_all.py` entry point. Exclude schema and serialization changes, save files, migrations, gameplay or balance changes, ranked Daily, rewarded revive, cloud saves, Unity assets and scenes, generated outputs, cloud CI and workflow changes.

## Dependencies

- The plan row declares no explicit predecessor. The walkthrough depends on the existing GDD and unified contracts. PR-048, PR-063 and PR-067 own the deferred save and ledger mechanics referenced by those contracts.

## Allowed paths

- `docs/fixtures/checkpoint-recovery-walkthrough.md`

## Allowed libraries
- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Between rooms | Reopen at the next room with the committed clear and reward state. A repeated reopen preserves the committed reward and balance without a second grant. | Walkthrough transition example and recorded reward comparison | Room transition and RewardLedger contracts |
| Encounter closure | Reopen at the start of the same room or boss encounter using durable entry values. Show how the entry state differs from the transient encounter state at closure. | Walkthrough encounter example | Room-entry recovery contract |
| Skill choice | Show the same three saved cards in the same order on reopen with their recorded skill IDs and offered levels. | Walkthrough pending offer example | Skill offer recovery contract |
| Fork | Restore the same unresolved options before commitment and the fixed route after commitment. Show recorded branch history in both cases. | Walkthrough fork examples | Branch choice recovery contract |
| Terminal run | Show death and confirmed abandonment as distinct outcomes. Once durable, each stays ended on reopen and the older entry checkpoint cannot be resumed. State the pre-acknowledgement death gap. | Walkthrough terminal examples | Run termination and durable acknowledgement contracts |
| Recorded values | Compare run ID, tower ID, room index, room template ID, room seed, entry health and charges, skill IDs and levels, equipment snapshot, branch choices, reward state and content version against the governing durable record. Include barrier, persistent skill state with cross-room counters, score and the run seed consistency rule where applicable. | Walkthrough recorded-state comparisons | ActiveRunSave and deterministic recovery contracts |
| Documentation scope | Label all sample data illustrative and keep the implementation diff to the walkthrough. | Walkthrough introduction and controller GATE path check | Documentation fixture |

## Tests

- The writer reviews each example against GDD §13.4 and the cited contracts. Expect the stated reopen target and compared values to agree, especially for repeated rewards, seed consistency, offer stability, route commitment and ended-run recovery. Under Architecture §10.1 these are silent-failure and essential gameplay cases for runtime tests when those mechanics are implemented. This documentation slice adds zero automated tests.
- Run `git diff --check` and `python tools/ci/run_all.py` in the writer sandbox. Expect clean whitespace and a successful aggregate check with `ALL: PASS`. Derive the expected number of checks from the runner's checks list.
- Require human visual acceptance with a screenshot or video for appearance or feel changes. This slice has no appearance or feel changes and needs no human playtest or Android build evidence.
- Report files, commands, actual output, test counts, results, duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns GATE verification, including Unity acceptance when required, reviews, reviewed SHAs and merging.

## Limits

- `docs/fixtures/checkpoint-recovery-walkthrough.md` | +80 -0 | budget 80

No migrations, tests, generated outputs or Unity metadata are needed. The empty library cell is sufficient. Use prose and Markdown tables. No CLI parser, serializer, schema validator, source parser or file I/O implementation is needed. Preserve existing dependency pins.

Internal test assembly references and their quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`. External references belong in `FoundationLayout.cs`. This slice needs zero reference changes and zero lines in either file.

Apply Architecture §1's 300-line contract document ceiling, with the tighter 80-line fixture budget above. The 40-line function limit is inapplicable to Markdown. The 400-changed-line PR cap counts additions and deletions across implementation, tests and the verified controller-rendered task spec. The controller calculates the task spec contribution. GATE verifies the pinned content and exempts the verified spec from the separate 20-changed-line plan allowance. Stop for slicing if delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the walkthrough addition and run `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace and all configured checks to pass with the walkthrough absent.
