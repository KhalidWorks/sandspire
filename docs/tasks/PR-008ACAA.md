# PR-008ACAA — Foundation

<!-- Controller spec SHA-256: 062fa45d8f282738650e1510287c47a4d543238e07405b6a64d61079407d5094 -->

## Scope

Foundation track (`foundation`), plan gate `phase.contracts`, writer Sol 6.2. Apply GDD §§4.1–4.2, 4.7–4.9, 14.2, 14.4, 14.9 and 15.6–15.7, Architecture §§1, 3, 6, 9 and 10.1, and ADR-0001 and `docs/CONTRACTS.md` §§1–2 and 4 for timing, state ownership and event order. Record Khalid's Path 2 choice on 2026-12-19 at 03:25Z and expanded ordinary-check authorization at approximately 11:15Z in ADR-0006, citing the hosted Unity EditMode ADR and the one-time Lessons §13 exception.

Retire the three historical Built-in NUnit scripts and their three companions under the plan's exact retirement directives. Inventory each retired case in ADR-0006 by fixture, method and parameter variant where applicable. Identify `55c01c955362eec1a6fc6d98180367cda163a023` as the archive and record original locations of the fixtures, replay recipe, oracle, audit and capture tooling. Preserve those historical sources outside the six retirement paths, including the input JSON and companion.

Exclude changes to gameplay, balance, scenes, presentation assets, saves, migrations, packages, asmdefs, generated files, CI and workflows. Reuse the existing static runner in `tools/ci/run_all.py` (`checks` and analyzer stages) and the existing hosted EditMode workflow 436444862. Reference the retained symbols `BuiltInOracleInputs.Validate` in `Assets/Editor/BuiltInOracleInputs.cs`, `BuiltInTraceScenario.Preflight` in `Assets/Editor/BuiltInTraceScenario.cs` and `BuiltInTraceCapture.Capture` in `Assets/Editor/BuiltInTraceCapture.cs` for provenance. Implementation is Markdown and asset removal. Use standard Git inspection for inventory and diff validation. Unity built-in APIs and .NET BCL APIs require zero new calls for this scope.

## Dependencies

- PR-008ABC supplies the historical capture tooling and the completed trace fixture inventory.

## Allowed paths
- `docs/ADR/0006-foundation-movement-acceptance.md`
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs`
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta`
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs`
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs`
- `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta`

## Allowed libraries
- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Decision and archive | ADR-0006 records both authorizations, the archive commit and original source paths. | ADR-0006 and archive tree | Movement acceptance contract |
| Retirement | Exact six-path deletion with a 29-case inventory: 12 input, 6 observation, 11 trace, including the retired `Capture_RejectsMissingOrInvalidSha` case. | Candidate diff and ADR-0006 inventory reconciled to base and archive sources | Three fixture assets and three Unity companions |
| Preservation | Recipe, audit, oracle, capture tooling and every other active test and its discovery configuration are preserved. | Exact base-to-head diff, static assembly and GUID checks, and exact-head suite review | Historical sources, movement, DashModel and FoundationGateTests coverage |
| Hosted suite | Full active EditMode suite passes with zero failures and zero skips after qualification for the six deletions. | Workflow 436444862 aggregate receipt for exact head and base, bound to controller attempt and run | EditMode discovery and movement acceptance contract |
| Appearance and feel | pending human playtest | pending human playtest | Ascent appearance and movement feel on the post-chain Android APK |

## Tests

- Writer runs `python tools/ci/run_all.py` in the sandbox on the candidate and expects exit zero and `ALL: PASS`. Derive check counts from the runner's checks list and analyzer stages. Run `git diff --check <base> <head>`, `git diff --name-status --no-renames <base> <head>` and `git diff --numstat <base> <head>`. Expect no whitespace errors, exactly six implementation deletions plus the ADR addition, and the pinned task spec where included in the diff. Verify assembly references, generated files and surviving Unity metadata are identical to base.
- Run `git ls-tree -r --name-only 55c01c955362eec1a6fc6d98180367cda163a023` and inspect the three original fixture blobs with `git show <revision>:<path>` at archive and base. Expect the retained source paths in the archive and reconcile all 29 retired NUnit cases, including `Capture_RejectsMissingOrInvalidSha`. This name identifies an inventory entry only. Architecture §10.1 uses existing tests for silent failures and essential gameplay and requires human acceptance of appearance and feel. Add no fixtures, skips, filters or test rewrites.
- Controller owns GATE and Unity acceptance. Verify installed qualification for the entire exact head-to-base diff before dispatch and merge. Run ordinary hosted EditMode workflow 436444862 from protected main on the exact candidate. Require the aggregate passing count for the full active suite, zero failures and zero skips, and the independent bound seat receipt. Exact-head review of sources establishes membership, including movement, DashModel and FoundationGateTests. Hold the candidate if qualification or required evidence is missing. No sealed-reference comparison, preflight, replay or named hosted case receipt applies. Unity runs exclusively on the authorized hosted route.
- ADR-0006 records one owner phone check after the chain through PR-008C has merged, under `phase.foundation`. Compare the pre-extraction 0.2 APK and the SHA-stamped post-chain ARM64 APK on Khalid's phone. Record both APK identities and his single verdict on Ascent appearance and whether movement feels the same, covering swipe, dash, slide, landing and control recovery after hit-stop. Capture a screenshot or video for visual changes in the chain. Record the check as pending in this slot.
- Writer reports changed files, commands and actual outputs, counts, results, durations, additions and deletions, and remaining issues. Controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `docs/ADR/0006-foundation-movement-acceptance.md` | +80 -0 | budget 80
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs` | +0 -130 | budget 130
- `Assets/Tests/EditMode/BuiltInOracleInputTests.cs.meta` | +0 -2 | budget 2
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs` | +0 -150 | budget 150
- `Assets/Tests/EditMode/BuiltInOracleObservationTests.cs.meta` | +0 -2 | budget 2
- `Assets/Tests/EditMode/BuiltInTraceTests.cs` | +0 -334 | budget 334
- `Assets/Tests/EditMode/BuiltInTraceTests.cs.meta` | +0 -2 | budget 2

Plan estimates are 80 code and 620 test lines including metadata. Count additions and deletions against the 800-changed-line PR cap, including the verified controller-rendered task spec. The controller calculates the spec contribution and GATE verifies its pinned content. The spec is exempt from the separate 20-changed-line plan allowance. Stop for slicing if the total exceeds 800. Architecture §1 caps contract documents at 300 lines, C# tests at 400 per file and functions at 40 lines. This slot adds no code, package or generic tooling. Use only the installed Unity built-ins and BCL under the pinned Unity version if needed for existing checks.

Assembly and generated-output change quotas are zero. Under Architecture §3 and PR-006E, put internal test assembly references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. If an edge is required, report its source assembly, target, consuming row and proposed quota to the controller for plan coordination before changing the graph.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Controller reverts the retirement and ADR as one unit and coordinates with downstream movement slots. Restore all three fixtures and their companions byte-for-byte from the immediate pre-retirement base to recover original GUIDs and discovery. Verify the restored paths against that base with Git diff, then run `git diff --check` and `python tools/ci/run_all.py`. Expect clean checks and `ALL: PASS`. Any hosted verification of a rollback uses its own exact qualified head and base.
