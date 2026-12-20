# PR-014ZH — Rooms / Editor

<!-- Controller spec SHA-256: e5e47b02dba2fbd14dead0d46c4e65643c025d5c9f8f53911c270e73f8f407e9 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement `MasteryOpportunityAudit` as a read-only Editor audit of caller-supplied, typed route records. Each record carries a tower ID, a route ID and a nullable authored opportunity count. The caller supplies a record for each route to audit, using a missing count when its tally is unavailable. The route identity is the tower and route ID together. Evaluate each supplied record independently and return findings in input order.

Use the inclusive minimums from GDD §10.2: T03 has 6 functional threads, T04 has 3 distinct rooms with thermal hazards, T06 has 4 conductors eligible for interruption during announced charging, and T08 has 5 machines or generators eligible for disabling before restart. The caller supplies counts already expressed in these units. For a supported tower, report a missing count separately from a supplied count below the minimum, including zero. Include tower ID, route ID, required minimum, supplied count if present, and finding kind. Exact and above-target counts pass. Other towers are outside this audit.

Follow the Unified Contracts in `docs/CONTRACTS.md` §§1–2 for Rooms ownership of room plans and hazards, Runs ownership of run orchestration, and Combat ownership of damage. The audit inspects authored opportunities only. Exclude route generation and discovery, gameplay simulation and proof of challenge completion, summon caps, thermal damage and timing outcomes, reward or pause-screen integration, runtime changes, assets and scenes, saves, migrations, generated outputs, and cloud CI or workflow changes.

Use Unity's .NET BCL `IReadOnlyList<T>`, `List<T>` and `Nullable<int>` for in-memory inputs, findings and missing values. Use pinned UTF through `NUnit.Framework` with `[Test]`, `[TestCase]` and `Assert.That`. Reuse `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`), `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` and `FoundationLayout.ExternalReferences` in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. The existing assemblies provide Unity's built-in Editor and engine references. The typed audit needs no Unity API calls, CLI parsing, serialization, schema or source parsing, or file I/O.

## Dependencies

- The PR-014ZH plan row has no explicit predecessor. Reuse the existing Tests.Editor and UTF infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/MasteryOpportunityAudit.cs`
- `Assets/_Sandspire/Editor/MasteryOpportunityAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/MasteryOpportunityAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/MasteryOpportunityAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Tower targets | `AuthoredCounts_ApplyInclusiveTowerTargets` checks exact, above-target and one-below counts for all four towers. | `MasteryOpportunityAuditTests.cs` EditMode results | GDD §10.2 threshold contract |
| Independent routes | `SeparateRoutes_ReportOnlyTheirOwnShortfalls` verifies that a surplus route cannot offset a deficient route in the same tower and that reused route IDs across towers remain distinct. | `MasteryOpportunityAuditTests.cs` EditMode results | Tower and route identity contract |
| Missing counts | `MissingCounts_ReportMissingAndKeepZeroDistinct` checks missing findings for each supported tower and confirms zero is an insufficient count. Verify finding fields and stable input order. | `MasteryOpportunityAuditTests.cs` EditMode results | Route diagnostics contract |
| Other towers | `UnsupportedTower_IsOutsideAuditScope` verifies that a record from another tower yields no finding. | `MasteryOpportunityAuditTests.cs` EditMode results | Supported tower contract |
| Editor assembly and metadata | Both scripts compile in their existing Editor assemblies and each companion has two lines and a distinct fresh GUID. | GATE Compile and metadata inspection | New Editor scripts and metadata, existing assembly contract |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. In the authorized Unity environment, run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful import and compilation, zero new warnings, passing inherited cases and fresh EditMode results for the exact candidate SHA with every named case discovered and passing.
- Implement `AuthoredCounts_ApplyInclusiveTowerTargets`, `SeparateRoutes_ReportOnlyTheirOwnShortfalls`, `MissingCounts_ReportMissingAndKeepZeroDistinct` and `UnsupportedTower_IsOutsideAuditScope` under those exact names per Lessons item 15. Use self-contained fixtures and run every case without skips or environment gates. Cover silent diagnostic errors and the essential threshold and route cases under Architecture §10.1.
- Require human visual acceptance for any appearance or feel change, with screenshot or video evidence. Visual acceptance and Android evidence are inapplicable to this in-memory Editor audit.
- Report changed files, commands and actual results, test counts and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/MasteryOpportunityAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/MasteryOpportunityAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/MasteryOpportunityAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/MasteryOpportunityAuditTests.cs.meta` | +2 -0 | budget 2

Use the pinned Unity 6000.6.10f1 (40e81493c67d) and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency through the existing references. Package and lock edits are excluded. Create standard two-line companions containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZH consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy edit quota for this row. If a new edge is required, report the source, target, consuming row, prerequisite and proposed quota to the controller before any out-of-slot edit. The controller must revise the reservation to cover the allowlist, regenerated outputs and refreshed fingerprints together.

Architecture §1 caps Editor tool files at 350 lines, Unity adapter files at 250 lines and C# test files at 400 lines. Keep methods to 40 lines and four parameters, each file to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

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
