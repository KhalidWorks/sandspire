# PR-014ZI — Analytics / Editor

<!-- Controller spec SHA-256: 2037354c711735e0ad72f0f3535a52e23d3fbfc1ae5ecc77ae2a02e406747e76 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement a read-only Editor audit of caller-supplied gameplay event field-name inventories under GDD §13.8, using the coarse `device_tier` metadata in §13.7 as the permitted case. Accept in-memory inventories of event types and field names plus an explicit caller map from field names to email, phone or precise location. Match names exactly with ordinal comparison. Apply the same lookup to explicitly mapped aliases and leave unmapped names unflagged. Return deterministic findings identifying the event type, matching field name and mapped category. Keep findings for the same field on different event types attributable to each type.

Follow `docs/CONTRACTS.md` §4 for event ownership and the separation of gameplay publishers from analytics consumers. This Editor contract covers supplied names and categories only. Exclude event values, live telemetry and source discovery, heuristic inference, full schema approval, runtime wiring, collection, storage, transmission, consent and SDK changes, scenes, saves, migrations, generated outputs, cloud CI and workflow changes.

Use the Unity .NET BCL's `IReadOnlyList<T>`, `List<T>`, `Dictionary<TKey,TValue>.TryGetValue` and `StringComparer.Ordinal` for typed inventories, findings and exact lookup. Use pinned UTF through `NUnit.Framework` (`[Test]`, `[TestCase]`, `Assert.That` and NUnit constraints). Reuse `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef` (`Sandspire.Tests.Editor`), `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Built-in UnityEditor and UnityEngine APIs are available through the existing Editor assemblies. The typed audit needs no calls to those APIs and no CLI parsing, serialization, schema engine, source parsing or file I/O.

## Dependencies

- The PR-014ZI plan row declares no explicit predecessor. Reuse the Editor test infrastructure from PR-006EC and the direct Editor edge recorded under PR-006EAAA with baseline PR-006EAA.

## Allowed paths

- `Assets/_Sandspire/Editor/GameplayTelemetryFieldAudit.cs`
- `Assets/_Sandspire/Editor/GameplayTelemetryFieldAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/GameplayTelemetryFieldAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/GameplayTelemetryFieldAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Forbidden names | `MappedForbiddenFields_AreReportedByEventType` covers all three categories and verifies exact findings, including a field shared by two event types. | `GameplayTelemetryFieldAuditTests.cs` EditMode results | Editor privacy findings contract |
| Coarse metadata | `CoarseDeviceTier_IsNotFlagged` verifies that `device_tier` produces no finding when absent from the forbidden map, even alongside a mapped field. | `GameplayTelemetryFieldAuditTests.cs` EditMode results | GDD §13.7 event metadata |
| Explicit aliases | `ExplicitAliases_AreFlaggedOnlyWhenMapped` verifies lookup of a synthetic alias when mapped and its omission when unmapped. Include a similar but distinct synthetic name to exercise ordinal matching. | `GameplayTelemetryFieldAuditTests.cs` EditMode results | Caller mapping contract |
| Name-only inputs | Confirm the API and fixtures contain field names and categories only and that the audit performs no reads of event values. | Implementation and fixture inspection | Editor inventory contract |
| Editor assembly and metadata | Compile in the existing Editor assemblies and verify both two-line companions have distinct fresh GUIDs. | GATE Compile and metadata inspection | Two new Editor scripts and their Unity metadata |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect clean whitespace, exit 0 and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- In the authorized Unity environment the controller runs `pwsh -File tools/build/build.ps1 -Mode Tests` under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Expect successful compilation and a passing EditMode suite with fresh results tied to the candidate SHA. The controller owns GATE verification and Unity acceptance.
- Implement `MappedForbiddenFields_AreReportedByEventType`, `CoarseDeviceTier_IsNotFlagged` and `ExplicitAliases_AreFlaggedOnlyWhenMapped` with these exact names per Lessons item 15. Use self-contained fixtures with synthetic field names, plus the approved `device_tier` name, and run all cases without skips. Cover silent privacy audit failures under Architecture §10.1. Gameplay tests are inapplicable to this Editor audit.
- Require human visual acceptance for appearance and feel changes, supported by a screenshot or video. This audit has no visual or gameplay changes and requires no playtest or Android build evidence.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/GameplayTelemetryFieldAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/GameplayTelemetryFieldAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/GameplayTelemetryFieldAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/GameplayTelemetryFieldAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with built-in `com.unity.ext.nunit@2.1.0` from `Packages/packages-lock.json` through the existing references. Package and lock edits are excluded. Each new meta contains `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>` on separate lines. Preserve existing GUIDs.

Keep internal test assembly references and quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. Reuse the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with zero lines budgeted for policy edits in PR-014ZI. If a new edge is needed, give the controller the source, target, consuming row, dependency and proposed quota for a revised reservation before editing the edge. Include the allowlist, regenerated outputs and fingerprints together in that reservation per Architecture §3 and §9.

Architecture §1 caps Editor logic at 350 lines per file and C# tests at 400. Limit functions to 40 lines and four parameters, files to one public and up to three nonpublic top-level types, fields to 12 per class or 20 in logic-free DTOs or records, constructor dependencies to five, public methods to 10 per class, nesting to three, cyclomatic complexity to 10, cognitive complexity to 15 and implemented interfaces to three per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies the pinned spec and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if delivery exceeds the overall cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert both scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller rerun `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect the configured checks and remaining EditMode suite to pass with the reverted fixture absent.
