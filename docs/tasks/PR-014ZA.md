# PR-014ZA — Art / Editor

<!-- Controller spec SHA-256: 42c0e2d1f961a43b3defc136e25c9fb6aed9da8b6ac398bd97cf36dce9702587 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement a read-only, in-memory audit in `Sandspire.Editor` for supplied asset rights records under GDD §12.9. Check every mandatory field: `asset_id`, `tool_name`, `generation_date`, `plan_at_generation`, `source_reference`, `reference_license`, `output_license`, `attribution_required`, `community_published`, `license_evidence` and `commercial_approval`.

Return findings in input order with the supplied asset ID and exact field names for absent, empty or whitespace-only required values. If an asset ID is itself missing, identify that record by its zero-based input index and report `asset_id` as missing. Use nullable booleans for attribution, community publication and commercial approval. Explicit `false` is present for each of these fields. Flag commercial approval as pending for `false` or absent approval, independently of completeness. An absent approval therefore produces both a missing-field finding and a pending flag.

Follow Architecture §§3 and 9 and the ownership and identifier boundaries of `docs/CONTRACTS.md` (ADR-0001). The contract is limited to record completeness and reporting supplied approval status. License interpretation, evidence authentication, commercial clearance decisions, asset discovery, asset or scene edits beyond the reserved scripts and companions, runtime gameplay, migrations and cloud CI or workflow changes are outside scope.

Use .NET BCL `string.IsNullOrWhiteSpace`, `Nullable<bool>.HasValue`, `IReadOnlyList<T>` and `List<T>` for presence checks and ordered, typed input and findings. Use the pinned UTF's `NUnit.Framework` APIs `[Test]`, `[TestCase]`, `Assert.That` and NUnit constraints. Reuse the test assembly declared in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, the existing Editor edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`), and the UTF wiring in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`). Unity's built-in Editor and engine APIs are available through the existing assemblies. The typed audit needs only C# and BCL APIs. CLI parsing, serialization, generic schema validation, source parsing and file I/O are outside the input contract.

## Dependencies

- PR-006EC — existing Editor test assembly, UTF wiring and assembly reference policy.

## Allowed paths

- `Assets/_Sandspire/Editor/AssetRightsRecordAudit.cs`
- `Assets/_Sandspire/Editor/AssetRightsRecordAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/AssetRightsRecordAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/AssetRightsRecordAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Complete approved record | `CompleteRecord_ReportsNoFindings` verifies that all required fields present and approval true yield no findings. | `AssetRightsRecordAuditTests.cs` EditMode results | Audit completeness and approval contract |
| Missing required values | `MissingRequiredValue_ReportsFieldAndRecord` verifies each mandatory field when absent and blank forms for text fields, including missing `license_evidence`, grouping by asset ID and the index fallback for a missing ID. | `AssetRightsRecordAuditTests.cs` EditMode results | Audit findings contract and asset ID correlation |
| Explicit false and pending approval | `FalseBooleans_ArePresent` verifies that explicit false values yield zero missing fields. `UnapprovedRecord_ReportsPendingApproval` verifies the independent pending flag for false or absent approval and the missing field only for absence. | `AssetRightsRecordAuditTests.cs` EditMode results | Audit boolean presence and approval status contract |
| Editor boundary and metadata | Compile both scripts in the existing Editor assemblies and verify both two-line companions have distinct fresh GUIDs. | GATE Compile and metadata inspection | New Editor scripts and metadata, existing assembly contract |

## Tests

- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect exit 0, a clean whitespace check and `ALL: PASS`. Derive expected check counts from the runner's checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Use the authorized Unity environment with `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect successful compilation and a passing EditMode suite with the specified audit tests discovered and passing in fresh results for the candidate SHA.
- Implement `CompleteRecord_ReportsNoFindings`, `MissingRequiredValue_ReportsFieldAndRecord`, `FalseBooleans_ArePresent` and `UnapprovedRecord_ReportsPendingApproval` under those exact names per Lessons item 15. Use self-contained fixtures, including a mixed batch for record correlation. Cover silent audit failures per Architecture §10.1. Gameplay cases are inapplicable to this Editor-only audit.
- Require human visual acceptance with a screenshot or video for changes to appearance or feel. Visual acceptance and Android build evidence are inapplicable to the in-memory audit.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/AssetRightsRecordAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/AssetRightsRecordAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/AssetRightsRecordAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/AssetRightsRecordAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`, through existing references. Use the pinned runtime's approved built-ins for generic operations. Package and lock changes are excluded.

Use standard two-line companions with `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations and generated output changes.

Internal test assembly references and their quotas belong in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. External references belong in `FoundationLayout.cs`. PR-014ZA consumes the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy change quota. If a new direct internal edge is needed, pause before editing and give the controller the source, target, consuming row, dependency and proposed quota for a revised reservation covering the allowlist, regenerated outputs and updated fingerprints together.

Architecture §1 caps Editor logic at 350 lines per file and C# tests at 400. Use at most 40 lines and four parameters per method, one public and up to three nonpublic top-level types per file, 12 fields per class or 20 for logic-free DTOs or records, five constructor dependencies, 10 public methods per class, nesting depth three, cyclomatic complexity 10, cognitive complexity 15 and three implemented interfaces per class. Use block-scoped namespaces under `docs/ADR/ADR-csharp9-block-namespaces.md`.

The 800-changed-line PR cap counts additions and deletions across code, tests, metadata and the verified controller-rendered task spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. If the delivery exceeds the overall cap, stop for slicing.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the two new scripts and their companions together. Rerun `python tools/ci/run_all.py` and have the controller run `pwsh -File tools/build/build.ps1 -Mode Tests`. Expect all configured checks and the remaining EditMode suite to pass with the reverted fixture absent.
