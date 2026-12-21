# PR-014ZR — UI / Home

<!-- Controller spec SHA-256: 747a8ad442f1e329be1c834721c35f8034e27ec5e61b9f364cdeb2026e6d3c8a -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `HomePrimaryAction` in runtime UI for the primary action in GDD §§11.1–11.2. Accept an optional caller-supplied resumable attempt ID and a caller-supplied last available tower ID. When the attempt ID is present, return Resume with that exact attempt ID, even when a tower ID is also supplied. When the attempt ID is absent, return Start Tower with the exact supplied tower ID. Return a single action and target ID as data. Treat IDs as opaque and use absence alone to select the fallback. Under `docs/CONTRACTS.md` §2, Runs owns resume decisions and save validation stays with its existing owner. The caller supplies the tower selection.

Provide `HomePrimaryActionPreview` as a thin, callable Editor adapter that forwards inputs to the runtime projection and exposes its result for EditMode tests. Exclude menu rendering and layout, localized labels, navigation, run execution, save access and migrations, tower unlock evaluation, scene and content edits, generated outputs, cloud CI and workflows. Apply Architecture §§3–4 and 10.1.

Use C# strings and the pinned Unity .NET BCL `System.ValueTuple` for an Editor-facing result with action and target ID, and UTF's `NUnit.Framework.TestAttribute`, `Assert.That` and `Is.EqualTo` for exact result assertions. The preview signature uses built-in types so Tests.Editor can call it through its existing reference. Unity's built-in Editor and engine APIs are permitted through the existing assemblies. The callable preview needs no engine API calls, CLI parsing, serialization, structural validation, source parsing or file I/O.

Reuse `Sandspire.UI` in `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef`, `Sandspire.Editor` in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Sandspire.Tests.Editor` in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`.

## Dependencies

- The PR-014ZR plan row declares no predecessor. Reuse the existing Tests.Editor and UTF infrastructure from PR-006EC, the Tests.Editor → Editor edge registered by PR-006EAAA against PR-006EAA, and the existing Editor → UI reference.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/HomePrimaryAction.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/HomePrimaryAction.cs.meta`
- `Assets/_Sandspire/Editor/HomePrimaryActionPreview.cs`
- `Assets/_Sandspire/Editor/HomePrimaryActionPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/HomePrimaryActionPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/HomePrimaryActionPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Resume precedence | `ResumableAttemptSupplied_ReturnsResumeWithAttemptId` checks Resume and the exact attempt ID when both IDs are supplied. | HomePrimaryActionPreviewTests.cs EditMode results | Home action and attempt target contract |
| Start fallback | `NoResumableAttempt_ReturnsStartTowerWithLastAvailableTowerId` checks Start Tower and the exact supplied tower ID when the attempt is absent. | HomePrimaryActionPreviewTests.cs EditMode results | Home action and tower target contract |
| Assembly boundaries and metadata | The preview delegates to runtime UI, compiles through existing references, and each new script has a fresh two-line companion. | GATE Compile, source and metadata inspection | Three scripts and their metadata, existing assembly contracts |
| Appearance and feel when rendered | pending human playtest | pending human playtest | Main menu primary action presentation in future screen integration |

## Tests

- Implement `ResumableAttemptSupplied_ReturnsResumeWithAttemptId` and `NoResumableAttempt_ReturnsStartTowerWithLastAvailableTowerId` under exactly these names per Lessons item 15. Both exercise the runtime projection through the Editor preview with self-contained, always-enabled fixtures. Use distinct attempt and tower IDs and a fallback tower other than T01 to catch silent target substitution. Under Architecture §10.1 test these essential action-selection cases and leave appearance and feel to human acceptance.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful import and compilation, zero new warnings, and fresh EditMode results on the exact candidate SHA with both named tests and the inherited suite passing.
- Require human visual acceptance for appearance and feel with a screenshot or video when the primary action is rendered. This callable preview has no rendered surface. Android evidence applies at screen integration.
- Report changed files, actual command results, test counts and duration, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/HomePrimaryAction.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/UI/Screens/HomePrimaryAction.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/HomePrimaryActionPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/HomePrimaryActionPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/HomePrimaryActionPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/HomePrimaryActionPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency through the existing test assembly. Package and lock edits are excluded. Each companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZR consumes the existing Tests.Editor → Editor edge with zero policy edit lines. For any newly discovered direct test edge, report source, target, consuming row, PR-006E prerequisite and proposed quota to the controller before implementation requiring it. The controller must reserve the allowlist edit, regenerated outputs and refreshed fingerprints together before such work proceeds.

Architecture §1 caps pure logic and Editor tools at 350 lines per file, Unity adapters and MonoBehaviours at 250, and tests at 400. Keep functions to 40 lines and four parameters, top-level types per file to one public and up to three nonpublic, fields to 12 per class or 20 for logic-free DTOs or records, constructor dependencies to five, public methods per class to 10, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces per class to three. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts code, tests, metadata and the verified controller-rendered task spec, including additions and deletions. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the full delivery would exceed 800 lines.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the delivery to remove all three scripts and their companions together. Repeat `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. The controller verifies compilation and the inherited EditMode suite after rollback.
