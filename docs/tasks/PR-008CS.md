# PR-008CS — CI

<!-- Controller spec SHA-256: 7d9cff8401f7c1d526c4815adeeb15467527a82e8390eb1342d55e7a43bbae73 -->

Foundation phase · Plan gate `phase.contracts` · Writer Claude · Estimate 550 code and 85 test changed lines.

## Dependencies

- PR-008C merged. Use its startup reader and the inherited analyzer behavior as the baseline.

## Scope

Preserve the fast determinism gate for the PR-008C startup adapter on GitHub Actions, where Unity engine metadata is absent. Apply GDD §§14.2, 14.4, 14.9 and 14.12, Architecture §§1, 3, 8–10.1, Contracts §1 (simulation and time), ADR-0005 (dependency gate) and the accepted test assembly reference ADR. Preserve PR-008B's exact relocation fingerprints and PR-008C's narrow startup Task allowance.

- Keep reference-backed runs strict, including runs with partial engine metadata. Enable incomplete binding reporting only for GitHub Actions without Unity engine metadata in the effective compilation. Determine metadata presence from resolved reference identities and use the existing reference selection. Keep invalid reference configuration fatal.
- Classify compiler diagnostics individually and only for source owned by `Sandspire.Gameplay.Unity` through the existing asmdef/asmref lookup. Require a specific compiler diagnostic ID plus syntax and semantic evidence that a missing engine symbol, or a directly dependent receiver or member, caused that diagnostic. Limit recognized roots to the pinned Unity built-in APIs needed by the covered source, including `UnityEngine.Awaitable`, `UnityEngine.Application` and `UnityEngine.Networking.UnityWebRequest` in the startup reader. Require evidence at the affected use, including aliases or inferred receivers when needed. Keep classification fail-closed for ambiguous origins, unknown names, misspellings, package-only gaps and unrelated errors, even beside an eligible diagnostic.
- Emit a distinct nonfatal incomplete-binding diagnostic with repository-relative location, compiler ID and reason. Report its count separately from violations and preserve deterministic ordering and the existing exit contract. Keep syntax, ownership, metrics, package namespaces and all available DET001–DET003 checks active, including on affected trees. Preserve DET900 and fatal DET901 behavior for every unclassified compiler error. Document the reference configurations, output contract and strict rerun procedure.
- Reuse `Program.cs`'s `Main`/ `Run` pipeline, `Determinism.cs`'s `Check`, `References`, `RuntimeReferences` and existing reporting and symbol/operation traversal, `Analysis.cs`'s `Assembly`, `Boundaries.cs`'s `Check`, `PackageNamespaces.cs`'s `Check` and the fixture and assertion code in `tests/DeterminismTests.cs` (all under `tools/analyzer/`). Use the existing pinned Roslyn `CSharpSyntaxTree.ParseText`, `Compilation.GetAssemblyOrModuleSymbol`, `SemanticModel.GetDiagnostics/GetSymbolInfo/GetTypeInfo/GetOperation`, syntax traversal and `Compilation.Emit` for binding and fixtures. Use .NET BCL `Environment.GetEnvironmentVariable`, `Path`, `Directory`, `File`, `MemoryStream`, ordinal comparisons and collections for configuration, I/O and reporting. Reuse current argument and JSON handling. Use Unity built-in symbols as metadata inputs to the analyzer.
- Exclude gameplay, assets, scenes, save formats, asmdefs, package or tool pins, baseline changes, cloud CI and workflows. PR-008CS consumes zero new internal test edges and zero edge-policy lines. Record any newly discovered internal test edge and its consuming-row quota in `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`. Keep external references in `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`. If a new edge is required, stop before expanding the reservation and route it to the controller for plan authorization, including PR-006E, regeneration, GUID preservation and updated fingerprints. No migrations, generated outputs or metadata changes are planned.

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
| Incomplete Unity binding | `MissingUnityReferences` proves that only eligible Gameplay.Unity binding gaps are reported separately and are nonfatal on a clean fixture. | `tools/analyzer/tests/DeterminismTests.cs` and metadata-free aggregate log | Analyzer diagnostics and exit contract |
| Fatal errors retained | `MissingUnityReferences` proves that reference-backed analysis stays strict and that unrelated compiler errors and available forbidden bindings remain fatal when metadata is absent. | `tools/analyzer/tests/DeterminismTests.cs` and reference-backed aggregate log | Determinism and compiler error contracts |
| Boundary and package enforcement | Both reference configurations execute the existing boundary and package namespace checks and preserve their rejection behavior. | Analyzer test executable log and both aggregate logs | Assembly ownership and package contracts |
| Delivery | Both aggregate runs pass and the candidate diff fits the reserved paths and line limits. | GATE and both aggregate logs | Fast-check and delivery contracts |
| Visual acceptance | Appearance and feel are outside the analyzer-only diff. Visual changes require human playtest and capture under separate scope. | Candidate diff | Assets, scenes and save formats are outside scope |

## Tests

- Add and invoke `MissingUnityReferences` from `DeterminismTests.Run`. Use self-contained source and asmdef fixtures with BCL-only references and in-memory Unity metadata. Cover recognized missing engine uses from the startup reader, a directly dependent binding failure, ordinary unresolved names including a near miss, an unrelated compiler error on the affected tree, an equivalent Unity gap in a pure owner and a bound BCL ban on the affected tree. Assert exact eligible findings and count, fatal rules, strict behavior outside the hosted fallback and strict behavior with engine metadata, including an unavailable member with partial metadata. In the reference-backed fixture, assert that a forbidden bound Unity API remains fatal. Retain every existing test and run without skips or environment-gated discovery.
- Run `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode`, then `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore`. Expect exit 0 and PASS, including `MissingUnityReferences` and inherited determinism, boundary and package cases. Architecture §10.1 limits new automation here to silent analyzer failures. Gameplay cases stay in the existing gameplay suites.
- Run `GITHUB_ACTIONS=true SANDSPIRE_ANALYZER_REFERENCES= python tools/ci/run_all.py` from the repository root. An empty override bypasses staged Unity modules. Expect exit 0 and `ALL: PASS`, with separately counted incomplete binding matching the eligible reported diagnostics and no fatal findings.
- Run `GITHUB_ACTIONS=true SANDSPIRE_ANALYZER_REFERENCES="$PR008CS_PINNED_REFERENCES" python tools/ci/run_all.py` with `PR008CS_PINNED_REFERENCES` set to absolute DLL paths from the pinned Unity installation, joined by the OS path separator, including the engine modules needed by Gameplay.Unity. Expect exit 0, `ALL: PASS` and zero incomplete binding. Record the selected metadata provenance and both logs.
- Derive expected runner check counts from the checks list. Runner changes are outside scope. Any separately authorized change to its checks requires updating both aggregate tests and running `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The writer runs applicable sandbox checks and reports the task, scope, candidate SHA, changed files and counts, commands, actual outputs, test counts and durations, build and Android applicability, and outstanding issues. The controller owns GATE verification on the exact candidate, including Unity acceptance when required, plus Evidence insertion, reviews, reviewed SHAs and merging.

## Limits

Use the existing .NET 10 SDK lock (10.0.404) and the analyzer's existing `Microsoft.CodeAnalysis.CSharp` 5.9.0 reference and locked dependencies under `tools/analyzer/`, as approved in Dependencies §3. This reuses base tooling with zero new dependency allowance. Unity built-ins come from the pinned Editor 6000.6.10f1. Use standard library facilities and existing project adapters for generic work. Keep new logic specific to Sandspire's diagnostic policy.

Architecture §1 limits apply, including 350 lines per tooling C# file, 400 per C# test file, 40 per function, four function parameters, up to one public and three nonpublic top-level types per file, 12 fields per class (20 for eligible DTOs or records), five constructor dependencies, ten public methods per class, nesting depth three and cyclomatic/cognitive complexity 10/15. The test file is 396 lines at preparation. Confirm the merged base and reuse or consolidate fixture setup while preserving every assertion and the 400-line ceiling.

Count additions plus deletions. The 800-changed-line PR cap includes code, tests and the task spec. The controller calculates the rendered spec contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance. Report actual counts per path. Stop for slicing if the limits cannot be met.

- `tools/analyzer/Program.cs` | +17 -8 | budget 25
- `tools/analyzer/Determinism.cs` | +65 -25 | budget 90
- `tools/analyzer/MissingUnity.cs` | +260 -0 | budget 260
- `tools/analyzer/UnityApiNames.cs` | +130 -0 | budget 130
- `tools/analyzer/README.md` | +35 -10 | budget 45
- `tools/analyzer/tests/DeterminismTests.cs` | +44 -41 | budget 85

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the implementation and its analyzer documentation and fixtures together to the PR-008C baseline. Re-run the analyzer test executable and the reference-backed aggregate command above. Expect baseline PASS with pinned references. Repeat the metadata-free aggregate to verify restoration of baseline strict behavior, including fatal DET901 for missing startup reader bindings.
