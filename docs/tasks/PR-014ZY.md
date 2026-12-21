# PR-014ZY — UI / HUD

<!-- Controller spec SHA-256: 45cbbafd5b6bf32dc3393be4e272b1722dbe35c7e61ba335cd724269a96123c5 -->

Foundation · Gate `phase.contracts` · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `HudSafeAreaAnchor` in the HUD presentation layer of `Sandspire.UI` for GDD §§11.4 and 11.11. Map a caller-supplied normalized anchor (each component in [0, 1]) into a caller-supplied screen-space safe rectangle. The output uses the rectangle's origin and dimensions in the same units and coordinate system: (xMin + u × width, yMin + v × height). Zero Y is the bottom edge and one is the top. Left and right stay on their physical screen sides in Arabic and English. Keep locale and text direction outside the mapper's inputs.

Follow GDD §14.2, Architecture §§2–3 and `docs/CONTRACTS.md` §§1–2 for presentation separation and state ownership. Exclude screen or device safe-area discovery, HUD element selection and rendering, panel coordinate conversion, text shaping and localization lookup, touch handling, gameplay and simulation changes, scenes, prefabs, saves, migrations, generated outputs, package changes, cloud CI and workflows.

Use the pinned Unity built-ins `UnityEngine.Rect`, `Vector2` and `Rect.NormalizedToPoint` for rectangle mapping. Use the Unity .NET BCL `System.Globalization.CultureInfo.GetCultureInfo` and `CurrentCulture` in tests for explicit Arabic and English culture contexts. Use pinned UTF's `NUnit.Framework` with `[Test]`, `[TestCase]`, `Assert.That` and `Is.EqualTo`. No CLI parsing, serialization, structural validation, source parsing or file I/O implementation is needed.

Reuse `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`) and `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor`). Follow the direct delegation in `Assets/_Sandspire/Editor/WesternNumberPreview.cs` (`WesternNumberPreview.Format`) for the thin `HudSafeAreaAnchorPreview` bridge. EditMode tests call the bridge, which delegates to the runtime mapper without a second mapping formula.

## Dependencies

- PR-014ZY declares no explicit predecessor in the plan. Reuse the existing Tests.Editor and UTF infrastructure from PR-006EC and the Tests.Editor → Editor edge recorded under PR-006EAAA with baseline attribution PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/UI/HUD/HudSafeAreaAnchor.cs`
- `Assets/_Sandspire/Runtime/UI/HUD/HudSafeAreaAnchor.cs.meta`
- `Assets/_Sandspire/Editor/HudSafeAreaAnchorPreview.cs`
- `Assets/_Sandspire/Editor/HudSafeAreaAnchorPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/HudSafeAreaAnchorPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/HudSafeAreaAnchorPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Inset rectangle | `InsetRectangle_UsesSuppliedOriginAndDimensions` checks an off-center anchor against explicit expected coordinates in an asymmetric inset rectangle with nonzero origins and unequal extents. | EditMode XML for `HudSafeAreaAnchorPreviewTests.cs` | HUD rectangle mapping contract |
| Corners and origin | `Corners_MapToBottomOriginRectangleEdges` checks all four normalized corners against the matching physical corners of the inset rectangle. | EditMode XML for `HudSafeAreaAnchorPreviewTests.cs` | HUD bottom-origin coordinate contract |
| Midpoint | `Midpoint_MapsToSafeRectangleCenter` checks that (0.5, 0.5) returns the supplied rectangle's center. | EditMode XML for `HudSafeAreaAnchorPreviewTests.cs` | HUD anchor mapping contract |
| Locale parity | `ArabicAndEnglish_PreserveScreenSidePlacement` checks identical coordinates in Arabic and English for matching asymmetric left and right inputs and checks their expected sides. | EditMode XML for `HudSafeAreaAnchorPreviewTests.cs` | HUD screen-side placement contract |
| Assembly and asset integration | The Editor preview invokes the runtime mapper through existing references. All three scripts import with standard two-line companions and distinct fresh GUIDs. | GATE Compile, Fast Checks and companion inspection | Three C# script assets, their metadata and existing assembly contracts |
| Visual acceptance when rendered | pending human playtest | pending human playtest | Integrated HUD appearance and feel at the rendering slice |

## Tests

- Under Architecture §10.1 cover silent coordinate failures with self-contained inputs. Implement `InsetRectangle_UsesSuppliedOriginAndDimensions`, `Corners_MapToBottomOriginRectangleEdges`, `Midpoint_MapsToSafeRectangleCenter` and `ArabicAndEnglish_PreserveScreenSidePlacement` under those exact names per Lessons item 15. Compare against independent expected coordinates. Use `ar-SA` and `en-US` for the same rectangle and anchor inputs, verify both physical sides relative to the midpoint and restore the original culture in `finally`. Run every case without skips or environment gates.
- From the candidate root the writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace and exit 0 with `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, use `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect clean import and compilation, zero new warnings, and fresh EditMode XML for the exact candidate showing inherited cases and every named case discovered and passing without skips.
- Require human visual acceptance for any appearance or feel change. At HUD rendering integration, capture screenshots or video comparing Arabic and English with safe-area insets and confirm that elements retain their physical sides and remain visually usable. The current calculation and callable preview have no rendered surface. Android build evidence is inapplicable to this slice.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/UI/HUD/HudSafeAreaAnchor.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/UI/HUD/HudSafeAreaAnchor.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/HudSafeAreaAnchorPreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/HudSafeAreaAnchorPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/HudSafeAreaAnchorPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/HudSafeAreaAnchorPreviewTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d), built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` via the existing references. Use approved built-ins and BCL APIs for generic work. Each new companion contains exactly `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>` on separate lines. Preserve existing GUIDs. The six rows account for all implementation files. No migrations or generated outputs are needed.

Internal test assembly references and quotas, including newly discovered edges, belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`). External references belong in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). This slot reuses the existing Tests.Editor → Editor → UI path with zero lines for reference edits and no direct Tests.Editor → UI edge. If an additional edge becomes necessary, give the controller its source, target, consuming row, prerequisites and proposed quota before touching any reserved paths outside the slot. Any revised reservation must account for the policy edit, generated outputs and companions, preserved GUIDs and refreshed fingerprints together under Architecture §§3 and 9 and `docs/ADR/ADR-test-assembly-references.md`.

Architecture §1 caps the HUD calculation and Editor tool at 350 lines each and the C# test file at 400. Any Unity adapter or MonoBehaviour is capped at 250 lines. Methods have at most 40 lines and four parameters. Each file may have one public and up to three nonpublic top-level types. Limit fields to 12 per class or 20 for logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use C# 9 block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered `docs/tasks/PR-014ZY.md`. The controller calculates the rendered spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three script additions and their three companions together. Run `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace and all configured checks to pass. On the rollback candidate the controller verifies successful Unity compilation and the inherited EditMode suite.
