# PR-008BP — CI

<!-- Controller spec SHA-256: f6df1c19d2b45781224d0e68335a9a52356425655f888d2a7f977e9cca9337ba -->

## Scope

Apply GDD §14.9 and ADR-0005 to the five reserved analyzer files. Bind namespace exceptions by exact destination, assembly owner and top-level type identity. Bind DET exceptions by exact destination, assembly owner and normalized source fingerprint. The matchers run in the normal entry points. Their exact relocation destinations are absent on the preparation base. Preserve the current package waivers and their tests. PR-008B owns Unity moves, waiver removal and final coverage updates. Exclude Unity asset, package, generator and workflow changes.

## Dependencies

- PR-007B
- PR-006EC

## Allowed paths

- `tools/analyzer/Boundaries.cs`
- `tools/analyzer/Determinism.cs`
- `tools/analyzer/README.md`
- `tools/analyzer/tests/DeterminismTests.cs`
- `tools/analyzer/tests/PackageNamespaceTests.cs`

## Allowed libraries

- Unity built-ins and .NET BCL only

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| DET | `RelocatedSources` checks exact matches, new files, copies, edits and pure ownership | tools/analyzer/tests/DeterminismTests.cs | Determinism |
| Namespace | `PreservesOnlyMovedNamespaces` checks path, owner and type identity | tools/analyzer/tests/PackageNamespaceTests.cs | Ownership |
| Waivers | `AcceptsOnlyCurrentLegacyUses` preserves legacy waiver coverage | tools/analyzer/tests/PackageNamespaceTests.cs | ADR-0005 |

## Tests

Require `RelocatedSources`, `PreservesOnlyMovedNamespaces` and `AcceptsOnlyCurrentLegacyUses` to pass. For the local backend run python tools/ci/run_all.py and require PASS, including the analyzer regressions. For the hosted backend require Fast checks to pass its aggregate and analyzer verification.

## Limits

- `tools/analyzer/Boundaries.cs` | +44 -1 | budget 45
- `tools/analyzer/Determinism.cs` | +33 -1 | budget 34
- `tools/analyzer/README.md` | +1 -1 | budget 2
- `tools/analyzer/tests/DeterminismTests.cs` | +38 -0 | budget 38
- `tools/analyzer/tests/PackageNamespaceTests.cs` | +16 -0 | budget 16

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Revert the preparation as a unit before PR-008B. After the relocation, coordinate both rollbacks.
