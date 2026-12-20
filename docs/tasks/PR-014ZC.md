# PR-014ZC — UI / Editor

<!-- Controller spec SHA-256: e6c665b454b5510af591556d075f93e2a3cb624d323ca5f69d8fddb604e2ad33 -->

Foundation (`phase.contracts`) · GATE Fast Checks, Compile and EditMode · Writer Terra 6.2 · Plan estimates 105 code and 105 tests.

## Scope

Implement a read-only `DeviceSettingAvailabilityAudit` in `Sandspire.Editor` for GDD §11.9. Its in-memory contract accepts typed, caller-supplied records identifying each option and carrying its kind, device support, visibility, enabled state and presence of an unavailable indicator. Treat the enabled state as a presentation concern only for visible records. For each visible unsupported vibration or 60 FPS option, report an enabled-option finding if enabled and a missing-indicator finding if the indicator is absent. Report both when both apply. Hidden options, supported options and other kinds pass this audit. A visible unsupported option passes when disabled and marked unavailable. Return findings in input order with the supplied record identity and a distinct reason for each violation, with the enabled finding first if both apply.

Follow Architecture §§3, 9 and 10.1 and the assembly ownership boundaries in `docs/CONTRACTS.md` and ADR-0001. The audit consumes support and presentation facts supplied by its caller. Device capability detection, live UI inspection, settings or localization changes, scene and asset edits beyond the reserved scripts and metadata, save formats, migrations, gameplay, cloud CI and workflow changes are outside scope.

Use the Unity Editor runtime’s .NET BCL `IReadOnlyList<T>` and `List<T>` for typed input and ordered findings, and UTF’s `NUnit.Framework` APIs `[TestCase]`, `Assert.That` and NUnit constraints for assertions. Reuse the existing `Sandspire.Tests.Editor` assembly in `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`, its existing Editor edge in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` (`TestAssemblyReferenceAllowlist.Entries`) and UTF wiring in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs` (`FoundationLayout.ExternalReferences`).

## Dependencies

- The PR-014ZC plan row declares no predecessor PRs. The base revision supplies the Editor assembly, the existing test edge and the pinned UTF wiring.

## Allowed paths

- `Assets/_Sandspire/Editor/DeviceSettingAvailabilityAudit.cs`
- `Assets/_Sandspire/Editor/DeviceSettingAvailabilityAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/DeviceSettingAvailabilityAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/DeviceSettingAvailabilityAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Hidden unsupported options | `HiddenUnsupportedOption_ReportsNoFindings` verifies hidden vibration and 60 FPS records pass without an indicator. | `DeviceSettingAvailabilityAuditTests.cs` EditMode results | Audit visibility contract |
| Disabled and labeled | `VisibleDisabledLabeledUnsupportedOption_ReportsNoFindings` verifies the compliant visible state for both kinds. | `DeviceSettingAvailabilityAuditTests.cs` EditMode results | Audit unavailable-indicator contract |
| Incorrectly enabled | `VisibleEnabledUnsupportedOption_ReportsEnabledFinding` verifies the option identity and reason even when the unavailable indicator is present. | `DeviceSettingAvailabilityAuditTests.cs` EditMode results | Audit enabled-state and finding identity contracts |
| Missing indicator | `VisibleUnlabeledUnsupportedOption_ReportsMissingIndicator` verifies a disabled record still needs an indicator. `VisibleEnabledUnlabeledUnsupportedOption_ReportsBothFindings` verifies both reasons are returned for one record. | `DeviceSettingAvailabilityAuditTests.cs` EditMode results | Audit finding completeness contract |
| Out-of-scope records | `SupportedOrUnrelatedOption_ReportsNoFindings` verifies supported options and other kinds pass. | `DeviceSettingAvailabilityAuditTests.cs` EditMode results | Audit option scope contract |
| Editor boundary and metadata | Both scripts compile in the existing Editor assemblies and each companion has a distinct fresh GUID. | GATE Compile and metadata inspection | New Editor scripts and metadata |

## Tests

- Implement `HiddenUnsupportedOption_ReportsNoFindings`, `VisibleDisabledLabeledUnsupportedOption_ReportsNoFindings`, `VisibleEnabledUnsupportedOption_ReportsEnabledFinding`, `VisibleUnlabeledUnsupportedOption_ReportsMissingIndicator`, `VisibleEnabledUnlabeledUnsupportedOption_ReportsBothFindings` and `SupportedOrUnrelatedOption_ReportsNoFindings` under these exact names per Lessons item 15. Use self-contained fixtures and exercise both audited option kinds. Cover silent audit failures under Architecture §10.1. Gameplay cases are inapplicable to this Editor-only audit.
- The writer runs applicable sandbox checks, including `git diff --check` and `python tools/ci/run_all.py`. Expect a clean whitespace check, exit 0 and `ALL: PASS`. Derive expected check counts from the runner’s checks list.
- The controller owns GATE verification and Unity acceptance under Architecture §9 and `docs/ADR/hosted-unity-editmode.md`. Run `pwsh -File tools/build/build.ps1 -Mode Tests` in the authorized Unity environment. Expect successful compilation and a passing EditMode suite with all named audit tests discovered and passing in fresh results tied to the candidate SHA.
- Changes to appearance or feel require human visual acceptance with a screenshot or video. Visual acceptance and Android build evidence are inapplicable to this in-memory audit.
- Report changed files, commands and actual outputs, test counts, results and durations, additions and deletions, and remaining issues. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/DeviceSettingAvailabilityAudit.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Editor/DeviceSettingAvailabilityAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/DeviceSettingAvailabilityAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/DeviceSettingAvailabilityAuditTests.cs.meta` | +2 -0 | budget 2

Use Unity 6000.6.10f1 (40e81493c67d) from `ProjectSettings/ProjectVersion.txt` and the built-in `com.unity.test-framework@1.8.0` with its built-in `com.unity.ext.nunit@2.1.0` dependency from `Packages/packages-lock.json`, through existing references. Unity’s built-in Editor and engine APIs are available through the existing assemblies. The audit itself needs only C# and the BCL. CLI parsing, serialization, generic schema validation, source parsing and file I/O are outside the typed input contract. Use approved built-ins for generic operations. Package and lock changes are excluded.

Each new script requires a standard two-line companion containing `fileFormatVersion: 2` and `guid: <fresh unique 32-character lowercase hexadecimal GUID>`. Preserve existing GUIDs. This slot has zero migrations and generated output changes.

Keep internal test assembly references and their quotas in `TestAssemblyReferenceAllowlist.cs`, including newly discovered edges. Keep external references in `FoundationLayout.cs`. PR-014ZC uses the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge with a zero-line policy change quota. If a new internal edge is discovered, give the controller the source, target, consuming row, plan dependency and proposed quota for a revised reservation covering the allowlist, regenerated outputs and updated fingerprints before editing outside the slot.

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
