# PR-014ZD — VFX / Editor

<!-- Controller spec SHA-256: c59dc93a8e8d12b6fb64af0b3005acf08e0f24b1f1a9143187cde4f6b84e38fe -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement a read-only Editor audit of supplied incoming-attack, active-attack and safe-zone cue records under GDD §12.6. Accept typed in-memory records carrying tower ID, cue state and shape ID. Report null, empty and whitespace-only shape IDs for each affected record with its zero-based input index, tower and state. Report one ambiguity per tower and nonblank shape ID used by multiple distinct audited states, identifying the tower, shape and conflicting states. Compare identifiers ordinally. Same-state repetitions and cross-tower reuse are valid. Exclude missing IDs from ambiguity grouping. Keep findings deterministic for a given input.

Follow GDD §14.2 and `docs/CONTRACTS.md` ownership of hazard state by Rooms and damage resolution by Combat. The new contract covers only Editor record diagnostics. Exclude color and contrast checks, other cue states, asset discovery, rendering, runtime wiring, gameplay or timing changes, saves, migrations, generated outputs and cloud CI or workflow changes.

Use .NET BCL `string.IsNullOrWhiteSpace`, `StringComparer.Ordinal`, `IReadOnlyList<T>`, `List<T>` and `System.Linq.Enumerable.GroupBy` for presence, ordered collections and grouping. Use the pinned UTF's `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That` and NUnit constraints. Reuse `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`), the existing Editor edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and UTF wiring in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Unity's built-in Editor and engine APIs are available through the existing assemblies. This typed audit requires no Unity API calls, CLI parsing, serialization, schema or source parsing, or file I/O.

## Dependencies

- The PR-014ZD plan row declares no explicit predecessor. Reuse the existing Editor test infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/HazardCueShapeAudit.cs`
- `Assets/_Sandspire/Editor/HazardCueShapeAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/HazardCueShapeAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/HazardCueShapeAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Tower isolation | `SharedShapeAcrossTowers_ReportsNoAmbiguity` verifies reuse across states in separate towers and repeated use in one state within a tower. | `HazardCueShapeAuditTests.cs` EditMode results | Tower and state grouping contract |
| Ambiguous shape | `SharedShapeAcrossStatesWithinTower_ReportsAmbiguity` verifies each pair of audited states and checks the tower, shape and states in a single finding despite repeated records. | `HazardCueShapeAuditTests.cs` EditMode results | Ambiguity findings contract |
| Missing shape | `MissingShape_ReportsAffectedRecord` verifies null, empty and whitespace-only IDs across the audited states, precise record attribution and exclusion from ambiguity grouping. | `HazardCueShapeAuditTests.cs` EditMode results | Missing-shape findings contract |
| Editor assembly and metadata | Compile both scripts in their existing Editor assemblies and verify two-line companions with distinct fresh GUIDs. | GATE Compile and metadata inspection | New Editor scripts and metadata, existing assembly contract |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, clean whitespace and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and a passing EditMode suite with fresh results for the candidate SHA.
- Implement `SharedShapeAcrossTowers_ReportsNoAmbiguity`, `SharedShapeAcrossStatesWithinTower_ReportsAmbiguity` and `MissingShape_ReportsAffectedRecord` with those exact names per Lessons item 15. Use self-contained fixtures and run all cases without skips. Cover silent diagnostic failures per Architecture §10.1. Gameplay cases are inapplicable to this Editor audit.
- Require human visual acceptance for appearance and feel when rendered cues change, with a screenshot or video. Visual acceptance and Android build evidence are inapplicable to this record-only audit.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/HazardCueShapeAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/HazardCueShapeAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/HazardCueShapeAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/HazardCueShapeAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`, through existing references. Package and lock edits are excluded. Use standard two-line companions containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZD consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota. If a new edge is discovered, pause the affected work and give the controller the source, target, consuming row, dependency and proposed quota for a revised reservation covering the allowlist, regenerated outputs and fingerprints together.

Architecture §1 caps Editor logic at 350 lines per file and C# tests at 400. Keep methods to 40 lines and four parameters, files to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two new scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
