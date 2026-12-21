# Normal-run checkpoint recovery walkthrough

All IDs, amounts, seeds and values below are fictional illustrations, not a save format or balance proposal.
Each closure is an independent example. Compare the reopened state with its last durable record, not with
transient actions after it. See [GDD §§5.3–5.4, 8.4, 13.2, 13.4–13.5](../GDD-v2.0.md) and
[Contracts §§1–2](../CONTRACTS.md). Mechanics and encoding remain with PR-048, PR-063 and PR-067.

## Common durable entry record

Unless overridden below, the governing entry record is: run `run123`, tower `T01`, room index `5`,
template `T01-05`, run seed `12345`, room seed `246810` (illustrative derived value), content version `v1`;
health at entry `3`, charges at entry `2`, barrier `1`; skills `L01` level `1` and `F01` level `2`;
equipment snapshot `W01`, `ARM01`; branch history `[room 4: oasis]`; committed reward state
`run123:T01:R04:complete`, gold `20`, balance `120`; persistent skill state: cross-room counter `2`;
score at entry `500`. The score is read via `IScoreView` ([Contracts §2](../CONTRACTS.md)).
Compare every listed value to the governing record on reopen, including unchanged values in each example.
The seed numbers are placeholders: the actual recorded room seed must match the derivation from run seed
and room index. On mismatch report the error and do not silently continue; derive the room streams from
the validated saved room seed. Restart begins at entry without replaying mid-room draws or actions.

## Cleared room and next entry

The last durable transition has room 5 cleared and its reward committed, followed by the durable room 6
entry before play. That entry retains the common values except index `6`, template `T01-06`, illustrative
room seed `135790`, entry health `2`, charges `3`, barrier `0`, cross-room counter `3`, and score `650`.
Its reward state also contains `run123:T01:R05:complete`, gold `20`, committed; balance is `140`.
Close between rooms: reopen at room 6 with that entry and the committed room 5 clear. Compare all common
fields with these overrides. Close and reopen again: both reward records remain committed and balance stays
`140`; retrying the room 5 key returns its prior result, with no second grant. Economy owns the balance
and `RewardLedger` decision; Infrastructure owns durable bytes. The balance and ledger record commit
atomically, only committed rewards are shown, and clear-commit recovery is specified by PR-063
([Contracts §2](../CONTRACTS.md)). A closure before commit cannot expose a partial reward.

## Encounter and boss

Close during room 5 combat after transient health falls to `1`, charges to `0`, barrier to `0`, score rises
to `540`, and the cross-room counter reaches `3`. The last durable record is the common room 5 entry.
Reopen at the start of room 5: compare health `3`, charges `2`, barrier `1`, score `500`, counter `2`,
and every other common field; enemies and encounter actions restart rather than retaining transient state.
For a separate boss example, the durable entry overrides index to `10`, template to `T01-10`, and room seed
to illustrative `97531`. Close mid-boss with health `1` and charges `0`: reopen at the beginning of that
same boss encounter with entry health `3`, charges `2`, barrier `1`, score `500`, counter `2`, and all
other common values. Validate its seed against run seed `12345` and index `10` as above.

## Pending skill choice

The last durable record is the common entry plus a pending offer in order: `I01` level `1`, `F01` level `3`,
`D01` level `1`. Close at the selection screen; reopen at that choice with exactly those three cards in
that order and at those offered levels, without a redraw. Owned skills remain `L01` level `1` and `F01`
level `2` until a choice is committed. Compare the entire common record and the saved offer.

## Fork before and after commitment

In these independent room 4 examples, the durable record uses index `4`, template `T01-04`, illustrative
room seed `86420`, and branch history `[]`; all other common values apply. At the pending fork, the last
durable record also saves ordered options `[oasis, shards]`. Close and reopen at the unresolved fork with
those same options and empty history; compare the full record, including the seed consistency rule.
After choosing shards, the last durable record instead has history `[room 4: shards]` and committed route
`shards`. Close and reopen on that fixed route, not an unresolved choice; compare the same entry values,
committed route and history. The subsequent room entry is saved durably before its play begins.

## Terminal outcomes

For death, the last durable record after acknowledgement ends `run123` with outcome `death`; the older
common entry remains historical and cannot be resumed. Reopen to the ended run, retaining its recorded
identity and outcome and committed rewards (balance `120`); a new attempt starts at the tower beginning.
Combat reports death in the simulation step; Runs publishes `RunEnded` with `run_id` in that step and
hands the death record to Infrastructure after it. Runs waits for durable acknowledgement before another
step or the end screen; a failed save is visibly retried. Abrupt closure before acknowledgement is a
known durability gap: no recovery guarantee is claimed for that window ([Contracts §2](../CONTRACTS.md)).

For confirmed abandonment, the last durable record ends `run123` with outcome `abandoned`. Reopen to the
ended run, not the older common room entry; compare run identity, distinct outcome and committed rewards
(balance `120`). An unconfirmed withdrawal is not this terminal outcome. `RunEnded` describes the ending;
it alone is not proof of durable acknowledgement. Neither terminal example grants a reward twice.
