# Localization dependency exception

Status: Proposed

GDD §14.7 and Dependencies §§2, 7–8. This proposal does not change the active dependency policy.
Khalid's explicit recorded approval and a complete actual Unity 6.6 resolution are prerequisites for
acceptance; PR-004C records the decision reference and alone activates the exception in the policy.

Propose in P0 the locked `com.unity.localization` → `com.unity.addressables` package edge and
`Sandspire.UI` → `Unity.ResourceManager` and `Sandspire.Editor` → `Unity.ResourceManager` assembly
edges only when using `AsyncOperationHandle`. Direct inclusion and direct use of Addressables remain P3.
PR-006F implements the approved exception in the gate and generator; PR-025D locks the actual resolution
and proves UI and Editor compilation. Any difference from the complete approved locked resolution stops
package introduction with `NEEDS_LIBRARY: yes`.

## Evidence and acceptance blocker

No actual Unity 6.6 resolution for Localization is available here. Before approval, record its source,
every resolved package name and version and both endpoints of every edge, including transitive edges,
and each relevant assembly reference and its providing package. Compare that complete list literally
against the resolution locked in PR-025D. Missing evidence blocks acceptance; staged manifests are not
proof of the resolver's selected versions or the complete graph.

Offline source `/opt/sandspire-libs/unity-src/com.unity.localization@1.5.14/package.json` declares
`com.unity.localization@1.5.14` → `com.unity.addressables@1.25.0` and →
`com.unity.nuget.newtonsoft-json@3.0.2` as requested dependencies. The staged Addressables package is
5.0.0, not evidence that 1.25.0 resolves to 5.0.0. Its manifest is not the actual resolved graph.
The provider and version of `Unity.ResourceManager`, all resolved transitive edges and all relevant
assembly references remain unverified and must be recorded from actual Unity resolution before approval.
