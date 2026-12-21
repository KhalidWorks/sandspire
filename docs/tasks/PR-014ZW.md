# PR-014ZW — Presentation / Audio

<!-- Controller spec SHA-256: df3cc320e95cf3c6a53257c5321fba33e6167d43927ea9fba4d08221633a3199 -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimate 120 code lines and 105 test lines.

## Scope

Implement music ducking under narration per GDD §12.7. Accept the caller’s narration-active flag and configured normalized duck gain. Return `1f` while inactive and clamp the configured gain to `[0f, 1f]` while active. The caller supplies the current activity on every evaluation, including inactive on skip or finish. The calculation is stateless and sets no default duck amount.

At the Presentation audio boundary, apply the multiplier once to the caller’s unducked music gain. Re-evaluate from that base on each update so repeated active updates cannot compound attenuation and skip or finish restores the base gain. Narration, SFX, boss warnings and master gain are outside this gain path. Follow `docs/CONTRACTS.md` (ADR-0001) §§1–2 and Architecture §§3–4 for simulation isolation, state ownership and assembly direction. The Editor preview forwards scalar inputs to the runtime music path and returns scalar results. Exclude playback scheduling, fades, layer selection, mixer and scene wiring, settings or save changes, simulation events, assets beyond the listed scripts and metadata, and CI or workflow changes.

Use the .NET BCL `System.Math.Clamp(float, float, float)` for the generic clamp and UTF/NUnit `Test`, `TestCase`, `Assert.That` and `Is.EqualTo` for EditMode assertions. Reuse the existing assembly references in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` and `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef`, and the `Invoke-EditMode` entry in `tools/build/build.ps1` for gate evidence. The existing `VolumePercentGain.ToLinearGain` in `Assets/_Sandspire/Runtime/Presentation/Audio/VolumePercentGain.cs` can supply the unducked gain to a caller that starts from a volume percentage. The duck input already uses normalized units.

## Dependencies

- The plan row declares no explicit predecessor. It relies on the existing Presentation, Editor and Tests.Editor assemblies, pinned UTF, and GDD §12.7.

## Allowed paths

- `Assets/_Sandspire/Runtime/Presentation/Audio/NarrationMusicDuck.cs`
- `Assets/_Sandspire/Runtime/Presentation/Audio/NarrationMusicDuck.cs.meta`
- `Assets/_Sandspire/Editor/NarrationMusicDuckPreview.cs`
- `Assets/_Sandspire/Editor/NarrationMusicDuckPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/NarrationMusicDuckPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/NarrationMusicDuckPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Narration start | `NarrationStarts_AppliesConfiguredDuckGain` verifies unity before start and the configured multiplier on start. | EditMode XML for NarrationMusicDuckPreviewTests.cs | Presentation music multiplier contract |
| Narration ends | `NarrationStops_RestoresUnityGain` covers skip and natural finish through the caller’s active-to-inactive update. | EditMode XML for NarrationMusicDuckPreviewTests.cs | Presentation music multiplier contract |
| Gain bounds | `ActiveNarration_ClampsDuckGain` covers below zero, zero, an interior value, one and above one. | EditMode XML for NarrationMusicDuckPreviewTests.cs | Normalized gain contract |
| Music boundary | `MusicGain_UsesUnduckedBaseOnEveryUpdate` verifies scaling once, no compounding and restoration of a non-unity base gain. | EditMode XML for NarrationMusicDuckPreviewTests.cs and GATE inspection of the music-only path | Presentation music gain contract, narration and SFX routing |
| Assembly and metadata | Tests use the existing Editor bridge. The three new scripts each have a standard two-line companion with a unique fresh GUID. | GATE path, assembly graph and generated inventory checks, plus metadata diff | Presentation, Editor and Tests.Editor script assets and assembly contracts |
| Appearance and mix feel | pending human playtest | pending human playtest | Narration and music mix feel |

## Tests

- Under Architecture §10.1, use self-contained EditMode inputs through the thin preview to catch silent gain errors. Implement and run `NarrationStarts_AppliesConfiguredDuckGain`, `NarrationStops_RestoresUnityGain`, `ActiveNarration_ClampsDuckGain` and `MusicGain_UsesUnduckedBaseOnEveryUpdate` exactly as named. Expect every case to pass with no skips, real-time waits or environment gates. Skip and finish are caller actions that each supply false to the same evaluator.
- The writer runs `git diff --check`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py` in the sandbox. Expect clean whitespace, an accepted assembly graph, an intact generated baseline and `ALL: PASS`. Derive expected check counts from the runner’s checks list.
- The controller owns GATE and Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` through the authorized Unity path. Expect successful compilation and ordinary EditMode discovery, with fresh XML and Editor log for the exact candidate and all named cases passing.
- Require human visual acceptance for appearance and human audition for mix feel. At audition, check that music dips while narration plays and recovers on skip and natural finish, with narration, effects and boss warnings unaffected. Use a temporary playback setup or the first integrated music caller. The foundation slice ships no scene, playback assets or visual UI, so audition remains pending until a playback setup is available. Capture a screenshot or video for any appearance change. Android build evidence is inapplicable to this slice.
- Report changed files, per-file additions and deletions, commands, actual output, test counts, results, durations and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Presentation/Audio/NarrationMusicDuck.cs` | +78 -0 | budget 78
- `Assets/_Sandspire/Runtime/Presentation/Audio/NarrationMusicDuck.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/NarrationMusicDuckPreview.cs` | +38 -0 | budget 38
- `Assets/_Sandspire/Editor/NarrationMusicDuckPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/NarrationMusicDuckPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/NarrationMusicDuckPreviewTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity Editor 6000.6.10f1 (40e81493c67d), C# 9 block-scoped namespaces and UTF `com.unity.test-framework` 1.8.0 from the Unity built-in package source, restricted to Tests.Editor. Unity built-ins remain available within the existing Presentation and Editor assembly limits. This scalar path needs no engine calls. Use the BCL under the project’s determinism restrictions. CLI parsing, serialization, structural validation, source parsing and file I/O are outside this scalar implementation. Use the existing checks and Unity metadata format, with `fileFormatVersion: 2` and a fresh `guid` per script. No migrations or generated outputs are required.

Use the existing `Sandspire.Tests.Editor → Sandspire.Editor` and `Sandspire.Editor → Sandspire.Presentation` references. PR-014ZW has zero new internal test edges and zero reference-change lines. Record internal test edges and quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.cs` under Architecture §3. External references stay in `FoundationLayout.cs`. If a new edge is discovered, report its consumer, target, consuming row and quota to the controller. A revised reservation must authorize any policy edit, its dependency, regenerated outputs and fingerprints before implementation changes those paths.

Apply Architecture §1 ceilings of 350 lines for pure logic or an Editor tool, 250 for a MonoBehaviour or Unity adapter if applicable, and 400 for a test file. Each function is at most 40 lines and four parameters, with nesting at most three and cyclomatic and cognitive complexity at most 10 and 15 respectively. Apply the remaining Architecture §1 type limits and the tighter per-file budgets above. Count additions and deletions toward the 800-changed-line PR cap across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec’s contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery would exceed the cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation change to remove the three scripts and their three companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect a clean diff check and `ALL: PASS`. The controller verifies that Unity still compiles and the existing EditMode suite passes with the preview tests absent.
