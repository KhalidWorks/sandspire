# PR-008CP — CI

<!-- Controller spec SHA-256: aba1979c9472c761069d38ecc65d1d63934aef83c05c6de7186c932590101a29 -->

## Scope

Foundation CI prerequisite for PR-008C under the plan's `phase.contracts` gate. Writer Sol 6.2. Plan estimates are 50 changed implementation and documentation lines and 100 changed test lines.

Apply GDD §§14.1–14.2, 14.4, 14.9 and 14.12, Architecture §§1, 3, 7, 9 and 10.1, and ADR-0001 in `docs/CONTRACTS.md` §1 and decision 6. Keep startup stamp I/O outside simulation and preserve the threading ban in simulation. PR-008B's exact path, owner and normalized source fingerprints govern the existing relocation allowance.

Suppress only the threading diagnostic for the ordinary `using System.Threading.Tasks;` import in `Assets/_Sandspire/Runtime/Gameplay.Unity/Build/BuildShaReader.cs` owned by `Sandspire.Gameplay.Unity` and for references there to the BCL type `System.Threading.Tasks.Task<T>` within the top-level static `Sandspire.Gameplay.Unity.Build.BuildShaReader` type. Check the exact repository-relative path, resolved owner and declared type. Scope the import to the reader's declaration context and keep other declarations in the file under ordinary rules. Keep alias, static and global imports, nongeneric Task, Task members (including inherited and instance members) and all other threading symbols prohibited. Qualified generic type spelling may exempt only the qualifiers needed to spell that permitted type. Keep type arguments and every unrelated determinism check active, including compiler errors and inactive-source or dynamic findings.

Reuse `Analysis.Assembly` in `tools/analyzer/Analysis.cs`, `Determinism.Check`, `CheckTree` and `IsUnchangedRelocation` in `tools/analyzer/Determinism.cs`, and `DeterminismSymbols.Banned` and `HashUse` in `tools/analyzer/DeterminismSymbols.cs`. Use the existing Roslyn `CSharpSyntaxTree.ParseText`, `SemanticModel.GetSymbolInfo`, `GetDeclaredSymbol`, syntax nodes and symbol identity for parsing, binding and declaration checks. Use .NET BCL `Path.GetRelativePath`, ordinal string comparison, `Directory.CreateDirectory` and `File.ReadAllText` / `File.WriteAllText` for paths and temporary fixture I/O. Reuse `WriteRelocation`, `Check` and `Determinism.RuntimeReferences` for analyzer fixtures. Unity built-ins are permitted and no Unity runtime API additions are needed. Keep CLI parsing and serialization in the existing harness.

Document the startup adapter boundary and remaining determinism rules in the analyzer README. Exclude the PR-008C runtime reader and logger changes, Unity assets, scenes, save formats, manifests, generated outputs, baseline changes, cloud CI and workflows.

## Dependencies

- PR-008B supplies relocated sources, their fingerprint policy, and the existing regression suite.

## Allowed paths

- `tools/analyzer/Determinism.cs`
- `tools/analyzer/README.md`
- `tools/analyzer/tests/DeterminismTests.cs`

## Allowed libraries
- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Startup adapter | `StartupReader` accepts the ordinary import and generic BCL Task type under the exact path, owner and static type. | `tools/analyzer/tests/DeterminismTests.cs` | Startup I/O analyzer contract |
| Identity boundary | `StartupReader` rejects the same Task uses in simulation and other Gameplay sources, and rejects wrong owner, wrong type, nesting and nonstatic variants. | `tools/analyzer/tests/DeterminismTests.cs` | Simulation and Gameplay.Unity determinism |
| Remaining checks | `StartupReader` proves forbidden Task members, nongeneric Task, other threading symbols and alternate imports still produce DET001. It also checks unrelated DET001 and DET002, DET003, DET900 and DET901 in the reader. | `tools/analyzer/tests/DeterminismTests.cs` | Determinism diagnostic contract |
| Relocations | `RelocatedSources` preserves the pinned fixture and unchanged, new, copied, edited and pure-owner cases. | `tools/analyzer/tests/DeterminismTests.cs` | PR-008B relocation contract |
| Documentation | README records the exact reader identity, startup-only boundary, permitted usages and active checks. | `tools/analyzer/README.md`, Simulation determinism | Analyzer usage contract |
| Verification | Locked analyzer regressions and aggregate checks exit successfully. | Local sandbox logs and controller GATE | Repository check contract |
| Appearance and feel | pending human playtest | pending human playtest | Ascent look and feel under the PR-008C phone comparison in ADR-0006 |

## Tests

- Run `StartupReader` from the existing determinism test runner. Use self-contained fixtures and assert the expected rules at the relevant source uses. Require zero findings for the clean reader and real DET001 findings for the matched negative cases, without relying on compiler errors to prove prohibition. Include the same path with a pure asmdef and an alternate Gameplay path with the same reader declaration. Exercise a second declaration at the exact path, invalid import forms, member access and a forbidden type argument.
- Keep `RelocatedSources` and its PR-008B fingerprint inputs. Preserve all existing cases, including the package namespace relocation regressions. Keep the pinned logger fixture reproducible after PR-008C changes the live logger by using its PR-008B text in the existing test file.
- Run `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode` then `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore`. Expect successful locked restore and all existing and new assertions to pass.
- Run `python tools/ci/run_all.py`. Expect exit 0 and `ALL: PASS`. Derive expected check counts from the existing checks list and executed assertions. Any future runner-list change requires its own authorized scope, updates to both aggregate tests, and local runs of `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py`.
- Follow Architecture §10.1 by testing silent analyzer failures and retaining essential gameplay coverage in the existing suites. Require human visual acceptance for appearance and feel through ADR-0006's PR-008C phone comparison. This analyzer slot requires neither a Unity run nor an Android build. The writer runs applicable sandbox checks. The controller owns GATE, including any required Unity acceptance, and inserts Evidence after specification.

## Limits

- `tools/analyzer/Determinism.cs` | +39 -3 | budget 42
- `tools/analyzer/README.md` | +8 -0 | budget 8
- `tools/analyzer/tests/DeterminismTests.cs` | +96 -4 | budget 100

The existing analyzer project already uses .NET SDK 10.0.404 from `global.json` and Microsoft.CodeAnalysis.CSharp 5.9.0 from `tools/analyzer/packages.lock.json`. Reuse those existing analyzer APIs under the locked contract. Keep package references, lockfiles and toolchain pins fixed. Use BCL facilities for generic work and preserve the existing analyzer harness.

Internal Unity test edges and quota for PR-008CP are zero. Internal test assembly references and per-assembly quotas, including newly discovered edges, belong in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. External references belong in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If an edge is discovered, route its allocation through the controller before editing outside this slot, accounting for PR-006E and any regeneration and fingerprint updates in the authorized scope. This slot has no migrations, generated output or Unity metadata.

Apply Architecture §1 limits of 350 lines for analyzer logic, 400 for C# tests and 300 for contract documentation. Functions have a 40-line cap, up to four parameters, nesting depth three and cyclomatic and cognitive caps of 10 and 15. Apply the remaining §1 type and member limits. Count additions plus deletions, using zero lines for binary or mode-only changes. The 800-changed-line PR cap covers code, tests, documentation and the verified controller-rendered task spec. The controller calculates the spec contribution and GATE verifies pinned content and exempts it from the separate 20-changed-line plan allowance. Report `needs slicing` if the limits cannot be met.

Delivery report includes changed files, additions and deletions, commands, actual results, assertion counts, duration and remaining issues. Apply Lessons §15 to all named tests with exact spelling and casing. The controller owns reviews, reviewed SHAs and merging.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the three implementation files to their PR-008B base versions together. Re-run the locked analyzer suite and `python tools/ci/run_all.py` and verify the original relocation behavior. Coordinate rollback with the controller if PR-008C already uses the exception.
