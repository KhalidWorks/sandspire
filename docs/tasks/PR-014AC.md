# PR-014AC — Contracts

<!-- Controller spec SHA-256: 075c6c09f846f02d1af8da162cc6ba9cd0c84d0678f7ca28740c00367b512b3d -->

- Phase P0. Gate `phase.foundation`.
- Plan row — `IContentLoader` ومدخلاته ونتيجته بقيم نقية وأنواع عامة. نماذج المحتوى وDTOs في Content. بعد PR-014AB
- Writer Sol 6.2. Plan estimates are 100 implementation lines and 0 test lines.

## Scope

Define the public synchronous contract `ContentLoadResult<T> Load<T>(ContentLoadRequest request)` on `IContentLoader` in `Sandspire.Contracts`. Follow GDD §§14.2, 14.4, 14.6 and 14.9, Architecture §§1, 3, 5, 6, 9 and 10.1, ADR-0001 as recorded in `docs/CONTRACTS.md` §§1 and 3, and the controller's synchronous contract ruling. The boundary accepts immutable text already acquired by the caller and a source label for diagnostics. The label is data and grants no file or resource access. The result distinguishes typed success from invalid content with a structured diagnostic carrying the source label, field location when available, and message. The default result is unsuccessful, and a failure exposes no usable payload. Keep constructors and factories consistent with these states.

Use C# 9 generics, `readonly struct`, get-only properties, `default`, and BCL `System.String` and `System.Boolean` for these value contracts. Reuse the existing assembly boundary in `Assets/_Sandspire/Runtime/Contracts/Sandspire.Contracts.asmdef` (`Sandspire.Contracts`, `noEngineReferences`) and follow the immutable shape of `RunStartRequest` in `Assets/_Sandspire/Runtime/Contracts/RunStartRequest.cs`. Reuse `tools/ci/run_all.py` (`checks`) and its existing analyzer and asmdef checks for verification.

Acquisition, scheduling and cancellation are caller responsibilities at the outer boundary. PR-014B owns strict JSON reading and malformed-input cases. PR-014D owns the pure Content models. PR-014C owns Content DTOs, conversion, the implementation of this synchronous signature, and conversion and failed-result cases. Exclude parsing implementation, schema validation, migrations, catalog generation, gameplay, balance, scenes, save formats, package and assembly graph changes, and cloud CI or workflow changes.

## Dependencies

- PR-014AB — establishes the preceding Rooms, Towers, Bosses and Economy schema contracts.

## Allowed paths

- `Assets/_Sandspire/Runtime/Contracts/IContentLoader.cs`
- `Assets/_Sandspire/Runtime/Contracts/IContentLoader.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadRequest.cs`
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadRequest.cs.meta`
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadResult.cs`
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadResult.cs.meta`

## Allowed libraries
- C# — C# نقي (بدون مكتبات)

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Loader signature | `IContentLoader` exposes `ContentLoadResult<T> Load<T>(ContentLoadRequest request)` in Contracts | Sandbox source inspection of `IContentLoader.cs` and controller Unity compile | Shared Content loader contract |
| Request | `ContentLoadRequest` preserves caller-provided text and source label as immutable values | Sandbox source inspection of `ContentLoadRequest.cs` | Content request and diagnostic source contract |
| Result | `ContentLoadResult<T>` keeps typed success, structured invalid-content failure and unsuccessful default distinct | Sandbox state inspection of `ContentLoadResult.cs` | Content payload and diagnostic contract |
| Assembly isolation | `noEngineReferences` remains true and the three types require no new reference or DET001 exception | Fast Checks asmdef stage, analyzer and controller Unity compile | `Sandspire.Contracts` assembly boundary |
| Unity metadata | Each new script has its own unique GUID and existing GUIDs are preserved | Sandbox diff and GUID inventory | Three contract scripts and their metadata |

## Tests

- Inspect `ContentLoadRequest` for exact preservation of the text and source label and absence of setters. Inspect `IContentLoader` for the exact public method signature. Trace successful, invalid-content and default construction of `ContentLoadResult<T>` in source. Expect typed payload only on success, separate diagnostic fields on invalid content, and a false success flag on default.
- Run `python tools/ci/check_asmdef_deps.py` and expect exit zero with `noEngineReferences` true for Contracts. Run `python tools/ci/run_all.py` and expect exit zero and `ALL: PASS`, including the unchanged DET001 check. Derive expected check counts from the runner's `checks` list and explicit additional invocations.
- Run `git diff --check HEAD` and `git status --short --untracked-files=all`. Expect no whitespace errors and only the six reserved implementation paths and the controller-rendered spec in the delivery. Check every companion GUID for uniqueness across Assets.
- Architecture §10.1 calls for checks of silent failures and automated coverage of essential gameplay cases in their consuming rows. This contract row uses source inspection with zero new tests. PR-014B covers malformed input. PR-014C covers conversion and failed results. Require human visual acceptance for any appearance or feel change and screenshot or video evidence for visible changes. Visual acceptance and Android evidence do not apply to this contract-only row.
- The writer runs applicable sandbox checks and reports paths, added and deleted lines, commands, actual output, check and test counts, results, durations and remaining issues. The controller owns GATE verification, including Unity acceptance and evidence of clean Contracts compilation on the candidate with the pinned Unity version in `ProjectSettings/ProjectVersion.txt`. The controller inserts Evidence and owns reviews, reviewed SHAs and merging.

## Limits

Use only the permitted C# and BCL primitives listed in Scope at runtime. Unity built-in runtime APIs are excluded from Contracts. Unity's existing MonoImporter handles script metadata. For sandbox inspection reuse the existing checks and Python 3.12 standard-library `json.load` with `pathlib.Path.open` in UTF-8 if reading the asmdef. Generic CLI parsing, serialization, structural validation, source parsing and file I/O implementations are outside this slot. Use approved APIs or standard-library facilities with explicit contract checks for any applicable sandbox verification. Keep the pinned toolchain and dependency paths.

Architecture §1 limits are 350 lines per pure C# file, 300 lines for a contract document, 40 lines and four parameters per function, one public top-level type and at most three nonpublic top-level types per file, 12 fields (20 for logic-free DTOs or records), five constructor dependencies, ten public methods per type, nesting depth three, cyclomatic complexity ten, cognitive complexity 15, and three implemented interfaces per class. The tighter file budgets below total 100 implementation lines including metadata, with zero test lines. Apply the 600-changed-line PR cap to additions plus deletions across implementation, tests and the verified controller-rendered task spec. The controller calculates the rendered spec's own contribution. GATE verifies its pinned content and exempts it from the separate 20-changed-line plan allowance.

- `Assets/_Sandspire/Runtime/Contracts/IContentLoader.cs` | +10 -0 | budget 10
- `Assets/_Sandspire/Runtime/Contracts/IContentLoader.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadRequest.cs` | +22 -0 | budget 22
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadRequest.cs.meta` | +2 -0 | budget 2
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadResult.cs` | +62 -0 | budget 62
- `Assets/_Sandspire/Runtime/Contracts/ContentLoadResult.cs.meta` | +2 -0 | budget 2

Zero migrations, tests, generated outputs, fingerprint changes and assembly reference edges. Internal test assembly references and their quotas, including newly discovered edges, belong in `TestAssemblyReferenceAllowlist.cs` under the authorized consuming row. Keep external references in `FoundationLayout.cs`. If an edge is discovered, coordinate the consuming row, PR-006E dependency, reservation, quota and generated output and fingerprint updates with the controller before any change outside this slot.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

Restore the six implementation paths to their base state together by removing the three new scripts and their companions. Preserve all existing GUIDs. Verify the path inventory and whitespace, then rerun `python tools/ci/run_all.py` expecting exit zero and `ALL: PASS`. Coordinate with the controller if downstream Content rows already consume the contract.
