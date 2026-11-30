# Localization dependency exception

Status: Accepted

GDD §§11.11, 14.7; Architecture §3; Dependencies §§2, 7–8. Khalid's recorded approvals are
control issue #12 comments 7271243335 (localization-adr) and 7271244592 (test-assembly-adr).

In P0 permit the locked `com.unity.localization` → `com.unity.addressables` package edge only.
Permit `Sandspire.UI` and `Sandspire.Editor` → `Unity.ResourceManager` only for Localization calls
returning `AsyncOperationHandle`. Direct Addressables manifest inclusion and API use remain P3,
within the Infrastructure and Editor contract. No other P0 edge or consumer is authorized.

PR-006F implements the exception in DependencyGate and `FoundationLayout.cs`, including gate coverage
for the approved edge and rejection of direct P0 inclusion, other edges and unauthorized consumers.
Direct internal test assembly references and their line quotas, including edges discovered during
implementation, belong in `TestAssemblyReferenceAllowlist.cs`; external references remain in
`FoundationLayout.cs`. PR-025D owns package introduction, exact locks, reference activation and Unity
compilation proof for UI and Editor calls returning `AsyncOperationHandle`.

## Approved resolution and comparison

Unity 6000.6.10f1, CI run 46376819367, artifact `localization-resolution-project`: 52 baseline
packages become 57. The complete baseline is `Packages/packages-lock.json` at Git blob
`7773d8dd4f83ccac3bf3ded98793e9655fa93daa` (SHA-256
`4543b917ad067e09291bc8013e406d93e07cb215ea3d14d012422729a4a1a1f4`); all 52 entries,
including versions, sources, depths and dependency endpoints and requested versions, are unchanged.
The approved complete list is that baseline plus precisely the five entries below. Registry means the
Unity registry; dependencies list requested versions, which may differ from resolved versions.

| Package | Resolved | Source | Depth | Requested dependencies |
|---|---|---|---|---|
| com.unity.localization | 1.5.14 | registry | 0 | addressables 1.25.0; nuget.newtonsoft-json 3.0.2 |
| com.unity.addressables | 2.11.2 | registry | 1 | modules.assetbundle 1.0.0; modules.imageconversion 1.0.0; modules.jsonserialize 1.0.0; modules.unitywebrequest 1.0.0; modules.unitywebrequestassetbundle 1.0.0; profiling.core 1.0.2; scriptablebuildpipeline 3.0.3; test-framework 1.4.5 |
| com.unity.nuget.newtonsoft-json | 3.2.2 | registry | 1 | — |
| com.unity.profiling.core | 1.0.3 | registry | 2 | — |
| com.unity.scriptablebuildpipeline | 3.0.3 | registry | 2 | modules.assetbundle 1.0.0; test-framework 1.4.5 |

Dependency names in the table are prefixed `com.unity.`. The resulting lock SHA-256 is
`386397c311d4660c88d69500f3661e85dacfd47ba2d62a9e80c199725dcd73bc`; the manifest SHA-256 is
`176fff4c71d44824ae8bbef40833cb560ad206b4b88b34994a26c18de15e1028`.

`Unity.Localization` (Localization) references `Unity.Addressables` and `Unity.ResourceManager`
(Addressables), `Unity.InternalAPIEngineBridge.013` (Unity built-in), `UnityEngine.UI` (Unity UI)
and `Unity.TextMeshPro` (Unity text). `Unity.Localization.Editor` is editor-only; `Unity.Addressables`
references `Unity.ResourceManager`. `Unity.ScriptableBuildPipeline.Editor` is editor-only (Scriptable
Build Pipeline). PR-025D must verify these references and providers against its actual compilation.

Compare the actual resolution literally against the complete approved list above, including package names,
resolved versions, sources, depths, every direct and transitive edge and relevant assembly references and
providers. Repeat the comparison when PR-025D produces its lock. On any difference, stop package
introduction and report `NEEDS_LIBRARY: yes` with the discrepancy; requested or staged versions alone
are not resolution evidence.
