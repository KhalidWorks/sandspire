# PR-014ZAC — Infrastructure / Save

<!-- Controller spec SHA-256: 2065436a4f1b84a8816ea6e6c8e491e966fad1f733a27e2a6bfe48aefbce0924 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `SaveSchemaWriteGuard.Evaluate` in `Sandspire.Infrastructure` as a pure pre-write decision for an existing save under GDD §§13.2–13.3 and the ownership and versioning contracts in `docs/CONTRACTS.md` (ADR-0001), with assembly and verification boundaries from Architecture §§3 and 9. Use only the supplied stored and writer save schema versions. GDD §13.2 starts saves at version 2. The guard compares supplied positive version numbers without pinning either input to the initial version or consulting revision, content or balance versions.

Accept two nullable version strings representing already-extracted values. Use .NET BCL `int.TryParse` with `NumberStyles.None` and `CultureInfo.InvariantCulture` for decimal Int32 conversion, then require positive values. Reject embedded and trailing NUL using `string.IndexOf('\0')` so the parser cannot silently accept a NUL-terminated input. Return a typed decision with four outcomes. Invalid input on either side takes precedence. Equal valid versions permit writing, an older stored version requires migration, and a newer stored version blocks writing. Only the matching outcome grants permission. Missing input is invalid for this existing-save check.

Expose `SaveSchemaWriteGuardPreview.Evaluate` as a thin in-memory Editor adapter that calls the guard once and exposes its decision as a string using BCL `Enum.ToString()`, following the existing boundary pattern in `Assets/_Sandspire/Editor/RoomRecordGapPreview.cs` (`RoomRecordGapPreview.Evaluate`). Reuse the existing `Sandspire.Editor` and `Sandspire.Tests.Editor` declarations in their respective `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, the Editor test edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`), and UTF wiring in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Use pinned UTF's `NUnit.Framework.TestCaseAttribute`, `Assert.That` and `Is.EqualTo`. The existing Unity built-in Editor and engine APIs are available through their current assemblies. The adapter needs only C# and BCL calls.

The save owner retains disk access, atomic commits, new-save handling, backup and recovery, migration execution, user-visible failure reporting and integration. Exclude save format changes, CLI and source parsing, serialization, generic schema validation, scene and UI changes, and cloud CI or workflow changes.

## Dependencies

- The PR-014ZAC plan row has no explicit predecessor IDs.
- Reuse existing foundation prerequisites from PR-006EC for Editor UTF wiring and PR-006EAAA for the existing internal Editor test edge, with PR-006EAA baseline attribution.

## Allowed paths

- `Assets/_Sandspire/Runtime/Infrastructure/Save/SaveSchemaWriteGuard.cs`
- `Assets/_Sandspire/Runtime/Infrastructure/Save/SaveSchemaWriteGuard.cs.meta`
- `Assets/_Sandspire/Editor/SaveSchemaWriteGuardPreview.cs`
- `Assets/_Sandspire/Editor/SaveSchemaWriteGuardPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SaveSchemaWriteGuardPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SaveSchemaWriteGuardPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Matching schema | `MatchingVersions_PermitWrite` expects `MayWrite` for equal valid versions. | `SaveSchemaWriteGuardPreviewTests.cs` EditMode results | Pre-write permission contract |
| Older stored schema | `OlderStoredVersion_RequiresMigration` expects `MigrationRequired`. | `SaveSchemaWriteGuardPreviewTests.cs` EditMode results | Save migration prerequisite |
| Newer stored schema | `NewerStoredVersion_BlocksWrite` expects `StoredSchemaNewer`. | `SaveSchemaWriteGuardPreviewTests.cs` EditMode results | Downgrade overwrite protection |
| Invalid input | `InvalidVersions_BlockWrite` expects `InvalidVersion` when either or both values are invalid, even when the raw values match. | `SaveSchemaWriteGuardPreviewTests.cs` EditMode results | Malformed save version and writer input contract |
| Assembly boundary | Preview delegates to the runtime guard and the fixture uses only the existing Editor edge. | GATE Compile and source diff | Infrastructure, Editor and Tests.Editor assembly contracts |
| Script metadata | Each new script has a matching standard two-line companion with a fresh unique GUID. | GATE Fast Checks and metadata inspection | Three script assets and their companions |

## Tests

- The writer runs applicable sandbox checks from the candidate root, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, no whitespace errors and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation, discovery and passing results for every named fixture case, and a passing EditMode suite with zero failures and skips on the candidate SHA.
- Implement the exact names in the table per Lessons item 15. Through the preview, use self-contained cases for `MatchingVersions_PermitWrite` including version 2 and Int32.MaxValue, `OlderStoredVersion_RequiresMigration` including 2 against 10, and `NewerStoredVersion_BlocksWrite` with the reverse ordering.
- In `InvalidVersions_BlockWrite`, exercise each argument independently with null, empty, whitespace, nonnumeric, fractional, zero, negative, NUL-terminated and overflowing values, plus a both-invalid case with equal raw inputs. Cover silent save policy failures under Architecture §10.1. Essential gameplay cases are inapplicable to this save check.
- Changes to appearance or feel require human visual acceptance backed by a screenshot or video. The in-memory adapter has no presentation, so visual acceptance is inapplicable here. Phone force-close and Android evidence belong to the save integration under GDD §13.2.
- Report changed files, commands and actual results, counts, durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Infrastructure/Save/SaveSchemaWriteGuard.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/Infrastructure/Save/SaveSchemaWriteGuard.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/SaveSchemaWriteGuardPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/SaveSchemaWriteGuardPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SaveSchemaWriteGuardPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SaveSchemaWriteGuardPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt`, built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`. Use the approved built-ins and existing references. Package and lock changes are excluded.

Use `fileFormatVersion: 2` followed by `guid: <fresh unique 32-character lowercase hexadecimal GUID>` for each companion. Preserve existing GUIDs. This slot has zero migrations and zero generated output changes.

Use the existing direct internal test edge `Sandspire.Tests.Editor → Sandspire.Editor` with a zero-line policy change quota and the existing production edge `Sandspire.Editor → Sandspire.Infrastructure`. Internal test edges and quotas belong in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `FoundationLayout.cs`. If a new direct test edge is discovered, stop before adding it and give the controller the source, target, consuming row, dependency and proposed quota for a revised reservation covering the allowlist, regenerated outputs and updated fingerprints together.

Architecture §1 caps pure C# and Editor tools at 350 lines each, Unity adapters at 250 if applicable, and C# tests at 400. Use at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. If the delivery exceeds the overall cap, stop for slicing.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent. No save data restoration is required for this pure check.
