# PR-014ZAF — Rooms / Editor

<!-- Controller spec SHA-256: e169d7b2a698e91067e6832426d06ea9ce7f91a741f27234e409a5db059b34ac -->

Foundation · Plan row PR-014ZAF · Gate `phase.contracts` · Writer Terra 6.2 · Estimates 120 code and 105 tests.

## Scope

Implement a callable audit in `Sandspire.Editor` for the GDD §2.5 authored wave limit of one through three inclusive. The caller supplies ordinary-room records with canonical room template IDs and nullable integer counts. Audit each supplied record and return the IDs with missing counts or counts outside the inclusive range, in input order. Empty input yields an empty result.

Follow ADR-0001 and `docs/CONTRACTS.md` §§2–3 for ownership and canonical room template IDs (GDD §6.6), and Architecture §§2–3, 5–6 and 9 for Editor placement, content boundaries and verification. Keep classification and ID validation with the caller. Scene and prefab assets, generation and importer wiring, runtime spawning, other §2.5 room limits, schemas, save formats, and cloud CI and workflows are outside scope.

Use the Unity Editor's .NET BCL `IReadOnlyList<T>`, `ValueTuple`, `Nullable<int>`, and `List<string>.Add` for the typed records and reported IDs. Use UTF through `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That`, `Is.EqualTo`, and `Is.Empty`. The existing Editor assemblies support Unity built-ins. This in-memory audit requires zero Unity engine or editor API calls. CLI parsing, serialization, structural validation, source parsing and file I/O are outside the typed contract.

Reuse the assemblies declared in `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, and the existing reference policy from `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`.

## Dependencies

- The plan row lists zero explicit PR dependencies. Gate `phase.contracts` requires the unified contracts from PR-001.
- Reuse the baseline Tests.Editor wiring and internal reference policy from PR-006E and its follow-ups, including the existing PR-006EAAA grant based on PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/OrdinaryRoomWaveCountAudit.cs`
- `Assets/_Sandspire/Editor/OrdinaryRoomWaveCountAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/OrdinaryRoomWaveCountAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/OrdinaryRoomWaveCountAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Missing declaration | `MissingWaveCount_ReportsRoomId` verifies a null declaration reports the supplied room ID. | `OrdinaryRoomWaveCountAuditTests.cs` EditMode results | Missing count audit contract |
| Inclusive range | `DeclaredWaveCount_ReportsOnlyOutsideInclusiveRange` accepts 1, 2 and 3 and reports the IDs for -1, 0 and 4. | `OrdinaryRoomWaveCountAuditTests.cs` EditMode results | GDD §2.5 wave count audit contract |
| Batch output | `MixedWaveCounts_ReportsOnlyFailingRoomIdsInInputOrder` verifies all and only the failing IDs are returned in input order. | `OrdinaryRoomWaveCountAuditTests.cs` EditMode results | Batch reporting contract |
| Empty input | `EmptyRoomList_ReturnsNoRoomIds` verifies empty input returns an empty result. | `OrdinaryRoomWaveCountAuditTests.cs` EditMode results | Batch reporting contract |
| Editor isolation | The audit accepts typed records in memory and uses the existing Editor assembly edge. The candidate diff is confined to the four reserved implementation files and the pinned spec. | GATE Compile, DependencyGate and candidate diff | Editor and Tests.Editor contracts |
| Script metadata | Each new script has a two-line companion with a distinct fresh GUID. | GATE candidate diff and metadata inspection | Two C# script assets and their companions |

## Tests

- Implement `MissingWaveCount_ReportsRoomId`, `DeclaredWaveCount_ReportsOnlyOutsideInclusiveRange`, `MixedWaveCounts_ReportsOnlyFailingRoomIdsInInputOrder`, and `EmptyRoomList_ReturnsNoRoomIds` under those exact names per Lessons item 15. Use ordinary, always-enabled EditMode tests and self-contained synthetic records. These cover silent room validation failures and the essential wave-limit boundaries under Architecture §10.1.
- The writer runs applicable sandbox checks including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, a clean whitespace check and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance. In the authorized environment under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and candidate-SHA XML and Editor log showing the full EditMode suite and all named cases passing.
- Require human visual acceptance with a screenshot or video when appearance or feel changes. Visual acceptance and Android evidence are inapplicable to this in-memory audit.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs, and merging.

## Limits

- `Assets/_Sandspire/Editor/OrdinaryRoomWaveCountAudit.cs` | +118 -0 | budget 118
- `Assets/_Sandspire/Editor/OrdinaryRoomWaveCountAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/OrdinaryRoomWaveCountAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/OrdinaryRoomWaveCountAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d), built-in `com.unity.test-framework@1.8.0`, and its built-in `com.unity.ext.nunit@2.1.0` dependency through the existing test references. Preserve the pins in `ProjectSettings/ProjectVersion.txt` and `Packages/packages-lock.json`.

Use companions containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>` on separate lines. Preserve existing GUIDs. Zero generated outputs or migrations are required.

Record internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `FoundationLayout.cs`. Reuse the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` grant for PR-006EAAA with quota 35 and baseline PR-006EAA. PR-014ZAF has a zero-line policy edit quota. If a new edge is discovered, report its source, target, consuming row, dependency and proposed quota to the controller before any out-of-slot edit. A revised reservation must cover the policy entry, affected generated files and companions, and refreshed fingerprints together.

Architecture §1 caps Editor tool files at 350 lines and C# test files at 400. Keep methods to at most 40 lines and four parameters, with one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15, and three implemented interfaces per class. Use C# 9 block-scoped namespaces per `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec's contribution. GATE verifies the spec's pinned content and exempts it from the separate 20-changed-line plan allowance. If delivery exceeds the overall cap, stop for slicing.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
