# PR-006EBC — Foundation / CI tooling

<!-- Controller spec SHA-256: b5822139126b5482ada8aa4c06acc515f51b51413b055485a679a4dd06e10775 -->

## Scope

Foundation phase, local fast-check gate, writer Terra 6.2. Implement the pure renderer contract for PR-006EC under GDD §§14.2, 14.4, 14.9 and 14.12, Architecture §§1, 3, 9 and 10.1, the accepted [test assembly reference ADR](../ADR/ADR-test-assembly-references.md), and the [dependency policy](../DEPENDENCIES.md). Expose `render_with_availability(root, available)` with an explicit set of available Unity Test Framework (UTF) targets, returning exactly three repository-relative asmdef paths paired with bytes in memory. Read candidate policy only. Keep internal test references and their line quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs`. Keep external references in `FoundationLayout.cs`. This slice reserves zero live policy or edge changes. Preserve packages and generated files. PR-006EBD owns package resolution and the controller CLI. PR-006EC owns live activation. Cloud CI, workflows, runner changes, gameplay, scenes, save formats and Android builds are outside scope.

## Dependencies

- PR-006EBBB supplies the preceding shared-policy validation and fixture matrix.

## Allowed paths

- `tools/ci/regenerate_test_asmdefs.py`
- `tools/ci/regenerate_test_asmdefs_test.py`

## Allowed libraries
- PY — Python 3.12

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
|---|---|---|---|
| Literal policy | `test_rejects_invalid_policy` verifies strict C# literal parsing of `Entries` and `ExternalReferences` and rejection of missing, unreadable, malformed, duplicate or ambiguous policy | `tools/ci/regenerate_test_asmdefs_test.py` | Candidate policy reader |
| Internal grants | `test_internal_edges_require_authorization_and_quota` verifies the five ADR edges with PR-006EAAA ownership, shared 35-line quota and PR-006EAA provenance. Exercise a valid extra grant and reject any mismatch in exact consumer, target, consuming row or quota | `tools/ci/regenerate_test_asmdefs_test.py` | Internal test dependency contract |
| UTF grants | `test_utf_references_are_consumer_and_field_specific` verifies exact consumer, field and target authorization and explicit availability. Core and Editor may reference both TestRunner assemblies, PlayMode only UnityEngine.TestRunner. NUnit belongs in precompiledReferences for all three. Apply the declared Performance Testing grants only when available in their authorized field | `tools/ci/regenerate_test_asmdefs_test.py` | External test dependency contract |
| Unity bytes | `test_renders_exact_bytes` checks repeatable PR-006EC Unity-format bytes against literal expectations for the Core, Editor and PlayMode asmdefs under `Assets/_Sandspire/Tests/`, with Editor-only Core and Editor and `UNITY_INCLUDE_TESTS` for PlayMode | `tools/ci/regenerate_test_asmdefs_test.py` | Three in-memory asmdef outputs |
| Live integrity | Require zero additions, modifications and deletions across the complete live generated inventory, with identical output and companion bytes, GUIDs and fingerprints | Base-to-candidate inventory diff and `check_generated.py` | Live generated assets, companions and `tools/ci/generated_baseline.json` |

## Tests

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

- Run `python tools/ci/regenerate_test_asmdefs_test.py` and expect all four cases to pass directly against the API with explicit availability and self-contained temporary candidate roots, without skips or environment gates. Implement `test_rejects_invalid_policy`, `test_internal_edges_require_authorization_and_quota`, `test_utf_references_are_consumer_and_field_specific` and `test_renders_exact_bytes` exactly as named. Architecture §10.1 calls for tests of silent policy and byte regressions and essential gameplay cases where applicable. Gameplay is outside this slice. Changes to appearance or feel require human visual acceptance with a screenshot or video. This slice has no visual change.
- Run `python tools/ci/check_generated.py` and expect pass. Diff the full generated inventory and fingerprint manifest from base to candidate and expect empty output. Run `python tools/ci/run_all.py` and expect every check in its checks list to pass. Run `git diff --check` and expect no whitespace errors.
- Write and test each increment in the checkout, then run and measure the full compact candidate. Report actual commands, test counts, results, durations, per-file additions plus deletions and any remaining issues. The controller inserts Evidence and owns review, reviewed SHAs and merging.

## Limits

`tools/ci/regenerate_test_asmdefs.py` ≤150 changed lines, `tools/ci/regenerate_test_asmdefs_test.py` ≤120 changed lines, `docs/tasks/PR-006EBC.md` plan allowance 20 changed lines. Count additions plus deletions under the 800-changed-line PR cap for code, tests and spec. Apply Architecture §1, including 40 lines and four parameters per function, nesting depth three and cyclomatic and cognitive complexity limits of 10 and 15. Use Python 3.12 standard library. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes` with the unmet need. Print `NEEDS_SLICING` only after writing, testing and measuring a compact candidate that still exceeds a limit. Keep it and report exact counts and the exceeded limit.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert this slice's two Python files and task spec as a unit to the pre-slice state. Rerun `python tools/ci/check_generated.py`, `python tools/ci/run_all.py` and `git diff --check`. Expect clean results and an empty generated inventory diff.
