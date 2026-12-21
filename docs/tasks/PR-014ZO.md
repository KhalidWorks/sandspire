# PR-014ZO — Rooms / Editor

<!-- Controller spec SHA-256: ff486964b11dd3d1c9edc1e8cae4a646712bb63f0c7804cc126edb4ff986b8ad -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `RoomFormationPlaytestMatrix` as a pure C# Editor entry point that returns an in-memory checklist from supplied template records. Each record contains its tower ID, room-template ID and authored formation ID list. Emit one row per authored template-formation pair, carrying all three IDs. For each template with an empty formation list, emit one explicit uncovered row carrying the tower and template IDs and an absent formation ID. Here, uncovered means no supplied formation. A formation ID reused by distinct templates produces a row for each template. Sort by tower, template and formation IDs in ascending ordinal order, with absent formation IDs first. Preserve caller inputs.

GDD §5.5 defines authored templates and formations and requires mobile playtesting before template approval. Use stable authored IDs under GDD §6.6 and `docs/CONTRACTS.md` §§2–3. The checklist describes supplied authoring coverage. Exclude room selection and generation, simulation, device evidence capture and approval status, UI, runtime integration, content and schema edits, scenes, save changes and migrations, tracked generated outputs, cloud CI and workflow changes. No contract change or ADR exception is required.

Use the pinned Unity .NET BCL `IReadOnlyList<T>`, `List<T>.Sort` and `StringComparer.Ordinal` for collection and ordering work, and existing UTF `NUnit.Framework.TestAttribute`, `Assert.That` and `Is.EqualTo` for EditMode assertions. Reuse `Sandspire.Editor` from `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Sandspire.Tests.Editor` from `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse the reference policy in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Unity's built-in Editor and engine APIs are available through the existing assemblies. The checklist needs no engine API calls, CLI, serialization, source parsing, structural schema validation or file I/O.

## Dependencies

- The PR-014ZO plan row declares no predecessor. Reuse existing Tests.Editor and UTF infrastructure from PR-006EC and the Editor edge registered by PR-006EAAA against PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/RoomFormationPlaytestMatrix.cs`
- `Assets/_Sandspire/Editor/RoomFormationPlaytestMatrix.cs.meta`
- `Assets/_Sandspire/Tests/Editor/RoomFormationPlaytestMatrixTests.cs`
- `Assets/_Sandspire/Tests/Editor/RoomFormationPlaytestMatrixTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Stable checklist | `PermutedInputs_ProduceSameOrdinalRows` compares exact ordered rows for multiple towers and templates after independently permuting templates and their formation lists. | RoomFormationPlaytestMatrixTests.cs EditMode results | Checklist ordering contract |
| Authored pairs | `SharedFormationId_ProducesOneRowPerTemplate` verifies exact rows and counts for templates sharing a formation ID, including a formation unique to one template. | RoomFormationPlaytestMatrixTests.cs EditMode results | Template and formation identity contract |
| Missing formations | `EmptyFormationList_ProducesExplicitUncoveredRow` checks that a template with no formations yields exactly one uncovered row with its IDs and no formation ID, alongside rows for a populated template. | RoomFormationPlaytestMatrixTests.cs EditMode results | Checklist coverage contract |
| Editor boundary and metadata | Compile in the two existing Editor assemblies and confirm each new script has a two-line companion with a distinct fresh GUID. | GATE Compile and metadata inspection | New Editor scripts and metadata, existing assembly contract |

## Tests

- Implement `PermutedInputs_ProduceSameOrdinalRows`, `SharedFormationId_ProducesOneRowPerTemplate` and `EmptyFormationList_ProducesExplicitUncoveredRow` with those exact names per Lessons item 15. Use self-contained fixtures with every case always enabled. Under Architecture §10.1, cover silent ordering and coverage errors and the essential authored-pair and empty-list cases.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful import and compilation, zero new warnings and fresh EditMode results on the exact candidate SHA with all named and inherited cases passing.
- Require human visual acceptance for appearance or feel changes, with screenshot or video evidence. This Editor-only checklist introduces neither. GDD §5.5 mobile playtesting remains part of template approval outside this delivery.
- Report changed files, actual command results, test counts and duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/RoomFormationPlaytestMatrix.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/RoomFormationPlaytestMatrix.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/RoomFormationPlaytestMatrixTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/RoomFormationPlaytestMatrixTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d), built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency through existing references. Package and lock edits are excluded. Each new companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in TestAssemblyReferenceAllowlist.cs, including newly discovered edges. Keep external references in FoundationLayout.cs. PR-014ZO consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with zero policy edit lines in this slot. If a new edge is discovered, report the source, target, consuming row, PR-006E prerequisite and proposed quota to the controller before editing outside the reservation. The controller must revise the plan and reserve the allowlist edit, regenerated outputs and refreshed fingerprints together.

Architecture §1 caps Editor tool files at 350 lines and C# test files at 400. Keep functions to 40 lines and four parameters, top-level types per file to one public and up to three nonpublic, fields per class to 12 or 20 for logic-free DTOs or records, constructor dependencies to five, public methods per class to 10, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces per class to three. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions for code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the full delivery would exceed 800 lines.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the delivery to remove the two scripts and their companions together. Repeat `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. The controller verifies that the reverted candidate compiles and the inherited EditMode suite passes.
