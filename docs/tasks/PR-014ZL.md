# PR-014ZL — Presentation / Subtitles

<!-- Controller spec SHA-256: 0279732aa3305d9411a07ee8118dffdd99a476d08dcc6b5edec57d5d5c3300e5 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement a pure runtime query in `SubtitleCueLookup.cs` for the active narrator subtitle key. GDD §11.9 defines the subtitle toggle, and GDD §12.7 defines narrator presentation and translated text. The caller supplies the enabled flag, playback position and ordered, nonoverlapping cue intervals. Each cue carries a start, an end and a subtitle key. Positions and bounds use seconds in the same playback timebase. A cue is active at its start and throughout `[start, end)`. At a boundary shared by adjacent cues, return the later cue's key. Return null for an empty list, before the first cue, during a gap, at or beyond the final cue end, or while disabled.

Use an Editor-only `SubtitleCuePreview` entry point that passes the same inputs to the runtime lookup and returns its result. Each query is independent of prior positions, including seeks in either direction. The caller owns valid cue data, settings and playback position under the time and state ownership principles of `docs/CONTRACTS.md` §§1–2. Follow Architecture §§3, 8 and 10.1 and the C# 9 block-scoped namespace ADR. Exclude cue import or validation, text resolution, subtitle rendering, localization tables, narrator playback and assets, settings wiring, scenes, saves, migrations, generated outputs, and cloud CI or workflow changes.

Use the .NET BCL `IReadOnlyList<T>` with named `ValueTuple<double, double, string>` elements and a nullable string result. The shared BCL signature lets tests call the preview without exposing Presentation types. Use the pinned UTF `NUnit.Framework` APIs `[Test]`, `[TestCase]` and `Assert.That` with self-contained in-memory fixtures. Reuse `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` (`Sandspire.Editor`, existing Presentation reference) and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`, existing Editor and NUnit references). For assembly policy verification reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. Use the existing Unity Editor import and EditMode runner. The lookup and preview need no Unity API calls, CLI parsing, serialization, source parsing, structural validation or file I/O.

## Dependencies

- The PR-014ZL plan row lists no explicit predecessor. Reuse the existing Tests.Editor and UTF infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Runtime/Presentation/Audio/SubtitleCueLookup.cs`
- `Assets/_Sandspire/Runtime/Presentation/Audio/SubtitleCueLookup.cs.meta`
- `Assets/_Sandspire/Editor/SubtitleCuePreview.cs`
- `Assets/_Sandspire/Editor/SubtitleCuePreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/SubtitleCuePreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/SubtitleCuePreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Adjacent cues | `AdjacentCues_UseHalfOpenIntervals` checks the first start, positions inside both cues and selection of the later key at the shared boundary. | `SubtitleCuePreviewTests.cs` EditMode XML | Narrator cue timing contract |
| Missing cue | `OutsideCueIntervals_ReturnsNoKey` covers empty input, pre-roll, gap start and interior, and positions at and after the final end. | `SubtitleCuePreviewTests.cs` EditMode XML | Narrator cue absence contract |
| Disabled subtitles | `SubtitlesDisabled_ReturnsNoKeyDuringCue` queries inside an active interval with the flag off. | `SubtitleCuePreviewTests.cs` EditMode XML | GDD §11.9 toggle contract |
| Backward seek | `BackwardSeek_ResolvesEarlierCue` queries a later cue, seeks back to an earlier cue, and verifies its key. | `SubtitleCuePreviewTests.cs` EditMode XML | Preview and runtime seek contract |
| Preview delegation | The Editor entry point forwards inputs directly to the runtime lookup. EditMode compiles and exercises that entry point in the existing assembly graph. | GATE Compile and source inspection | Editor preview and Presentation API |
| Unity import | Each of the three scripts imports with a standard two-line companion and a distinct fresh GUID. | GATE Compile and metadata inspection | Three new script assets and their metadata |

## Tests

- Implement `AdjacentCues_UseHalfOpenIntervals`, `OutsideCueIntervals_ReturnsNoKey`, `SubtitlesDisabled_ReturnsNoKeyDuringCue` and `BackwardSeek_ResolvesEarlierCue` under those exact names per Lessons item 15. Every case calls the Editor preview entry point. Run without skips, environment gates or wall-clock waits. Cover silent timing and toggle errors and the essential cue selection cases under Architecture §10.1.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification, including Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Expect successful import and compilation, zero new warnings, passing inherited cases, and fresh EditMode XML for the exact candidate SHA with every named case discovered and passing.
- Require human visual acceptance with a screenshot or video for any appearance or feel change. This lookup and callable preview have no visual surface. Visual playtest and Android evidence apply when subtitle rendering is integrated.
- Report changed files, actual commands and results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Presentation/Audio/SubtitleCueLookup.cs` | +80 -0 | budget 80
- `Assets/_Sandspire/Runtime/Presentation/Audio/SubtitleCueLookup.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/SubtitleCuePreview.cs` | +36 -0 | budget 36
- `Assets/_Sandspire/Editor/SubtitleCuePreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/SubtitleCuePreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/SubtitleCuePreviewTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity 6000.6.10f1 (40e81493c67d) and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency through existing references. Use the built-in .NET BCL in the consuming Unity assemblies and keep package pins intact. Each new companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZL uses the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with zero new edges and a zero-line policy edit quota. If another direct edge becomes necessary, report its source, target, consuming row, prerequisite and proposed quota to the controller before any out-of-slot change. A revised reservation must cover the allowlist, regenerated outputs and refreshed fingerprints together under Architecture §3 and the PR-006E policy.

Architecture §1 caps pure logic and Editor tools at 350 lines each, Unity adapters at 250 and C# tests at 400. Limit methods to 40 lines and four parameters, files to one public and up to three nonpublic top-level types, fields to 12 per class or 20 for logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Run `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
