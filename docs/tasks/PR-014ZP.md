# PR-014ZP — QA / Editor

<!-- Controller spec SHA-256: cc7b0555a903eea03b95937af34e0fb5b00cc9640da09e957042cb161c73f176 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `TowerTimingSummary` as a read-only Editor calculation for caller-supplied samples from one tower per invocation. Each typed sample supplies a terminal outcome (completed or failed), elapsed seconds, and measured noninteractive seconds when available. Durations are finite and nonnegative, and a measured noninteractive duration cannot exceed its attempt's elapsed duration. Reject invalid durations and unsupported outcomes explicitly.

For GDD §5.2, return elapsed medians separately for completed and failed attempts, preserving the supplied elapsed durations. Report a separate median of available per-attempt noninteractive durations across both outcomes. Include each group's contributing count next to its median. A measured zero contributes to its group. An empty group returns count zero and an unavailable median, represented by a nullable result. Sort a working copy, select the middle value for odd counts, and average the two middle values for even counts without rounding. Supply these figures for the run-duration portion of GDD §15.9 without assigning an APK verdict.

Follow `docs/CONTRACTS.md` §§1–2 for simulation time and Runs state ownership. Input is already measured playtest data. Exclude live clocks and instrumentation, transition measurement, gameplay or balance changes, UI and report rendering, APK generation, assets beyond the scripts and companions, scenes, saves, migrations, generated outputs, package changes and cloud CI or workflow changes.

Use Unity's .NET BCL `IReadOnlyList<T>`, `List<T>.Add`, `List<T>.Sort`, `Nullable<double>`, `double.IsNaN`, `double.IsInfinity` and standard argument exceptions for input, ordering, missing values and boundary checks. Use pinned UTF via `NUnit.Framework` with `[Test]`, `[TestCase]`, `Assert.That` and `Assert.Throws`. Reuse `Sandspire.Tests.Editor` in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, the existing edge in `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`, and the external references in `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. The existing assemblies supply built-in Unity Editor and engine references. The typed calculation needs no Unity API calls, CLI parsing, serialization, schema or source parsing, or file I/O.

## Dependencies

- The PR-014ZP plan row has no explicit predecessor. Reuse Tests.Editor and UTF infrastructure from PR-006EC and the existing direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/TowerTimingSummary.cs`
- `Assets/_Sandspire/Editor/TowerTimingSummary.cs.meta`
- `Assets/_Sandspire/Tests/Editor/TowerTimingSummaryTests.cs`
- `Assets/_Sandspire/Tests/Editor/TowerTimingSummaryTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Odd sample count | `OddCount_UsesMiddleElapsedSample` verifies the middle of unsorted durations and its count. | TowerTimingSummaryTests.cs EditMode results | Completed elapsed median contract |
| Even sample count | `EvenCount_AveragesMiddleElapsedSamples` verifies a fractional median and its count. | TowerTimingSummaryTests.cs EditMode results | Failed elapsed median contract |
| Distinct outcomes | `MixedOutcomes_KeepElapsedGroupsSeparate` verifies both medians and both counts on interleaved inputs. | TowerTimingSummaryTests.cs EditMode results | GDD §5.2 outcome timing contract |
| Noninteractive time | `NoninteractiveSamples_ReportSeparateMedianAndCount` verifies the separate median across outcomes, including measured zero and excluding missing measurements. Assert the elapsed figures remain based on supplied elapsed durations. | TowerTimingSummaryTests.cs EditMode results | GDD §§5.2 and 15.9 timing contract |
| Absent data | `AbsentGroups_ReportZeroCountAndUnavailableMedian` covers completed-only, failed-only and empty input, and absent noninteractive measurements. | TowerTimingSummaryTests.cs EditMode results | QA report availability contract |
| Invalid data | `InvalidSamples_AreRejected` covers unsupported outcomes, nonfinite or negative durations and noninteractive duration exceeding elapsed time. | TowerTimingSummaryTests.cs EditMode results | Timing sample input contract |
| Editor import | Both scripts compile in the existing Editor assemblies and have standard two-line companions with distinct fresh GUIDs. | GATE Compile and metadata inspection | Editor script assets, metadata and assembly contract |

## Tests

- Implement `OddCount_UsesMiddleElapsedSample`, `EvenCount_AveragesMiddleElapsedSamples`, `MixedOutcomes_KeepElapsedGroupsSeparate`, `NoninteractiveSamples_ReportSeparateMedianAndCount`, `AbsentGroups_ReportZeroCountAndUnavailableMedian` and `InvalidSamples_AreRejected` under those exact names per Lessons item 15. Use self-contained synthetic inputs with no skips, environment gates or wall-clock waits. Cover silent timing errors and the essential completed and failed outcome cases per Architecture §10.1.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit code zero and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful import and compilation, zero new warnings and passing EditMode results for the exact candidate SHA, with the inherited suite and every named case discovered and passing.
- Require human visual acceptance with screenshot or video evidence for appearance or feel changes. Visual acceptance and Android build evidence are inapplicable to this in-memory Editor calculation.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/TowerTimingSummary.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/TowerTimingSummary.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/TowerTimingSummaryTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/TowerTimingSummaryTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) with built-in `com.unity.test-framework@1.8.0` and its built-in `com.unity.ext.nunit@2.1.0` dependency through existing references. Use BCL APIs provided by the pinned Unity runtime. Each companion contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZP consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota for this row. If a new edge is needed, report its source, target, consuming row, prerequisite and proposed quota to the controller before editing. A controller reservation revision must cover the allowlist, regenerated outputs and refreshed fingerprints together, with the PR-006E dependency and approved policy recorded where applicable.

Architecture §1 caps Editor tools at 350 lines per file, Unity adapters at 250 and C# tests at 400. Keep methods to 40 lines and four parameters, each file to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across implementation, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass, with the reverted fixture absent.
