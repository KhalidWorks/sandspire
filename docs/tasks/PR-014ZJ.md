# PR-014ZJ — UI / Localization

<!-- Controller spec SHA-256: 6c5072509f049ef75a32a8d70b10b01f6f4f97c1b8420095610325fd17c40f35 -->

## Scope
- Foundation (`phase.contracts`). Writer: Terra 6.2. Planned estimates: 120 code lines and 105 test lines, including their metadata.
- GDD §11.11: Arabic remains RTL and English LTR; whole-number UI labels use Western digits in either language. Add pure runtime `WesternNumberFormatter.Format(int)` returning ungrouped ASCII decimal digits, with one ASCII `-` only for negatives. No leading plus, padding, spaces, or dependence on ambient culture. The contract covers the full signed `Int32` range, including zero and `int.MinValue`.
- Add Editor-only `WesternNumberPreview.Format(int)` as a direct delegation to `WesternNumberFormatter.Format(int)`. No duplicated formatting, new window or menu, or UI wiring. Do not change existing labels, other numeric formats, localization tables, layout, HUD, world or gesture direction, gameplay, scenes, or save formats.
- Use the .NET BCL `System.Int32.ToString("D", CultureInfo.InvariantCulture)` for formatting, `CultureInfo.GetCultureInfo` and `CultureInfo.CurrentCulture` for tests, and `Guid.NewGuid().ToString("N")` for fresh Unity metadata GUIDs. Use the existing UTF integration with NUnit `TestCase`, `Assert.That`, and `Is.EqualTo`. The Unity built-ins used are assembly compilation and `.meta` import; neither formatter nor preview needs a Unity API call.
- Reuse `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef` (`Sandspire.UI`), `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor` → `Sandspire.UI`), and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor` → `Sandspire.Editor`). Tests reach the formatter through the preview, not through a new direct reference. Reuse `TestAssemblyReferenceAllowlist.Entries` and the existing external runner configuration in `FoundationLayout.cs` unchanged.

## Dependencies
- None. The plan row declares no PR dependencies; the assembly references and test framework already exist at the base revision.

## Allowed paths
- `Assets/_Sandspire/Runtime/UI/Localization/WesternNumberFormatter.cs`
- `Assets/_Sandspire/Runtime/UI/Localization/WesternNumberFormatter.cs.meta`
- `Assets/_Sandspire/Editor/WesternNumberPreview.cs`
- `Assets/_Sandspire/Editor/WesternNumberPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance
| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Signed counts | `PreviewFormatsSignedCountUsingWesternDigits` returns `1234567` and `-1234567` in each culture. | `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs` | Whole-number UI label contract |
| Zero | `PreviewFormatsZeroUsingWesternDigits` returns `0` in each culture. | `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs` | Zero-count label contract |
| Signed minimum | `PreviewFormatsSignedMinimumUsingWesternDigits` returns `-2147483648` in each culture. | `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs` | Signed `Int32` boundary contract |
| Preview and culture isolation | Preview delegates directly, runtime is culture-independent, and each test restores its original culture on failure as well as success. | Source inspection and Unity EditMode gate | Runtime and Editor API contracts |
| Reference ownership | Existing internal edges and quota are unchanged; external test references remain separate. | Assembly reference and diff inspection | Foundation assembly contract |
| Unity metadata | Each new script has a standard two-line `.meta` with a fresh, distinct GUID. | Metadata inspection and Unity import | Three script assets; no scene or save changes |
| Appearance and feel | pending human playtest | pending human playtest | Western digit and minus appearance in preview; no gameplay or layout change |

## Tests
- Architecture §10.1: automate silent failures in numeric formatting and signed boundaries only. No gameplay changes or automated UI, appearance, or feel tests.
- In `Sandspire.Tests.Editor.WesternNumberPreviewTests`, implement the following using UTF `[TestCase]` for both `ar-SA` and `en-US`. In each case capture `CultureInfo.CurrentCulture`, set the requested culture, invoke the preview, assert exact literal output, and restore the captured culture in `finally`, even if the assertion fails.
  - `PreviewFormatsSignedCountUsingWesternDigits`: `1234567` and `-1234567` are returned exactly, without separators or localized signs or digits.
  - `PreviewFormatsZeroUsingWesternDigits`: `0` is returned exactly.
  - `PreviewFormatsSignedMinimumUsingWesternDigits`: `int.MinValue` returns `-2147483648` without overflow.
- Run `"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testFilter Sandspire.Tests.Editor.WesternNumberPreviewTests -testResults /tmp/sandspire-pr-014zj-editmode.xml -logFile /tmp/sandspire-pr-014zj-editmode.log` from repo root with `UNITY_EDITOR` set to the pinned editor executable. Expected: all cases in the fixture pass, with no compile or asset import errors.
- Run `python tools/ci/run_all.py` from repo root. Expected: all applicable checks in the runner's checks list pass. Inspect the diff for direct delegation, culture restoration, and unchanged assembly configuration. Verify each `.meta` contains only `fileFormatVersion: 2` and `guid: <32 lowercase hex digits>` on separate lines and that the new GUIDs are unused elsewhere.
- Human visual acceptance is required: inspect preview output under Arabic and English cultures for Western glyphs, ungrouped digits, and the leading minus. Confirm no UI appearance or feel change outside the preview; attach a screenshot or video for any visible appearance or feel change. No Android build is required for this Editor-only verification.
- The writer runs applicable sandbox checks and reports files, added and deleted lines, commands, results, and remaining issues. The controller inserts Evidence after task-spec creation and owns GATE verification, including Unity acceptance when required, reviews, reviewed SHAs, and merging.

## Limits
- Architecture §1: pure C# files ≤350 lines each, Unity adapters and MonoBehaviours ≤250 lines each (none planned), test files ≤400 lines each, and functions ≤40 lines each.
- Use only the existing pinned UTF `1.8.0` and its transitive NUnit `2.1.0`; no new packages, DLLs, or dependency paths. No generic CLI, serialization, validation, parsing, or I/O helpers are needed. No cloud CI or workflow changes.
- All internal test assembly references and their quotas, including newly discovered edges, belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. External references stay in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. This slot uses the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge (quota 35) without changing it. If another edge is necessary, stop and coordinate a rescope with the controller under Architecture §9 before touching any reserved boundary; do not edit assembly definitions or generator files in this slot.
- The overall cap is 800 changed lines (additions plus deletions) across code, tests, metadata, and the verified controller-rendered task spec. The controller calculates the spec's contribution; GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. No migrations, generated output changes, binary changes, or mode-only changes are planned.
- `Assets/_Sandspire/Runtime/UI/Localization/WesternNumberFormatter.cs` | +78 -0 | budget 78
- `Assets/_Sandspire/Runtime/UI/Localization/WesternNumberFormatter.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/WesternNumberPreview.cs` | +38 -0 | budget 38
- `Assets/_Sandspire/Editor/WesternNumberPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/WesternNumberPreviewTests.cs.meta` | +2 -0 | budget 2

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback
- Revert the three added scripts and their `.meta` companions together. Preserve all existing GUIDs and assembly references; there is no scene, save, or data migration to reverse. Rerun the applicable sandbox checks and verify Unity imports the project without the new assets.
