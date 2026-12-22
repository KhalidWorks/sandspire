# PR-014ZAG — Rooms / Editor

<!-- Controller spec SHA-256: 50bda9fb8c6b9abcf221cc20b38065e1fc44606c8411689bea93ecb7782d998b -->

Foundation · Gate `phase.contracts` · Writer Terra 6.2 · Plan estimates 120 code lines and 105 test lines.

## Scope

Implement `StoryShardRouteAudit` for GDD §5.4. Players must be able to obtain every required story shard by choosing the Oasis Route after a fork. For one segment, accept three in-memory collections supplied by the caller: required story shard IDs, IDs obtainable on the Oasis Route, and IDs obtainable on the risky Shard Route. Return the set of required IDs absent from the Oasis collection as a distinct list in ordinal order. A required ID absent from both routes is also missing from Oasis. Optional collectibles are outside the required set. Accept empty collections and leave the supplied facts intact.

Follow the stable ID and content authority rules in `docs/CONTRACTS.md` (ADR-0001) §§2–3 and the Editor boundary in Architecture §3. Compare IDs ordinally and case-sensitively. The caller owns progression and reachability facts. Exclude route graph traversal, content discovery and authoring, room generation, progression mutation, reward and balance changes, runtime integration, save formats, scenes, visuals, package changes, cloud CI and workflows.

Use .NET BCL `IEnumerable<T>`, `StringComparer.Ordinal`, and LINQ `Enumerable.Except`, `Enumerable.OrderBy` and `Enumerable.ToArray` for the set difference and deterministic result. Use UTF's bundled NUnit `TestAttribute`, `Assert.That`, `Is.Empty` and `Is.EqualTo` for ordinary EditMode cases. Reuse the `Sandspire.Editor` and `Sandspire.Tests.Editor` assemblies in their existing asmdefs at `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef` and `Assets/_Sandspire/Tests/Editor/Sandspire.Tests.Editor.asmdef`. Reuse `Invoke-EditMode` in `tools/build/build.ps1` for Unity verification. The route policy belongs in the new audit.

## Dependencies

- The PR-014ZAG plan row declares no explicit predecessor. It relies on the existing Editor and Tests.Editor assemblies, the pinned UTF package, and GDD §5.4.

## Allowed paths

- `Assets/_Sandspire/Editor/StoryShardRouteAudit.cs`
- `Assets/_Sandspire/Editor/StoryShardRouteAudit.cs.meta`
- `Assets/_Sandspire/Tests/Editor/StoryShardRouteAuditTests.cs`
- `Assets/_Sandspire/Tests/Editor/StoryShardRouteAuditTests.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)
- UTF — Unity Test Framework

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Shared required shard | `RequiredShardOnBothRoutes_IsNotReported` returns an empty result when the required shard is obtainable on both routes. | EditMode XML for `StoryShardRouteAuditTests` | Oasis reachability contract |
| Required risky-only shard | `RequiredShardOnRiskyRouteOnly_IsReported` returns exactly that shard's ID when Oasis supplies the other required shard. | EditMode XML for `StoryShardRouteAuditTests` | Story progression contract |
| Optional risky-only collectible | `OptionalCollectibleOnRiskyRouteOnly_IsNotReported` returns an empty result when Oasis covers all required IDs and the risky route also offers an optional collectible. | EditMode XML for `StoryShardRouteAuditTests` | Optional collectible contract |
| Editor boundary and metadata | The audit uses supplied in-memory facts within the existing Editor assembly graph. Both new scripts have standard two-line companions with fresh unique GUIDs. | GATE source, assembly graph and metadata inspection | Two Editor script assets and the audit input and output contracts |
| Appearance and feel at playable integration | pending human playtest | pending human playtest | First playable integration of the post-fork routes |

## Tests

- Following Architecture §10.1, implement `RequiredShardOnBothRoutes_IsNotReported`, `RequiredShardOnRiskyRouteOnly_IsReported` and `OptionalCollectibleOnRiskyRouteOnly_IsNotReported` exactly as named in `Assets/_Sandspire/Tests/Editor/StoryShardRouteAuditTests.cs`. Use self-contained fixture IDs and ordinary NUnit EditMode discovery. Expect every named case to pass, with no skips, environment gates or timed waits.
- The writer runs `git diff --check`, `python tools/ci/check_asmdef_deps.py .`, `python tools/ci/check_generated.py` and `python tools/ci/run_all.py` in the sandbox. Expect clean diff, assembly and generated inventory checks and `ALL: PASS`. Derive expected check counts from the runner's checks list. If a separately authorized change alters that list, update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The controller owns GATE verification and Unity acceptance. Run `pwsh -File tools/build/build.ps1 -Mode Tests` through the authorized Unity environment. Expect clean compilation, zero new warnings and a passing ordinary EditMode suite, with fresh XML and an Editor log for the exact candidate showing every named case discovered and passed.
- Require human visual acceptance for appearance and hands-on acceptance for feel when playable integration exposes the post-fork choices. Check that both gates are visually clear, try each route and verify Oasis supports required story progression. Capture a screenshot or video for visual changes. Android build evidence is inapplicable to this Editor-only foundation slice.
- Report the changed files, additions and deletions, commands and actual outputs, test counts, results, durations, and remaining issues. The controller inserts Evidence after spec preparation and owns reviews, reviewed SHAs and merging.

## Limits

- `Assets/_Sandspire/Editor/StoryShardRouteAudit.cs` | +118 -0 | budget 118
- `Assets/_Sandspire/Editor/StoryShardRouteAudit.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Tests/Editor/StoryShardRouteAuditTests.cs` | +103 -0 | budget 103
- `Assets/_Sandspire/Tests/Editor/StoryShardRouteAuditTests.cs.meta` | +2 -0 | budget 2

Use C# 9 block-scoped namespaces and Unity 6000.6.10f1 (40e81493c67d), with built-in `com.unity.test-framework` 1.8.0 and locked `com.unity.ext.nunit` 2.1.0 in Tests.Editor. Unity built-ins are permitted within existing assembly permissions. Use Unity's standard script import metadata format with exactly `fileFormatVersion: 2` and a `guid:` line for each new script, preserving existing GUIDs. The audit requires only BCL APIs. CLI parsing, serialization, structural validation, source parsing and file I/O are outside the evaluator. Reuse existing verification tooling. Migrations and generated-output changes are both zero.

Reuse the existing `Sandspire.Tests.Editor` → `Sandspire.Editor` edge. PR-014ZAG has a quota of zero new internal test edges and zero reference-change lines. Record internal test references and their quotas, including newly discovered edges, in `TestAssemblyReferenceAllowlist.Entries` in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. Keep external references in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If a new edge is discovered, report the consumer, target, consuming row and quota to the controller for a revised reservation before changing references. Any authorized revision must account for the PR-006E policy, regenerated outputs and their fingerprints.

Architecture §1 ceilings are 350 lines for the Editor logic file and 400 for the test file. Each function has at most 40 lines and four parameters. Nesting depth is at most three, with cyclomatic complexity at most 10 and cognitive complexity at most 15. Apply the other Architecture §1 type limits and the tighter per-file budgets above. Count added plus deleted lines across source, tests, metadata and the verified controller-rendered task spec toward the 800-changed-line PR cap. Count binary or mode-only changes as zero lines. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Stop for slicing if the delivery exceeds the PR cap.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the delivery to remove both scripts and their companions together. Run `git diff --check` and `python tools/ci/run_all.py` and expect a clean diff check and `ALL: PASS`. The controller verifies compilation and the remaining EditMode suite through the authorized Unity environment.
