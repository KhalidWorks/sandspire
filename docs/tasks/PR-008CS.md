# PR-008CS — CI

<!-- Controller spec SHA-256: f1845cbc097a6106960ea881158ae123322be91faf923ab3ebf5f766ce7d7b2c -->

## Scope

Foundation CI under the plan's `phase.contracts` gate. Writer Claude. Plan estimates are 550 changed implementation and documentation lines and 85 changed test lines. Apply GDD §§14.2, 14.4, 14.9 and 14.12, Architecture §§1, 3, 9 and 10.1, ADR-0001 in `docs/CONTRACTS.md` §1 and decision 6, and ADR-0005 for package namespace enforcement.

Keep reference-backed analysis strict. In GitHub Actions with no Unity engine metadata in the effective references, report and count each distinct incomplete Unity binding admitted by a narrow classifier. Apply it only to active compiler diagnostics in sources resolved to `Sandspire.Gameplay.Unity`, including asmref-owned sources. Require a specific compiler diagnostic kind and local syntax or semantic evidence tying the failure to a known missing Unity API or a directly dependent binding. Ambiguous cases remain fatal. A Unity import, filename, diagnostic ID or enclosing declaration alone is insufficient. Keep every available binding under the existing rules and keep unrelated compiler errors fatal even alongside a classified gap. Explicitly configured, partially available, or invalid Unity metadata must never hide errors in a reference-backed run.

Reuse `Analysis.Assembly` in `tools/analyzer/Analysis.cs`, `Determinism.Check`, `References`, `RuntimeReferences`, `CheckTree` and `IsUnchangedRelocation` in `tools/analyzer/Determinism.cs`, `DeterminismSymbols.Banned` in `tools/analyzer/DeterminismSymbols.cs`, `Boundaries.Check` and `PackageNamespaces.Check` in their existing analyzer files. Use the pinned Roslyn APIs `CSharpSyntaxTree.ParseText`, `CSharpCompilation`, `SemanticModel.GetDiagnostics`, `GetSymbolInfo`, `GetTypeInfo`, `GetOperation` and `MetadataReference` for parsing, binding, diagnostics and fixtures. Use .NET BCL `Environment.GetEnvironmentVariable`, `Path`, `Directory`, `File`, `StringComparer.Ordinal` and LINQ for configuration, safe fixture I/O, sorting and counting. Reuse existing CLI and asmdef parsing. Engine types such as `UnityEngine.MonoBehaviour` are approved Unity built-ins for binding evidence. The analyzer consumes their metadata through its existing loader.

Preserve the PR-008B fingerprint exception, PR-008CP startup-reader exception, and PR-008C startup contract. Exclude gameplay code, assets, scenes, save formats, generated files, package and baseline edits, cloud CI and workflows.

## Dependencies

- PR-008C supplies the post-extraction startup sources and inherits the existing determinism exceptions.

## Allowed paths

- `tools/analyzer/Program.cs`
- `tools/analyzer/Determinism.cs`
- `tools/analyzer/MissingUnity.cs`
- `tools/analyzer/UnityApiNames.cs`
- `tools/analyzer/README.md`
- `tools/analyzer/tests/DeterminismTests.cs`

## Allowed libraries
- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Missing Unity metadata | `MissingUnityReferences` verifies that only positively classified Gameplay.Unity gaps produce nonfatal diagnostics and a separate accurate count, with stable ordering and physical locations. | `tools/analyzer/tests/DeterminismTests.cs` | Analyzer diagnostics and exit status |
| Strict and mixed cases | `MissingUnityReferences` verifies strict behavior with metadata and outside Actions, fatal unrelated errors in the same source and in pure owners, and fatal violations from available symbols in the no-metadata run. | `tools/analyzer/tests/DeterminismTests.cs` | Contracts §1 enforcement and compiler errors |
| Independent checks | `MissingUnityReferences` verifies that assembly boundary and package violations still fail in the presence of classified gaps. | `tools/analyzer/tests/DeterminismTests.cs` | Assembly and package ownership contracts |
| Aggregate verification | The aggregate passes in both reference configurations on clean sources, reports incomplete binding separately in the metadata-free Actions configuration, and reports zero incomplete bindings in the reference-backed configuration. | Sandbox aggregate logs and GATE | Repository check contract |
| Appearance and feel | pending human playtest | pending human playtest | Ascent appearance and feel under the existing ADR-0006 phone comparison |

## Tests

- Add and run `MissingUnityReferences` in the existing determinism runner with self-contained sources and explicit reference fixtures. Exercise an asmref-owned Gameplay adapter, a recognized Unity type and dependent use, an unknown type or member near that use, an unrelated error in the same file, a pure-owner error, and a bound forbidden BCL use. Assert findings and CLI exit status for clean, incomplete-only and mixed runs. Exercise strict mode with a fixture Unity module and with Actions disabled. Verify independent boundary and package failures. Reuse `DeterminismTests.AnalyzerExit` and `Check` plus the existing in-memory metadata fixture approach. Isolate and restore process configuration. Keep every existing assertion and discovery path active.
- Run `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode` and `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore`. Expect all analyzer assertions to pass without skips.
- Run `GITHUB_ACTIONS=true SANDSPIRE_ANALYZER_REFERENCES='' python tools/ci/run_all.py` locally with an effective BCL-only reference list. Run `python tools/ci/run_all.py` again with Actions mode unset and `SANDSPIRE_ANALYZER_REFERENCES` set to the absolute, OS path separator-delimited paths for the approved pinned Unity engine metadata and required approved dependency DLLs. Expect exit 0 and `ALL: PASS` in both configurations, with the binding counts above. Record the effective reference configuration for each run.
- Derive expected check counts from the existing checks list. Any runner check-list change requires separate authorization, updates to both aggregate tests and local runs of `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py`.
- Follow Architecture §10.1 by testing silent enforcement failures and retaining existing essential gameplay cases. Require human visual acceptance for appearance and feel through the existing ADR-0006 comparison. The analyzer slot adds no Unity or Android build requirement. The writer runs applicable sandbox checks. The controller owns GATE verification, including Unity acceptance when required, and inserts Evidence after specification.

## Limits

- `tools/analyzer/Program.cs` | +25 -10 | budget 35
- `tools/analyzer/Determinism.cs` | +85 -25 | budget 110
- `tools/analyzer/MissingUnity.cs` | +285 -0 | budget 285
- `tools/analyzer/UnityApiNames.cs` | +95 -0 | budget 95
- `tools/analyzer/README.md` | +20 -5 | budget 25
- `tools/analyzer/tests/DeterminismTests.cs` | +44 -41 | budget 85

Use the existing analyzer SDK 10.0.404 pinned by `global.json` and Microsoft.CodeAnalysis.CSharp 5.9.0 pinned by `tools/analyzer/Analyzer.csproj` and `tools/analyzer/packages.lock.json`. Reuse that analyzer dependency under its existing approval. Use Unity metadata through the existing staged or configured paths and BCL APIs for generic work. Keep dependency and toolchain pins fixed. Document the classifier and reporting limits in the analyzer README.

Internal Unity test assembly edges and quotas for this slot are zero. Record internal test references and quotas, including newly discovered edges, in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. Keep external references in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If an edge is discovered, route it to the controller for an authorized allocation before editing, with the PR-006E dependency and applicable regeneration and fingerprint scope. This slot has no migrations, generated outputs or Unity metadata changes.

Apply Architecture §1 limits of 350 lines per analyzer logic file, 400 per C# test file, and 40 per function. Apply the remaining §1 member, nesting and complexity limits. Fit test edits by reusing fixture setup while retaining every existing case. Count added and deleted lines, with zero for binary and mode-only changes. The 800-changed-line cap includes code, tests, documentation and the verified controller-rendered spec. The controller calculates the spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report `needs slicing` if the caps cannot be met.

Use every named test exactly as written under Lessons item 15. Report files, additions and deletions, commands, actual results, assertion counts, durations and remaining issues. The controller owns reviews, reviewed SHAs and merging.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the modified analyzer files and tests to the PR-008C base and remove the two new analyzer sources. Rerun the locked analyzer suite and both aggregate reference configurations. Expect the original strict diagnostics and exit status, including fatal unresolved Unity bindings in the metadata-free configuration where they occur.
