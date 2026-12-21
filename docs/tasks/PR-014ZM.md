# PR-014ZM — Presentation / Audio

<!-- Controller spec SHA-256: c909c440ec36d3b05fa57b3aadb6bfc724621c50d4b1a05b7b556665b2a0f12a -->

Foundation (`phase.contracts`) · Gate Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 120 code and 105 tests.

## Scope

Implement `VolumePercentGain.ToLinearGain(int percent)` in `Sandspire.Presentation` for the four independent GDD §11.9 settings (master, music, sound effects and narrator). Clamp each caller-supplied integer to the inclusive range 0–100 and divide by `100f` to return a normalized linear `float` gain. Zero is silence, 50 is half linear gain and 100 is unity gain. Use the same stateless converter for each setting. Expose `VolumePercentPreview.ToLinearGain(int percent)` in `Sandspire.Editor` as a direct delegate returning the converter result.

Observe Architecture §§2–4 and ADR-0001 and the `docs/CONTRACTS.md` §§1–2 simulation and state ownership boundaries. The caller supplies the current setting. The converter performs no state writes or simulation work. Exclude mixer routing, decibel conversion, channel composition (including applying master gain to other channels), playback, ducking, settings UI, persistence and migration, assets other than the scripts and companions, scene wiring, generated outputs, and cloud CI or workflow changes. GDD §12.7 playback and GDD §13.2 SettingsSave behavior are outside this slice.

Use the Unity .NET BCL `System.Math.Clamp(int, int, int)` for clamping and C# floating-point division for normalization. Use pinned UTF via `NUnit.Framework.TestCaseAttribute`, `Assert.That` and `Is.EqualTo` for EditMode checks. Reuse the existing `Sandspire.Presentation`, `Sandspire.Editor` and `Sandspire.Tests.Editor` assemblies declared in `Assets/_Sandspire/Runtime/Presentation/Sandspire.Presentation.asmdef`, `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. The existing Unity engine and Editor references support compilation and EditMode discovery. The converter and preview require no Unity API calls, CLI parsing, serialization, structural validation, source parsing or file I/O.

## Dependencies

- The PR-014ZM plan row declares no explicit PR predecessors. It uses the foundation gate `phase.contracts` and the existing Tests.Editor and UTF infrastructure from PR-006EC.
- Reuse the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge recorded under PR-006EAAA with baseline PR-006EAA, and the existing `Sandspire.Editor` → `Sandspire.Presentation` production edge.

## Allowed paths

- `Assets/_Sandspire/Runtime/Presentation/Audio/VolumePercentGain.cs`
- `Assets/_Sandspire/Runtime/Presentation/Audio/VolumePercentGain.cs.meta`
- `Assets/_Sandspire/Editor/VolumePercentPreview.cs`
- `Assets/_Sandspire/Editor/VolumePercentPreview.cs.meta`
- `Assets/_Sandspire/Tests/Editor/VolumePercentPreviewTests.cs`
- `Assets/_Sandspire/Tests/Editor/VolumePercentPreviewTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Endpoints | `Preview_MapsEndpointsToSilenceAndUnity` checks 0 → 0f and 100 → 1f through the preview. | `VolumePercentPreviewTests.cs` EditMode results | GDD §11.9 silence and unity gain contract |
| Midpoint | `Preview_MapsMidpointToHalfLinearGain` checks 50 → 0.5f through the preview. | `VolumePercentPreviewTests.cs` EditMode results | GDD §11.9 linear gain contract |
| Clamping | `Preview_ClampsOutOfRangePercentages` checks -1 and `int.MinValue` → 0f, and 101 and `int.MaxValue` → 1f through the preview. | `VolumePercentPreviewTests.cs` EditMode results | Integer input and normalized output contract |
| Independent conversion | The preview directly calls the stateless runtime converter. One integer produces one gain independently of all other settings. | `VolumePercentPreview.cs` and `VolumePercentGain.cs` source inspection and GATE Compile | Presentation API and Editor adapter contract |
| Assembly and import | The scripts compile in their existing assemblies and all three companions use the standard two-line format with distinct fresh GUIDs. | GATE Compile and metadata inspection | Three script assets and their metadata |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful script import and compilation, zero new warnings and passing EditMode cases, including inherited tests, on the exact candidate SHA.
- Implement `Preview_MapsEndpointsToSilenceAndUnity`, `Preview_MapsMidpointToHalfLinearGain` and `Preview_ClampsOutOfRangePercentages` under those exact names per Lessons item 15. Use fixed input and expected gain pairs with `TestCase`, and call the Editor preview for every case. Expect each specified pair to pass. Run all cases without skips or environment gates. Architecture §10.1 coverage targets silent numeric errors in gain conversion.
- Require human visual acceptance with a screenshot or video for any appearance or feel change. The numeric-only preview has no appearance, feel or playback change, so visual and Android evidence are inapplicable here.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Runtime/Presentation/Audio/VolumePercentGain.cs` | +70 -0 | budget 70
- `Assets/_Sandspire/Runtime/Presentation/Audio/VolumePercentGain.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Editor/VolumePercentPreview.cs` | +46 -0 | budget 46
- `Assets/_Sandspire/Editor/VolumePercentPreview.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/VolumePercentPreviewTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/VolumePercentPreviewTests.cs.meta` | +2 -0 | budget 2

Use pinned Unity 6000.6.10f1 (40e81493c67d) and built-in `com.unity.test-framework@1.8.0` with built-in `com.unity.ext.nunit@2.1.0` through existing assembly references. Keep package and lock files outside the slice. Create each companion with `fileFormatVersion: 2` on line one and `guid: <fresh unique 32-character lowercase hexadecimal GUID>` on line two. Preserve existing GUIDs, including the Audio folder GUID.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZM consumes the existing Tests.Editor → Editor edge with a zero-line policy edit quota for this row. The fixture calls the Editor preview with primitive inputs and output, so it requires no direct Tests.Editor → Presentation edge. If a new edge is discovered, report its source, target, consuming row, prerequisite and proposed quota to the controller before any out-of-slot edit. A controller reservation revision must cover the allowlist change, regenerated outputs and refreshed fingerprints together.

Architecture §1 caps pure C# logic and Editor tools at 350 lines per file, Unity adapters at 250 and C# test files at 400. Keep methods to 40 lines and four parameters, each file to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the rendered spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the three scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass, with the reverted fixture absent.
