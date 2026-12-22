# PR-014ZAA — Progression / Achievements

<!-- Controller spec SHA-256: 1a1f91d9693f4660bc02b385d5b07ae56e095d97d759aceee64461e1d71db31b -->

Foundation · Plan row PR-014ZAA · Gate `phase.contracts` · Writer Terra 6.2 · Estimates 120 code and 105 tests.

## Scope

Implement the GDD §10.3 A24 progress calculation in `Sandspire.Progression`. Take a read-only sequence of caller-supplied confirmed miniboss victories, each with a canonical tower ID (`T01`–`T10`) and its risky-variant flag. The caller supplies confirmed facts and valid IDs. Count each tower with at least one risky victory once and return the full distinct count and whether it is at least five. An empty sequence yields zero and false. The same tower can appear across attempts. Ordinary victories contribute zero, and a confirmed risky victory qualifies on its own. GDD §10.1's same-attempt tower clear requirement belongs to the Risk seal.

Follow ADR-0001 (`docs/CONTRACTS.md` §§1–4) for determinism, canonical IDs, and ownership of facts and rewards, and Architecture §§2–4 and 9 for placement, boundaries, and verification. Run the calculation on demand as a pure projection. Victory confirmation, event recording and subscriptions, persistent achievement state, and reward claims or grants, including A24's 25 gems, stay with their owners. Catalog validation, other achievements, Risk seal logic, gameplay UI and wiring, save changes, and cloud CI or workflow changes are outside scope.

Use the Unity runtime's .NET BCL `IReadOnlyList<T>` and `ValueTuple` for typed, in-memory inputs and results, and `HashSet<string>.Add` and `Count` with `StringComparer.Ordinal` for distinct IDs. The set is local to the calculation and is never enumerated. Use UTF through `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That`, and `Is.EqualTo`. Built-in Unity APIs are available in the existing Editor and test assemblies. This callable preview uses BCL types at its boundary and requires no engine API. CLI parsing, serialization, generic schema validation, source parsing, and file I/O are outside the typed contract.

Reuse the assembly wiring in `Assets/_Sandspire/Runtime/Features/Progression/Core/Sandspire.Progression.asmdef`, `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef`, and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse the existing reference policies in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Follow the forwarding pattern of `MissionResetSchedulePreview.Evaluate` in `Assets/_Sandspire/Editor/MissionResetSchedulePreview.cs`. The new preview delegates the calculation to runtime and exposes only BCL types to Tests.Editor.

## Dependencies

- `phase.contracts` requires the approved unified contracts from PR-001.
- The existing Editor test wiring and internal reference policy come from PR-006E, completed by PR-006EC. These are baseline prerequisites. The PR-014ZAA plan row declares zero explicit PR dependencies.

## Allowed paths

- `Assets/_Sandspire/Runtime/Features/Progression/Core/RiskyMinibossTowerCount.cs`
- `Assets/_Sandspire/Runtime/Features/Progression/Core/RiskyMinibossTowerCount.cs.meta`
- `Assets/_Sandspire/Editor/RiskyMinibossTowerCountPreview.cs`
- `Assets/_Sandspire/Editor/RiskyMinibossTowerCountPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/RiskyMinibossTowerCountPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/RiskyMinibossTowerCountPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Distinct towers | `DuplicateRiskyVictories_CountTowerOnce` verifies repeated risky wins in one tower contribute one toward A24 and cannot supply a fifth tower. | `RiskyMinibossTowerCountPreviewTests.cs` EditMode results | A24 count contract |
| Confirmed victory variant | `OrdinaryVictories_DoNotCount` verifies zero progress for ordinary-only input and that an ordinary win in a fifth tower leaves four qualifying towers. | `RiskyMinibossTowerCountPreviewTests.cs` EditMode results | A24 eligibility contract |
| Threshold and full count | `DistinctRiskyVictories_QualifyFromFive` verifies count and qualification pairs for zero, four, five and six distinct risky victories. | `RiskyMinibossTowerCountPreviewTests.cs` EditMode results | A24 threshold and result contract |
| Runtime and preview boundary | Runtime compiles with `noEngineReferences`. Tests invoke the Editor preview and the preview forwards to the runtime calculation. The assembly graph has zero new edges. | GATE Compile, EditMode and assembly dependency checks | Progression, Editor and Tests.Editor assembly contracts |
| Script metadata | Each new script has a standard two-line companion with a distinct fresh GUID. | GATE candidate diff and metadata inspection | Three script assets and their companions |

## Tests

- The writer runs the applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, a clean whitespace check and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run the pinned Unity EditMode suite through the authorized controller environment using `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and fresh candidate-SHA XML and Editor log showing the full EditMode suite and every named case passing.
- Implement `DuplicateRiskyVictories_CountTowerOnce`, `OrdinaryVictories_DoNotCount`, and `DistinctRiskyVictories_QualifyFromFive` under those exact names per Lessons item 15. Use self-contained fixtures, exercise the runtime via the preview, and keep cases always enabled. These cover silent progress errors and the essential eligibility boundary under Architecture §10.1.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. This callable preview has no visual surface. Visual acceptance and Android evidence are inapplicable to this scope.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs, and merging.

## Limits

- `Assets/_Sandspire/Runtime/Features/Progression/Core/RiskyMinibossTowerCount.cs` | +86 -0 | budget 86
- `Assets/_Sandspire/Runtime/Features/Progression/Core/RiskyMinibossTowerCount.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/RiskyMinibossTowerCountPreview.cs` | +30 -0 | budget 30
- `Assets/_Sandspire/Editor/RiskyMinibossTowerCountPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/RiskyMinibossTowerCountPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/RiskyMinibossTowerCountPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) per `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency per `Packages/packages-lock.json`, through the existing test references. Package and lock changes are excluded.

Use two-line companions containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. There are zero migrations, generated output changes, and scene or save format changes.

Internal test assembly references and their quotas belong in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `FoundationLayout.cs`. This slot uses the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` grant recorded for PR-006EAAA with quota 35 and baseline PR-006EAA. PR-014ZAA has a zero-line policy edit quota and uses the existing production edge `Sandspire.Editor` → `Sandspire.Progression`. If a new direct internal test edge is discovered, give the controller its source, target, consuming row, dependency, and proposed quota before any out-of-slot edit. A revised reservation would cover the policy entry, affected generated outputs and metadata, and refreshed fingerprints together.

Architecture §1 caps runtime logic and Editor tool files at 350 lines and C# tests at 400. Keep methods to at most 40 lines and four parameters, with one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15, and three implemented interfaces per class. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata, and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies the spec's pinned content and exempts it from the separate 20-changed-line plan allowance. If delivery exceeds the overall cap, stop for slicing.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their three companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
