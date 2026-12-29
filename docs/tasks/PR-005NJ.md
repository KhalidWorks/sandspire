# PR-005NJ — CI

<!-- Controller spec SHA-256: 09b48e45180bb5344021429acde4cb5629b27c630773e1a76d51e8fe53733d5d -->

## Scope

Foundation analyzer maintenance under the plan's `phase.contracts` gate. Writer Terra 6.2. Plan estimates are 650 code and 100 test lines. Apply GDD §§14.2, 14.4, 14.9, 14.12 and 15.6, Architecture §§1, 3, 9 and 10.1, Contracts §§1 and 3, and ADR-0005 package ownership. Preserve PR-008B source ownership and relocation rules and the existing startup adapter exception.

Bind the managed Editor DLL from staged `com.unity.nuget.newtonsoft-json@3.2.2` (Json.NET 13.0.2, archive member `package/Runtime/Newtonsoft.Json.dll`) in the determinism and package namespace compilations. Keep the existing `SANDSPIRE_ANALYZER_REFERENCES` contract: unset selects the approved staged defaults, empty selects BCL only, and a nonempty value replaces the staged list with absolute, OS-separated DLL paths. An absent optional stage entry is allowed. An invalid selected reference fails. Newtonsoft alone leaves the hosted reduced Unity probe eligible and leaves pure Content under strict binding and its existing namespace grant.

Extend the reduced Unity surface only for uses demonstrated by the two candidate merge trees. Author binding-only declarations checked against pinned Unity 6000.6.10f1 built-ins and existing Input System 1.20.1 metadata. Preserve actual signatures and constraints relevant to those uses. Allow DET902 only in the existing `GITHUB_ACTIONS=true` mode without engine or Input System metadata, for Gameplay.Unity diagnostics resolved by an attributable Unity symbol in the probe. Keep strict local and full-reference behavior, strict pure owners, active compiler failures, and determinism and package ownership enforcement.

Reuse `Determinism.cs` (`Check`, `RuntimeReferences`), `MissingUnity.cs` (`Probe`, `Report`, `FromSurface`), `UnityApiNames.cs` (`Surface`, `HasUncertainBinding`), `PackageNamespaces.cs` (`CheckOwner`, `FindUses`), and the existing CLI's DET902 reporting in `Program.cs`. Reuse `tests/Program.cs` (`Tests.Run`, `Tests.Check`) for fixture execution. Use the analyzer's locked Roslyn 5.9.0 APIs `CSharpSyntaxTree.ParseText`, `CSharpCompilation.Create`, `GetSemanticModel`, `GetSymbolInfo`, `GetDiagnostics`, `MetadataReference.CreateFromFile` and `CreateFromImage`. Use .NET 10 BCL `Environment`, `Path`, `File`, `Directory`, `System.Text.Json.JsonDocument` and standard collection APIs for configuration, structural checks, and safe I/O. If reading the staged archive, use `GZipStream` and `TarReader` to read the exact member without filesystem extraction.

Exclude gameplay edits, assets, scenes, save formats, package installation, dependency or generator changes, baseline changes, cloud CI and workflow changes. Fixtures run in the existing .NET test executable and add zero Unity assembly edges. Internal test edges and their quotas, including any newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs`. External references belong in `FoundationLayout.cs`. A newly required Unity test edge would need a controller-approved slot revision before implementation.

## Dependencies

- PR-006EC, the plan prerequisite for generated foundation assembly policy. Use the existing external-reference grants and internal test reference policy.

## Allowed paths

- `tools/analyzer/Determinism.cs`
- `tools/analyzer/MissingUnity.cs`
- `tools/analyzer/PackageNamespaces.cs`
- `tools/analyzer/README.md`
- `tools/analyzer/UnityApiNames.cs`
- `tools/analyzer/UnityBindingSurface.cs`
- `tools/analyzer/UnityPackageReferences.cs`
- `tools/analyzer/tests/GameplayBindingTests.cs`
- `tools/analyzer/tests/Program.cs`

## Allowed libraries
- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Staged Newtonsoft | `StagedNewtonsoft_BindsBothCompilations` proves strict Content binding against staged metadata and symbol-based ownership rejection through an inferred receiver under a forbidden owner. | `tools/analyzer/tests/GameplayBindingTests.cs` | Staged reference and namespace contracts |
| Hosted Unity deferrals | `HostedGameplay_ReportsUnityDeferrals` binds candidate-shaped Unity uses and checks DET902 path, physical line, compiler ID, reason and a summary count equal to the emitted entries. | `tools/analyzer/tests/GameplayBindingTests.cs` and reduced candidate logs | Analyzer diagnostic and exit contracts |
| Fail-closed binding | `InvalidBinding_RemainsFatal` exercises unknown members, bad signatures, unrelated errors, pure-owner Unity use, malformed references and strict local and full-reference runs. Existing determinism violations still fail after rebinding. | `tools/analyzer/tests/GameplayBindingTests.cs` and negative-case logs | Determinism, package ownership and reference override contracts |
| Both candidate merge trees | Run reduced and full-reference verification on both controller-identified consumer candidate trees with this slice applied. Account for every deferral in the reduced logs and require zero deferrals in strict logs. | Candidate tree IDs, reference manifests and Fast Checks logs for both modes | Foundation gate and Unity compile evidence |

Visual acceptance is required for changes to appearance or feel, with a capture or video and `pending human playtest` in both proof columns for any human-playtest criterion. This analyzer-only slot has no appearance or feel changes and requires no Android evidence.

## Tests

- Under Architecture §10.1, cover silent binding and ownership failures and retain the existing essential gameplay checks. Run all existing analyzer fixtures and the three new methods through `tools/analyzer/tests/Program.cs` without skips or environment gates. Use isolated self-contained fixtures and restore process settings.
- `StagedNewtonsoft_BindsBothCompilations` exercises default staged resolution in both production call paths. Use deterministic fixture metadata for unattended tests and verify the actual approved DLL on the consumer tree. Assert that inferred symbols reach package policy, including a forbidden use with no explicit restricted namespace at the offending site.
- `HostedGameplay_ReportsUnityDeferrals` covers candidate-derived valid Unity calls under `GITHUB_ACTIONS=true` without Unity engine or Input System references, including when Newtonsoft is present. Require exit 0, only attributable deferrals, and an exact summary count derived from emitted diagnostics.
- `InvalidBinding_RemainsFatal` checks unresolved Unity members, wrong argument types or arity, an unrelated unresolved symbol, a forbidden API revealed by rebound analysis, and a pure-owner Unity use. Assert nonzero status and the applicable finding at each failing site. Exercise local missing-Unity and hosted full-reference strictness, plus empty, explicit and malformed `SANDSPIRE_ANALYZER_REFERENCES` cases. A fatal site cannot pass as a deferral.
- Run `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode` and `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore` from the candidate root. Expect exit 0 and all inherited and new assertions to pass.
- In each controller-provided merge tree, run `python tools/ci/run_all.py` with `GITHUB_ACTIONS=true` and approved staged Newtonsoft available but no effective engine or Input System metadata, then with `SANDSPIRE_ANALYZER_REFERENCES` set to the matching full reference list including staged Newtonsoft. Expect `ALL: PASS` in both modes, attributable DET902 only in reduced mode, and zero deferrals with full references. Run the negative fixtures locally and retain their expected failing analyzer outputs. Derive aggregate counts from the checks list. If a runner check-list change becomes necessary, obtain a revised slot and update and run both `python tools/ci/test_fast_checks.py` and `python tools/analyzer/tests/runner_test.py` locally.
- The writer runs applicable sandbox checks and reports files, added and deleted lines, exact commands, tree identities, reference provenance, counts, exit statuses, durations and outstanding issues. The controller inserts Evidence and owns GATE verification, including actual Unity compilation when required, reviews, reviewed SHAs and merging.

## Limits

Use Unity built-ins as signature sources and the existing Roslyn dependency through the analyzer's locked project references. Treat the approved Newtonsoft DLL solely as analyzed metadata. Use BCL APIs for generic work and explicit Sandspire contract checks. Add no package, binary, asset metadata, migration or generated output.

- `tools/analyzer/Determinism.cs` | +14 -22 | budget 36
- `tools/analyzer/MissingUnity.cs` | +44 -66 | budget 110
- `tools/analyzer/PackageNamespaces.cs` | +5 -14 | budget 19
- `tools/analyzer/README.md` | +25 -15 | budget 40
- `tools/analyzer/UnityApiNames.cs` | +15 -85 | budget 100
- `tools/analyzer/UnityBindingSurface.cs` | +190 -0 | budget 190
- `tools/analyzer/UnityPackageReferences.cs` | +105 -0 | budget 105
- `tools/analyzer/tests/GameplayBindingTests.cs` | +95 -0 | budget 95
- `tools/analyzer/tests/Program.cs` | +5 -0 | budget 5

Estimates total 600 changed code and documentation lines and 100 changed test lines. Count additions plus deletions, with zero lines for binary or mode-only changes. The overall cap is 800 changed lines including code, tests and the verified controller-rendered task spec. The controller computes the spec contribution. GATE verifies the pinned spec and exempts it from the separate 20-changed-line plan allowance. Reduce the implementation footprint as needed within the cap or report needs slicing.

Architecture §1 limits analyzer logic to 350 lines per file, tests to 400 and functions to 40. Apply cyclomatic 10, cognitive 15, nesting 3, four method parameters, five constructor dependencies, one public and up to three internal top-level types, 12 fields or 20 for eligible data-only types, ten public methods and three implemented interfaces per class. Honor Lessons items 13–15 and preserve exact assertion identifiers.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the reserved analyzer source, README and test files from the pre-slice revision, removing new files introduced by the slice. The controller handles the delivered spec and evidence record. Rerun the locked analyzer tests and `python tools/ci/run_all.py` on the restored baseline. Expect the inherited tests and baseline Fast Checks to pass and record any recurrence of the two consumer binding failures.
