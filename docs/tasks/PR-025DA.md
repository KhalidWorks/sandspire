# PR-025DA — UI

<!-- Controller spec SHA-256: 34b54896b362e567f4841a8961d1a81b01ac2ae876c373034d5e9eab8013306f -->
## Scope
GDD §§11.11, 14.7. Use the sealed package, notice, FoundationLayout generator and generated files as supplied.
The generator uses existing package reference grants for UI and Editor. Keep the compile probes and normal script metas.
Exclude serialized assets, Addressables APIs and direct references, and Android.
## Allowed paths
- `Packages/manifest.json`
- `Packages/packages-lock.json`
- `dependency-allowlist.json`
- `Assets/_Sandspire/Editor/Generators/FoundationLayout.cs`
- `tools/ci/generated_baseline.json`
- `Assets/_Sandspire/Runtime/UI/Sandspire.UI.asmdef`
- `Assets/_Sandspire/Editor/Sandspire.Editor.asmdef`
- `THIRD_PARTY_NOTICES.md`
- `Assets/_Sandspire/Runtime/UI/LocalizationCompileProbe.cs`
- `Assets/_Sandspire/Editor/LocalizationCompileProbe.cs`
- `Assets/_Sandspire/Tests/Editor/LocalizationCompileProbeTests.cs`
- `Assets/_Sandspire/Runtime/UI/LocalizationCompileProbe.cs.meta`
- `Assets/_Sandspire/Editor/LocalizationCompileProbe.cs.meta`
- `Assets/_Sandspire/Tests/Editor/LocalizationCompileProbeTests.cs.meta`
## Dependencies
PR-005PM, PR-006F, PR-014B. Use the owner-approved Localization ADR and current-base resolution.
## Acceptance
| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| Compile contract | `LocalizationProbeReturnTypesUsePackageAssemblies` | Hosted EditMode | UI and Editor |
## Tests
Run Fast checks and expect all required checks to pass. Use python3 tools/ci/run_all.py for aggregate verification.
Add `LocalizationProbeReturnTypesUsePackageAssemblies` to the Editor test assembly. Reflect over both typed
`AsyncOperationHandle<string>` return signatures and confirm the provider assemblies. Each compile probe returns
`LocalizedString.GetLocalizedStringAsync()`. The test never invokes the probes.
## Limits
`Assets/_Sandspire/Runtime/UI/LocalizationCompileProbe.cs` and `Assets/_Sandspire/Editor/LocalizationCompileProbe.cs` at 20 lines each.
`Assets/_Sandspire/Tests/Editor/LocalizationCompileProbeTests.cs` at 40 lines.
## Rollback
Review a coordinated revert of the package pair, generated references, policy hashes and compile probes.
