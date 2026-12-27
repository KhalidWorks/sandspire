# PR-014AA — Content

<!-- Controller spec SHA-256: 54aaa0dd203bb738bf04dbf351e3c71041ef2b8ec2dc77f0178f0ebd7320c3af -->

- Phase: P0 foundation. Gate: `phase.foundation`.
- Plan row: مخططات Balance وEnemies وSkills بالحقول المطلوبة والحدود والمعرّفات. بعد PR-010B وPR-006DB
- Writer: Terra 6.2. Plan estimates: 700 implementation lines, 0 test lines.

## Scope

Author three standalone JSON Schema Draft 2020-12 contracts and their Unity metadata under `Assets/_Sandspire/Content/Schemas/`. Follow ADR-0001, `docs/CONTRACTS.md` §§2–3, Architecture §§5–6 and GDD §§14.2, 14.6. Use a declared dialect, stable distinct schema identifiers, and local references. Declare required fields, types, and applicable ranges explicitly. Close every object shape, including nested records and per-kind parameters, with `additionalProperties: false`. Use `localization_key` for localized content text and canonical IDs for references.

- **Balance** (GDD §§4.1–4.5, 4.7, 8.5). Specify required fields for dash distance and speed, walking speed and acceleration/deceleration, charges and recharge, gravity and fall speed, wall hold and slide, aim slow time and its budget, aim assist, hearts, hit-stop and invulnerability, hit geometry, chain windows and scoring tiers, and damage and skill caps. Describe units for numeric fields and distinguish integer counts from quantities. Use published hard bounds such as four charges, recharge of at least 0.8 s and six hearts. Preserve the initial tuning and comparison ranges as design references. Balance is named for its data and has no content `id`.
- **Enemies** (GDD §§2.2–2.4, 4.5). Require `id` in E01–E28, localization key, faction, first tower reference in T01–T10, basic-sword hit count (integer 1–3), and typed behavior modules with closed parameter records. Represent attack telegraph timings, damage and applicable shield, weak-point, summon or revival parameters. Require telegraph data on attacking behaviors and constrain authored summon or revival limits to six or fewer where applicable. Room-wide enforcement belongs to runtime.
- **Skills** (GDD §§8.1–8.2, 8.5). Require `id` in L/F/I/D/S01–08, matching family, rarity, localization key, first tower reference in T01–T10, and ordered level data for levels 1–3. Define typed effect records for immediate and persistent effects, using effect-specific bounds and units. Express applicable authored caps from §8.5, including one active barrier, charge and recharge limits, ordinary-enemy freeze up to 0.8 s, and stack limits of three burn, three chill and two electricity. Runtime owns cumulative damage, application order and boss immunity.

Use Schema keywords such as `required`, `enum`, `const`, `pattern`, `minimum`, `maximum`, `minItems`, `maxItems`, `$defs` and local `$ref` for structural constraints. Reuse the canonical ID alternatives from `tools/ci/check_content_ids.py` (`PATTERNS`) as a read-only reference, narrowed to each field and checked for exact ASCII IDs. Reuse `tools/ci/run_all.py` and its `checks` list for the existing aggregate gate. For sandbox inspection use Python 3.12 `json.tool` or `json.load`, `pathlib.Path.open` and `re.fullmatch`. Reuse the repository metadata layout, with `Assets/_Sandspire/Content/Schemas.meta` as the existing folder identity. No Unity or .NET BCL APIs are needed by these declarative assets.

Excluded are content instances and tuning changes, synergy definitions, schemas assigned to PR-014AB, DTOs and loaders, validators and semantic indexing, generators and fingerprints, migrations, scenes, runtime behavior, packages, and cloud CI or workflows. PR-015A owns installing and running the pinned schema validator. PR-015B owns semantic reference and uniqueness checks. PR-017B owns initial Balance data.

## Dependencies

- PR-010B — Foundation identifier validity and deterministic ordering.
- PR-006DB — existing package reference analysis and dependency gate coverage.

## Allowed paths

- `Assets/_Sandspire/Content/Schemas/balance.schema.json`
- `Assets/_Sandspire/Content/Schemas/balance.schema.json.meta`
- `Assets/_Sandspire/Content/Schemas/enemy.schema.json`
- `Assets/_Sandspire/Content/Schemas/enemy.schema.json.meta`
- `Assets/_Sandspire/Content/Schemas/skill.schema.json`
- `Assets/_Sandspire/Content/Schemas/skill.schema.json.meta`

## Allowed libraries
- JSON — PY + jsonschema (ملفات بيانات JSON)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Closed schema contracts | All three parse, declare the same dialect, resolve local references and explicitly constrain required fields and unknown properties | Sandbox schema contract audit | Three JSON schema assets and Content contract §3 |
| Balance bounds | Required tuning groups declare units and numeric bounds, including charge, recharge and heart boundaries, and omit a content ID | Sandbox schema contract audit, Balance rows | Balance schema and PR-017B data contract |
| Enemy bounds and IDs | Accept E01 and E28 as ID boundaries. Reject E00, E29 and malformed IDs. Require typed behaviors and enforce hit-count, telegraph and applicable summon limits | Sandbox schema contract audit, Enemy rows | Enemy schema and enemy definition contract |
| Skill bounds and IDs | Accept levels 1–3 in order and the endpoints of each skill family. Reject cross-family IDs, 00 and 09 suffixes and out-of-range level or effect values | Sandbox schema contract audit, Skill rows | Skill schema and skill definition contract |
| Unity assets and scope | Each schema has one tracked companion with a unique GUID. The diff stays within the six reserved implementation paths and rendered spec | Sandbox diff and metadata audit, GATE pinned-content check | Six assets and metadata paths, no scene or save format changes |
| Existing checks | Aggregate Fast Checks exit zero and print `ALL: PASS` | `python tools/ci/run_all.py` output | Existing dependency and content gates |

## Tests

- From the candidate root, run `python -m json.tool <schema> > /dev/null` for each of the three exact schema paths above. Expect exit zero for each.
- Record a sandbox schema contract audit against the three parsed schemas. Inventory the declared dialect, local reference targets, required fields, closed records, numeric units and bounds. Check ID endpoints and invalid examples against the actual ID constraints using the standard library. For other rules trace a minimal valid shape plus missing required field, extra property and out-of-range examples to the exact rejecting keyword. Record the schema and keyword for each result. This audit is limited to the declared Sandspire contract. PR-015A supplies executable instance validation.
- Run `python tools/ci/run_all.py` and expect exit zero with `ALL: PASS`. Derive expected check counts from the runner's checks list and its explicit additional invocations.
- Run `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect a clean whitespace check and only the six implementation paths and the rendered spec in the candidate. Check all companion GUIDs for uniqueness across Assets and confirm the existing Schemas folder GUID is preserved.
- Architecture §10.1. Cover silent schema contract failures through the sandbox audit. There are zero new test files or test lines and no changed gameplay case in this slot. Require human visual acceptance of appearance and feel for the consuming changes that affect them, with a screenshot or video for visible changes. This schema-only slot has no appearance or feel change and requires no Android build or human playtest.
- The writer runs applicable sandbox checks and reports the changed paths, `+/-` totals, exact commands, actual results, test counts, durations and remaining issues. The controller verifies GATE and owns any required Unity acceptance, Evidence insertion, reviews, reviewed SHAs and merging.

## Limits

Use Python 3.12 standard-library APIs for parsing, inspection and file I/O before PR-015A. The approved jsonschema validator will use the exact version and hashes introduced by PR-015A in `requirements.txt`, through `Draft202012Validator.check_schema` and `Draft202012Validator.iter_errors`. No import, installation, lock modification or generic validator implementation belongs in this slot.

Architecture §1 limits for Balance and enemy/skill definition JSON are 300 and 200 lines respectively. Apply those ceilings to the corresponding schema files too, subject to the tighter quotas below. Contract documents have a 300-line ceiling. The 40-line function limit has no implementation function to govern here. Count additions plus deletions across code, tests and the task spec under the 2500-changed-line PR cap. The controller calculates the rendered spec contribution. GATE verifies the pinned spec content and exempts it from the separate 20-changed-line plan allowance. Coordinate any needed plan adjustment with the controller per Architecture §9.

- `Assets/_Sandspire/Content/Schemas/balance.schema.json` | +285 -0 | budget 285
- `Assets/_Sandspire/Content/Schemas/balance.schema.json.meta` | +5 -0 | budget 5
- `Assets/_Sandspire/Content/Schemas/enemy.schema.json` | +200 -0 | budget 200
- `Assets/_Sandspire/Content/Schemas/enemy.schema.json.meta` | +5 -0 | budget 5
- `Assets/_Sandspire/Content/Schemas/skill.schema.json` | +200 -0 | budget 200
- `Assets/_Sandspire/Content/Schemas/skill.schema.json.meta` | +5 -0 | budget 5

Zero migration, test and generated-output changes. Zero assembly reference edges and zero edge quota in this slot. Internal test assembly references and their quotas, including discovered edges, belong in `TestAssemblyReferenceAllowlist.cs` under the consuming row. External references belong in `FoundationLayout.cs`. A discovered edge requiring changes outside the reservation must go to the controller for plan coordination.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the six implementation paths to their base state as one change, removing the three newly added schema and metadata pairs together. Keep the existing Schemas folder and its GUID. Verify the rollback with `git diff --check`, an inventory of the affected paths against base and `python tools/ci/run_all.py` expecting `ALL: PASS`. Coordinate rollback with the controller if a downstream consumer already depends on these contracts.
