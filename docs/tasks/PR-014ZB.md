# PR-014ZB — Localization / Editor

<!-- Controller spec SHA-256: 9cfb17ca9fec2136af4a4db37869bb1d270a84dab0267bd7c9744a3d5f37d506 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 test lines.

## Scope

Implement a read-only `LocaleKeyParityAudit` in `Sandspire.Editor` for caller-supplied Arabic and English UI string inventories. GDD §11.11 requires complete coverage in both locales. Follow the stable localization key convention in `docs/CONTRACTS.md` §3 (ADR-0001), the Editor assembly boundary in Architecture §3, and the verification and test policy in §§9–10.1.

Accept two in-memory sequences of key and translation pairs, with keys supplied as stable, nonempty strings. A sequence preserves duplicate entries. Compare keys exactly and case-sensitively, using ordinal comparison. Return one finding per issue kind, locale and exact key. Report a missing key against the locale where it is absent, a duplicate against the locale where it repeats, and a blank translation against the locale containing a null, empty or whitespace-only value. A blank entry still counts as present. Check every entry for blank values, including duplicates. Report independent issues together and order findings consistently by locale, issue kind and ordinal key. Accept empty inventories and leave both inputs untouched.

Use the Unity Editor's .NET BCL `IEnumerable<T>`, `KeyValuePair<TKey,TValue>`, `HashSet<T>.Add` and `Contains`, `List<T>` and its `Sort`, `StringComparer.Ordinal` and `string.IsNullOrWhiteSpace`. Use UTF's `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That` and constraints. Reuse the assembly declarations in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor`) and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`), the direct Editor edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`), and UTF wiring in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Unity built-ins provide asset import, Editor compilation and EditMode execution. The audit uses pure C# and the BCL.

Exclude CLI parsing, serialization, schema and source parsing, file I/O, asset discovery, String Table integration and package changes, translation edits and fallback, RTL shaping, digit audits, UI and gameplay changes, scenes, save formats, migrations, generated outputs, cloud CI and workflows.

## Dependencies

- Plan dependencies — none (`—` in the PR-014ZB row). The base revision supplies both Editor assemblies, the direct test edge and UTF wiring.

## Allowed paths

- `Assets/_Sandspire/Editor/LocaleKeyParityAudit.cs`
- `Assets/_Sandspire/Editor/LocaleKeyParityAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/LocaleKeyParityAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/LocaleKeyParityAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Identical coverage | `IdenticalCoverage_ReturnsNoFindings` verifies equal keys with distinct valid translations and different entry order, and two empty inventories. | `LocaleKeyParityAuditTests.cs` EditMode XML | Audit input and coverage contract |
| Missing keys | `MissingKeys_ReportAbsentLocale` verifies exact keys and absent locales in both directions, including case-distinct keys and an empty inventory. | `LocaleKeyParityAuditTests.cs` EditMode XML | GDD §11.11 locale coverage |
| Duplicate keys | `DuplicateKeys_ReportEachAffectedLocale` verifies one duplicate finding per key and affected locale and permits a single shared key across locales. | `LocaleKeyParityAuditTests.cs` EditMode XML | Inventory uniqueness contract |
| Blank translations | `BlankTranslations_ReportPresentKeys` verifies null, empty and whitespace-only values in either locale, including a blank duplicate, with no missing finding for a present key. | `LocaleKeyParityAuditTests.cs` EditMode XML | Translation completeness contract |
| Read-only reporting | `Audit_PreservesInputsAndFindingOrder` verifies unmodified inputs and the same ordered findings when entries are reordered. | `LocaleKeyParityAuditTests.cs` EditMode XML | Audit input and diagnostic order contracts |
| Editor import | Both scripts compile in the existing Editor assemblies and have two-line companions with distinct fresh GUIDs. | GATE Compile and candidate metadata inspection | Two new Editor scripts and their Unity metadata |

## Tests

- Implement `IdenticalCoverage_ReturnsNoFindings`, `MissingKeys_ReportAbsentLocale`, `DuplicateKeys_ReportEachAffectedLocale`, `BlankTranslations_ReportPresentKeys` and `Audit_PreservesInputsAndFindingOrder` under those exact names per LESSONS item 15. Use self-contained EditMode fixtures and assert the exact findings for each case. Cover silent inventory failures per Architecture §10.1. Gameplay and Android evidence are inapplicable to the in-memory Editor audit.
- Writer sandbox checks include `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, a clean whitespace check and `ALL: PASS`. Derive expected check counts from the checks list. If an authorized scope revision changes that list, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally and expect both to pass.
- Controller GATE verifies the pinned spec and owns Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. On the authorized runner, use `pwsh -File tools/build/build.ps1 -Mode Tests -UnityPath <editor> -ProjectPath <candidate> -OutputDir <external-output> -Sha <candidate-sha>`. Expect compilation and fresh passing candidate EditMode XML with all named tests discovered and zero skips.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. Visual acceptance is inapplicable to this Editor-only scope.
- Report files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/LocaleKeyParityAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/LocaleKeyParityAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/LocaleKeyParityAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/LocaleKeyParityAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) and its built-ins with the existing assembly wiring and pinned built-in `com.unity.test-framework@1.8.0` and `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json`. Use approved built-ins for generic operations. Supply each companion directly with two lines, `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations and generated output changes.

Internal test assembly references and quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`. External references belong in `FoundationLayout.cs`. Reuse `Sandspire.Tests.Editor` → `Sandspire.Editor`, attributed to PR-006EAAA with a 35-line quota. This slot budgets zero new edges and zero policy-edit lines. If a new edge is discovered, give the controller its source, target, consuming row, dependency and proposed quota before any out-of-slot edit. An authorized reservation revision must cover the allowlist, regenerated outputs and companions, preserved GUIDs and refreshed fingerprints in the same PR.

Architecture §1 caps Editor code at 350 lines per file and C# tests at 400. Use at most 40 lines and four parameters per function, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered `docs/tasks/PR-014ZB.md`. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report “needs slicing” if the overall cap would be exceeded.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert both new scripts with their companions. For a full delivery rollback, the controller restores the spec to the base inventory. Rerun `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. Controller GATE reruns EditMode and expects the base suite to pass with the reverted fixture absent.
