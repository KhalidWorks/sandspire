# PR-006EAAA — Foundation

<!-- Controller spec SHA-256: ab267c9947988275f62bd65c7983337cea124fb8044dbc10b3bc6c7c6cb7d9c1 -->

## Scope

Foundation phase (`foundation`), plan row PR-006EAAA. Writer Terra 6.2. Gate is Fast Checks with controller-owned Unity EditMode evidence. Implement the shared source for direct internal test assembly reference policy and its Unity companion in `Sandspire.Editor`.

GDD §§14.4, 14.9 and 14.12 (ARCH-01 and ARCH-08) govern assembly dependencies and verification. Architecture §§3, 9 and 10.1 govern graph ownership, delivery and test selection. The [unified contracts](../CONTRACTS.md) (ADR-0001, including the approved Foundation dependency rule) remain intact. The accepted [test assembly references ADR](../ADR/ADR-test-assembly-references.md) defines the baseline. Use the C# 9 block-scoped namespace `Sandspire.Editor.Generators` under the [namespace ADR](../ADR/ADR-csharp9-block-namespaces.md).

Deliver [TestAssemblyReferenceAllowlist.cs](../../Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs) and [TestAssemblyReferenceAllowlist.cs.meta](../../Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta). The source defines a data-only contract for the future Python checker and `FoundationChecks.CheckGraph` consumers. Use one named C# tuple-array initializer called `Entries` with one tuple per line in the form `("sourceAssembly", "targetAssembly", "consumingRow", 35, "baselineRow"),`. Use literal full assembly names, literal row IDs and a decimal integer for the quota. Both consumers use ordinal, case-sensitive membership keyed by the source and target pair, which must be unique. Row IDs and quota are attribution metadata. The Python consumer reads the initializer from the candidate-root source as UTF-8, and the C# consumer reads the same typed data. Use an empty baseline-row string for future edges outside the original baseline.

| Source assembly | Target assembly | Consuming row | Shared source quota | Original baseline |
| --- | --- | --- | --- | --- |
| Sandspire.Tests.Core | Sandspire.Foundation | PR-006EAAA | 35 lines shared | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Foundation | PR-006EAAA | 35 lines shared | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Gameplay.Unity | PR-006EAAA | 35 lines shared | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Foundation | PR-006EAAA | 35 lines shared | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Editor | PR-006EAAA | 35 lines shared | PR-006EAA |

Future consuming rows record every new internal edge, including newly discovered edges, with the consuming row and its source quota in this file. Coordinate plan reservations, dependencies and quotas with the controller per Architecture §9. Each consuming row owns generation, fingerprints and Unity companions for edges it activates. External references stay in `FoundationLayout.cs`.

Consumer activation, changes to actual graph edges, asmdefs, asmrefs, generated outputs and fingerprints, existing GUIDs, `FoundationLayout.cs`, `FoundationChecks.CheckGraph`, the runner, packages, Unity settings, cloud CI and workflows are outside this row. Generated outputs added, modified or deleted for this row are zero, including generated companions. The new source companion is part of the delivery. Scene, save format, gameplay, appearance and feel changes are outside scope.

## Dependencies

- PR-004A
- PR-006DB

## Allowed paths
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Shared policy format | Inspect the single typed initializer for the documented literal format, unique source-target pairs and C# 9 block-scoped namespace | [Policy source](../../Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs) | Python and FoundationChecks policy contract |
| Baseline attribution | Match all five entries field by field to the Scope table, including PR-006EAAA ownership, the shared 35-line quota and PR-006EAA provenance | [Policy source](../../Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs) and the Scope table | Internal test assembly policy |
| Editor asset identity | Check the source is in the existing Editor assembly and has a Unity companion with a unique GUID | [Unity companion](../../Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta) and controller Unity EditMode evidence | Editor script and Unity asset identity |
| Delivery boundary | Compare the candidate diff to the base and confirm the only paths are the new source, its companion and this spec | Candidate diff with path status and line totals | Actual assembly graph, generated outputs and fingerprints, existing GUIDs and project configuration |

## Tests

Run from the candidate root.

| Command | Expected result |
| --- | --- |
| `python tools/ci/check_asmdef_deps.py .` | Exit 0. The current assembly graph passes existing dependency rules. |
| `python tools/ci/test_asmdef_deps.py` | Exit 0. All discovered dependency regression tests pass. |
| `python tools/ci/check_generated.py` | Exit 0. Tracked generated outputs match their recorded fingerprints. |
| `python tools/ci/run_all.py` | Exit 0 and `ALL: PASS`. All listed checks and the analyzer checks pass. Derive expected check counts from the runner's checks list and its explicit analyzer stages. |

Architecture §10.1 calls for automated coverage of silent failures and essential gameplay cases. This data-only slice uses existing graph and generated-output checks plus direct inspection of the new policy and companion. The row adds zero tests. Keep existing tests and assertions intact, and preserve exact test identifiers when citing test evidence per [LESSONS item 15](../LESSONS.md). Require human visual acceptance for changes to appearance or feel. Visual acceptance and Android build evidence are inapplicable to this Editor-only data delivery.

Fast Checks uses main's tools. The controller owns Unity EditMode execution and evidence, inserts Evidence after spec authoring, and owns reviews, reviewed SHAs and merging. The implementation handoff records the changed paths, commands, actual outputs and exit statuses, test counts, durations, additions and deletions, and remaining issues.

## Limits

| Path | Line budget |
| --- | --- |
| `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` | 35 changed lines shared across the five baseline edges. Architecture §1 caps C# Editor tools at 350 total lines. |
| `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta` | 5 changed lines. |
| `docs/tasks/PR-006EAAA.md` | At most 760 changed lines when the full 40-line implementation allocation is used. |

Plan estimate is 40 code lines including the companion and 0 test lines. The PR cap is 800 changed lines across code, tests and spec, counting additions and deletions together. Architecture §1 limits functions to 40 lines and 4 parameters, nesting to 3, cyclomatic complexity to 10 and cognitive complexity to 15. Keep at most one public and three nonpublic top-level types per file. The policy requires only data.

Use the locked toolchain and the per-assembly restrictions in Dependencies §§3 and 7. If the allowed libraries plus Unity built-ins and .NET BCL are insufficient, stop and report `NEEDS_LIBRARY: yes`, followed by the unmet need. If the scope exceeds its budget, report `needs slicing`.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the three reserved paths to their pre-row state by reverting the row as a unit. Remove the new policy source and companion together. Confirm the resulting graph, generated outputs, fingerprints and existing GUIDs match the pre-row state. Rerun all four commands in Tests from the restored root.
