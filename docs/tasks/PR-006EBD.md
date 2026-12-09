# PR-006EBD — Foundation / CI tooling

<!-- Controller spec SHA-256: e3bde4a5e41a78597dee7c2ab33d5ce880bc5bf03c469254eba9625b7c46cf92 -->
## Scope
Foundation phase, local fast checks, writer Terra 6.2. Extend PR-006EC’s renderer input contract under GDD §§14.4, 14.9 and 14.12 (citations inherited from the predecessor), Architecture §§1, 3, 9 and 10.1, the test-assembly reference ADR and dependency policy. Keep internal test references and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs` and external references in `FoundationLayout.cs`. Preserve live policies, packages and generated assets. PR-006EBDB owns the CLI and scratch writes, PR-006EBDA owns digest replacement and baseline emission, and PR-006EC owns live activation. Cloud CI, workflows, runner changes, gameplay, scenes and save formats are outside scope. Inspect only needed keys of large JSON files with jq or rg. Use the cited GDD sections as references without opening the GDD during implementation.
## Dependencies
- PR-006EBC supplies the pure renderer and its four tests.
## Allowed paths
- `tools/ci/regenerate_test_asmdefs.py`
- `tools/ci/regenerate_test_asmdefs_test.py`
## Allowed libraries
- PY — Python 3.12
## Acceptance
| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Read-only renderer input contract | Use one strict UTF-8 JSON reader for `Packages/manifest.json`, `Packages/packages-lock.json` and the pinned `tools/ci/generated_baseline.json`. Reject malformed or ambiguous input, duplicate keys and NaN, Infinity and -Infinity. Convert excessive nesting in each input to a validation error naming its file. In `package_availability(root)`, separate validation, reachability and mapping to reachable UTF, NUnit and Performance Testing targets. Validate package entries, known Unity lock sources, nonnegative integer depths excluding booleans and dependency objects with string values. Reject missing direct or reachable packages, orphans, inconsistent shortest-path depths and direct registry version mismatches. Accept direct built-in and transitive version differences. Validate the flat top-level files map with 64-hex strings and three required direct asmdef slots. Reject nested values, escaped required keys and an escaped files key. Return the three original complete quoted value spans as end-exclusive UTF-8 byte offsets. Preserve policy enforcement and prove repeatable literal Unity-format bytes and exact three-file inventory with empty availability. Require an empty base-to-candidate diff across all live generated outputs, companion bytes, GUIDs and fingerprints. | `test_rejects_inconsistent_package_inputs`, `test_rejects_invalid_base_manifest`, `test_rejects_invalid_policy`, `test_internal_edges_require_authorization_and_quota`, `test_utf_references_are_consumer_and_field_specific`, `test_renders_exact_bytes`, inventory diff and generated gate | Package resolution, pinned baseline span contract, Core/Editor/PlayMode render and live generated inventory |
## Tests
The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list). Run `python tools/ci/regenerate_test_asmdefs_test.py` and expect six passes without skips. Retain `test_rejects_invalid_policy`, `test_internal_edges_require_authorization_and_quota`, `test_utf_references_are_consumer_and_field_specific` and `test_renders_exact_bytes`. Add direct tests `test_rejects_inconsistent_package_inputs` and `test_rejects_invalid_base_manifest` covering strict JSON and excessive nesting in each file, version exceptions, invalid graph and entry shapes, invalid baseline slots and byte spans, with self-contained fixtures reusable for detached CLI tests. Architecture §10.1 covers silent failures and essential gameplay where applicable. Require human visual acceptance with screenshot or video for appearance or feel changes, which are outside this slice. Run `python tools/ci/check_generated.py` and expect pass with an empty full base-to-candidate inventory diff. Run `python tools/ci/run_all.py` and expect every check in its checks list to pass. Run `git diff --check` and expect no whitespace errors. Write code first in the checkout and test each increment. Report results, test counts, durations and per-file additions and deletions. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.
## Limits
`tools/ci/regenerate_test_asmdefs.py` ≤188 changed lines, `tools/ci/regenerate_test_asmdefs_test.py` ≤119, `docs/tasks/PR-006EBD.md` ≤20 authored source lines including blanks and Rollback, excluding only controller-added Evidence and binding material with their inserted separators. Count additions plus deletions against per-file caps and the 800-changed-line PR cap for code, tests and spec. Apply Architecture §1 to each new or modified function (40 lines, four parameters, nesting depth three, cyclomatic complexity 10 including each except handler and comprehension if, cognitive complexity 15). Use only Python 3.12 standard library. If allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` with the unmet need. Report `NEEDS_SLICING` only for a written and tested candidate that exceeds a measured cap. Retain it and report exact counts and the exceeded limit.
## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback
Revert the slice’s two Python files and task spec together. Rerun `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check` and require clean results and an empty live inventory diff.
