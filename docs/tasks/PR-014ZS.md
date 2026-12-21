# PR-014ZS — UI / Towers

<!-- Controller spec SHA-256: 1bbcca4926e7e2c1dbc2b4c2ef01f4ce35a04c231b8e53824815ff6e4f34ba1b -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement a pure runtime tower-card action projection in `Sandspire.UI` for GDD §§10.6 and 11.3. Accept authoritative tower availability, a first win against that tower's boss, and the supplied prerequisite text key. Unavailable yields Locked and passes the key through unchanged, even with a stale win fact. Available without a win yields Start. Available with a win yields Echo. Start and Echo carry no prerequisite key. A thin Editor preview delegates to the runtime projection and exposes its result to tests through only built-in types in the preview signature.

Follow the single-owner state and read-only UI boundaries in `docs/CONTRACTS.md` §2 and Architecture §§2 and 10.1. Exclude availability and win derivation, progression writes, run launch, Echo modes and rewards, localization lookup and translations, tower screen integration, scene and prefab changes, persistence and migrations, generated outputs, cloud CI and workflow changes.

Use C# enums and immutable values with .NET BCL `System.Boolean` and `System.String` for projection and preview data. Use UTF's existing `NUnit.Framework.TestAttribute`, `Assert.That` and `Is.EqualTo` for EditMode assertions. Reuse the assembly declarations in `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef` (Sandspire.UI), `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (Sandspire.Editor), and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (Sandspire.Tests.Editor). Reuse the existing edge from `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and existing external references from `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). The pinned Unity built-ins provide asset import, metadata and EditMode execution. The preview requires no engine API calls, CLI parsing, serialization, source parsing, schema validation or runtime file I/O.

## Dependencies

- The PR-014ZS plan row declares no predecessor. Reuse the existing Tests.Editor to Editor edge registered by PR-006EAAA against PR-006EAA and the existing UTF configuration.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/Screens/TowerCardAction.cs`
- `Assets/_Sandspire/Runtime/UI/Screens/TowerCardAction.cs.meta`
- `Assets/_Sandspire/Editor/TowerCardActionPreview.cs`
- `Assets/_Sandspire/Editor/TowerCardActionPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/TowerCardActionPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/TowerCardActionPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Locked | `Unavailable_ReturnsLockedWithPrerequisiteKey` verifies Locked and exact passthrough of the supplied key. | TowerCardActionPreviewTests.cs EditMode results | Locked action and prerequisite key contract |
| Start | `AvailableWithoutWin_ReturnsStart` verifies Start and absent prerequisite key. | TowerCardActionPreviewTests.cs EditMode results | Start action contract |
| Echo | `AvailableWithWin_ReturnsEcho` verifies Echo and absent prerequisite key. | TowerCardActionPreviewTests.cs EditMode results | Echo action contract |
| Locked precedence | `UnavailableWithStaleWin_ReturnsLockedWithPrerequisiteKey` verifies Locked and exact passthrough despite a win fact. | TowerCardActionPreviewTests.cs EditMode results | Availability precedence contract |
| Assembly boundaries and assets | Compile the preview against the runtime projector and the tests against the preview. Check three standard two-line script companions with distinct fresh GUIDs. | GATE Compile and metadata inspection | Runtime, Editor and test scripts and metadata, existing assembly graph |

## Tests

- Implement `Unavailable_ReturnsLockedWithPrerequisiteKey`, `AvailableWithoutWin_ReturnsStart`, `AvailableWithWin_ReturnsEcho` and `UnavailableWithStaleWin_ReturnsLockedWithPrerequisiteKey` exactly as named per Lessons item 15. Use self-contained inputs and always-enabled tests through the Editor preview. Cover silent projection failures and the essential action-selection cases under Architecture §10.1.
- The writer runs applicable sandbox checks including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful import and compilation and passing named and inherited EditMode cases on the exact candidate SHA.
- Require human visual acceptance for appearance and feel changes with screenshot or video evidence. The projection and test adapter introduce no visual surface. Visual acceptance belongs to the future tower-screen integration. Android build evidence is inapplicable to this foundation slice.
- Report changed files, actual commands and results, test counts and duration, added and deleted lines, and outstanding issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/Screens/TowerCardAction.cs` | +76 -0 | budget 76
- `Assets/_Sandspire/Runtime/UI/Screens/TowerCardAction.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/TowerCardActionPreview.cs` | +40 -0 | budget 40
- `Assets/_Sandspire/Editor/TowerCardActionPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/TowerCardActionPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/TowerCardActionPreviewTests.cs.meta` | +2 -0 | budget 2

Use pinned Unity 6000.6.10f1 with built-in `com.unity.test-framework@1.8.0` and `com.unity.ext.nunit@2.1.0` through existing references. Use approved built-ins and BCL for generic needs under the pinned runtime and the Lessons determinism restrictions. Package and lock edits are excluded. Each companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in TestAssemblyReferenceAllowlist.cs, including newly discovered edges. Keep external references in FoundationLayout.cs. The existing Tests.Editor to Editor edge has a registered quota of 35 under PR-006EAAA and consumes zero policy edit lines in this slot. The Editor to UI reference already exists. If a new internal test edge is discovered, report the source, target, consuming row, PR-006E dependency and proposed quota to the controller. Any such addition requires a controller-approved reservation for the allowlist, regenerated outputs and refreshed fingerprints in the same PR.

Architecture §1 caps pure C# logic and Editor tools at 350 lines per file, Unity adapters at 250 and C# tests at 400. Functions are limited to 40 lines and four parameters. Apply one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs and records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Follow `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if delivery exceeds the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the delivered projector, preview, tests and their three metadata companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect clean whitespace and `ALL: PASS`. The controller verifies compilation and the inherited EditMode suite on the rollback candidate.
