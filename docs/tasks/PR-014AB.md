# PR-014AB — Content

<!-- Controller spec SHA-256: 930201f6d7885893cc70bdd69873efa2572c01ceb17b13817ecf5973c2055145 -->

- Phase: P0 foundation. Gate: `phase.foundation`.
- Plan row: مخططات Rooms وTowers وBosses وEconomy وأنماط مراجعها. بعد PR-014AA
- Writer: Terra 6.2. Plan estimates: 450 implementation lines, 0 test lines.

## Scope

Define four standalone JSON Schema Draft 2020-12 contracts and their Unity metadata under `Assets/_Sandspire/Content/Schemas/`. Follow ADR-0001, Architecture §§3, 5–6, 9 and 10.1, `docs/CONTRACTS.md` §§2–3 and GDD §§14.2, 14.5–14.6. Use stable distinct schema `$id` values in the existing Sandspire namespace, local `$defs` and `$ref`, explicit required fields, types, units and applicable bounds. Close every object with `additionalProperties: false`. Require `id` on content definitions and use stable IDs for references and `localization_key` for localized text.

- **Rooms** (GDD §§5.1, 5.4–5.5, 6.6). Require a campaign template ID, tower reference, room role, difficulty budget, enemy pool and formation references, platform layout, hazard set, required capabilities, branch type, reward profile, mechanical challenge and validation version. Use the content contract's `id` for the template identity. Provide a text representation for platform layout for PR-038 to consume. Constrain applicable encounter formations to 2–4 and distinguish normal, safe and risky branches. Model enemy-free rooms without forcing enemy spawns. Campaign IDs span T01-01–T10-12. Diagnostic slice IDs and their schema belong to the later slice work.
- **Towers** (GDD §§3.4, 5.1, 5.4, 6.6). Require a tower ID, localization key, ordered campaign room references and separate mini-boss and final boss references. Represent the twelve campaign slots, with the mini-boss at 9 and final boss at 12 as downstream semantic rules. Provide typed branch data for the two forks after rooms 4 and 8. Constrain reference fields to their target ID families.
- **Bosses** (GDD §§7.1–7.4). Distinguish M01–M10 from B01–B10, require a tower reference and localization key, and describe bounded base-sword hit counts, weak-point exposure, ordered phase data and typed attack patterns with closed parameter records. Require three phases for final bosses and represent the published 70% and 35% transitions and timings as design references. Declare timing units and enforce the published 1.0-second exposure floor. Leave encounter-specific tuning and rule resolutions to their owning rows.
- **Economy** (GDD §§5.4, 9.1–9.4, 13.5). Define the per-tower reward balance shape with a typed tower reference, separate fields or closed records for ordinary rooms, mini-boss, final boss and first clear, and explicit safe/risky multipliers. Distinguish gold, XP and first-clear gems. Bound authored amounts as nonnegative integers and type multipliers as numbers with applicable design bounds. The descriptive balance asset uses a tower reference without a synthetic content `id`. Preserve the existing ownership of rounding, eligibility, balances and ledger operations.

Use Schema keywords `required`, `enum`, `const`, `pattern`, `minimum`, `maximum`, `minItems`, `maxItems` and conditional or tuple keywords where appropriate. Reuse PR-014AA's `Assets/_Sandspire/Content/Schemas/enemy.schema.json` and `balance.schema.json` conventions for dialect, schema IDs and local references, and the existing `balance.schema.json.meta` as the TextScriptImporter metadata model. Reuse `tools/ci/check_content_ids.py` (`PATTERNS`) as a read-only ID format reference. Narrow each pattern to its target and match exact ASCII IDs, including rejection of trailing newlines. Reuse `tools/ci/run_all.py` (`checks`) for aggregate verification and `tools/ci/check_generated.py` (`candidates`) to identify generated paths. For sandbox parsing and contract inspection use Python 3.12 `json.tool` or `json.load`, `pathlib.Path.open` with explicit UTF-8 and `re.fullmatch`. These declarative changes require no Unity built-in or .NET BCL APIs.

PR-015A owns executable schema validation. PR-015B owns semantic indexing, reference existence, ownership and uniqueness checks. Layout parsing, room reachability and playability, DTOs, loaders, content instances, balance changes, gameplay, migrations, generation, packages, scenes, save format changes and cloud CI or workflow edits are excluded.

## Dependencies

- PR-014AA — establishes the schema dialect, local-reference conventions and Unity metadata layout.

## Allowed paths

- `Assets/_Sandspire/Content/Schemas/room.schema.json`
- `Assets/_Sandspire/Content/Schemas/room.schema.json.meta`
- `Assets/_Sandspire/Content/Schemas/tower.schema.json`
- `Assets/_Sandspire/Content/Schemas/tower.schema.json.meta`
- `Assets/_Sandspire/Content/Schemas/boss.schema.json`
- `Assets/_Sandspire/Content/Schemas/boss.schema.json.meta`
- `Assets/_Sandspire/Content/Schemas/economy.schema.json`
- `Assets/_Sandspire/Content/Schemas/economy.schema.json.meta`

## Allowed libraries
- JSON — PY + jsonschema (ملفات بيانات JSON)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Schema structure | Four schemas parse, declare Draft 2020-12, have distinct IDs and resolvable local references, and explicitly constrain required fields, types, bounds and unknown keys | Sandbox contract audit, structure entries | Four schema assets and content contract §3 |
| Room references | Campaign ID boundaries and typed enemy references are enforced. Missing layouts, wrong ID families and invalid branch types are rejected by the declared constraints | Sandbox contract audit, Room entries | Room template and PR-038 parser input contracts |
| Tower references | Twelve ordered room slots and typed mini-boss and final boss references are defined. Wrong list lengths and swapped boss ID families are rejected by the declared constraints | Sandbox contract audit, Tower entries | Tower definition and campaign room ordering contract |
| Boss definitions | Boss families are distinguished and final bosses require three phases. Invalid phase counts, untyped patterns and exposure below the minimum are rejected by the declared constraints | Sandbox contract audit, Boss entries | Shared mini-boss and boss definition contract |
| Economy definitions | Tower reference and distinct reward categories are required. Negative awards, fractional currency amounts and incorrect reference families are rejected by the declared constraints | Sandbox contract audit, Economy entries | Tower reward balance data contract |
| Asset identity | Every schema has a tracked TextScriptImporter companion with a unique GUID. The existing Schemas folder GUID is preserved | Sandbox diff and metadata audit, GATE pinned-content check | Eight implementation paths and Schemas folder identity |
| Aggregate checks | Fast Checks and the analyzer complete with exit zero and `ALL: PASS` | `python tools/ci/run_all.py` output | Existing content, dependency and generated-output gates |

## Tests

- Run `python -m json.tool <schema> > /dev/null` for each exact schema path above. Expect exit zero for each.
- Record a sandbox contract audit covering every Acceptance entry for schema structure and domain constraints. Using parsed JSON, inventory the dialect, schema IDs, required and closed objects, local reference targets, numeric units and bounds. Check actual ID patterns with valid endpoints and wrong-family, out-of-range, Unicode-digit and trailing-newline examples. Trace minimal valid shapes and the missing-field, unknown-key and out-of-bounds examples to their exact schema paths and keywords. Record which keyword would reject each invalid example. PR-015A supplies executable instance validation.
- Run `python tools/ci/run_all.py` and expect exit zero with `ALL: PASS`. Derive expected check counts from the runner's `checks` list and its explicit additional invocations.
- Run `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect no whitespace errors and only the eight reserved implementation paths and controller-rendered task spec in the candidate. Check the new GUIDs for uniqueness across Assets and compare the folder GUID against base.
- Under Architecture §10.1, the audit covers silent content shape and reference failures with zero new test lines. Essential gameplay cases belong to the consuming gameplay rows. Require human visual acceptance of appearance and feel when consuming changes affect them, with screenshot or video evidence for visible changes. This schema-only delivery has no appearance or feel change and requires no human playtest or Android build.
- The writer runs applicable sandbox checks and reports changed paths, additions and deletions, exact commands, actual output, test counts, results, durations and remaining issues. The controller owns GATE verification, any required Unity acceptance, Evidence insertion, reviews, reviewed SHAs and merging.

## Limits

Use the Python 3.12 standard library and the explicit contract audit before PR-015A. The approved jsonschema APIs for subsequent CI use are `Draft202012Validator.check_schema` and `Draft202012Validator.iter_errors`, with the exact version and hashes established in `requirements.txt` by PR-015A. This slot adds no dependency, generic validator, CLI, serializer, source parser or file I/O implementation.

Apply Architecture §1 ceilings of 300 lines for the room schema, 200 each for the tower and boss schemas, 200 for the economy schema and 300 for a contract document, subject to the tighter quotas below. The 40-line function limit applies to implementation functions, of which this slot has zero. Count additions and deletions across implementation, tests and the verified controller-rendered task spec under the 2500-changed-line PR cap. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Coordinate implementation path reservations and quota adjustments with the controller under Architecture §9.

- `Assets/_Sandspire/Content/Schemas/room.schema.json` | +145 -0 | budget 145
- `Assets/_Sandspire/Content/Schemas/room.schema.json.meta` | +5 -0 | budget 5
- `Assets/_Sandspire/Content/Schemas/tower.schema.json` | +95 -0 | budget 95
- `Assets/_Sandspire/Content/Schemas/tower.schema.json.meta` | +5 -0 | budget 5
- `Assets/_Sandspire/Content/Schemas/boss.schema.json` | +110 -0 | budget 110
- `Assets/_Sandspire/Content/Schemas/boss.schema.json.meta` | +5 -0 | budget 5
- `Assets/_Sandspire/Content/Schemas/economy.schema.json` | +80 -0 | budget 80
- `Assets/_Sandspire/Content/Schemas/economy.schema.json.meta` | +5 -0 | budget 5

Zero migrations, tests, generated outputs or fingerprint changes. This schema-only row has zero assembly reference edges and zero edge quota. Record internal test assembly references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs` under the consuming row. Keep external references in `FoundationLayout.cs`. Coordinate any newly discovered edge outside the reservation with the controller, including the applicable dependency, generated outputs with preserved GUIDs and baseline refresh.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the eight implementation paths to their base state together by removing the four new schema and metadata pairs. Preserve the existing Schemas folder GUID. Verify the affected path inventory against base, run `git diff --check` and rerun `python tools/ci/run_all.py` expecting `ALL: PASS`. Coordinate rollback with the controller if downstream rows already consume these schemas.
