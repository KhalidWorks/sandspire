# Approved libraries

- `com.unity.render-pipelines.universal@17.6.0` — Approved for `PR-007A`.
  - Transitive pins: `com.unity.burst@2.0.0`
  - Transitive pins: `com.unity.collections@6.6.0`
  - Transitive pins: `com.unity.ext.nunit@2.1.0`
  - Transitive pins: `com.unity.graph-authoring@1.0.0`
  - Transitive pins: `com.unity.modules.imgui@1.0.0`
  - Transitive pins: `com.unity.modules.jsonserialize@1.0.0`
  - Transitive pins: `com.unity.nuget.mono-cecil@1.11.6`
  - Transitive pins: `com.unity.profiling.core@1.0.3`
  - Transitive pins: `com.unity.render-pipelines.core@17.6.0`
  - Transitive pins: `com.unity.render-pipelines.universal-config@17.6.0`
  - Transitive pins: `com.unity.searcher@4.9.5`
  - Transitive pins: `com.unity.shadergraph@17.6.0`
  - Transitive pins: `com.unity.test-framework.performance@6.6.0`
  - Transitive pins: `com.unity.test-framework@1.8.0`
  - license: Unity's URP 17.6 source branch identifies the Unity Companion License for Unity-dependent projects. The controller's installed-package dossier records 19 packages with package-local licenses, Burst 2.0.0 under the pinned Editor distribution license, and 39 bundled Editor components. Graph Authoring 1.0.0 falls in the last category and its installed manifest digest matches the supplied
    contract. I checked the owner comments on GitHub and confirmed the approval and later Unity Personal attestations, including the edition confirmation bound to the projected policy and dossier. The supplied, separately authenticated ADR 013 expressly adopts the projected digest formula and permits reliance on this completed run for one research cycle despite the late confirmation. That supports
    internal development in the pinned Editor. Independent account eligibility, hosted-seat authority, and applicable third-party obligations, including Tetgen and Umbra, remain open. The local evidence directory was unavailable, so the out-of-tree policy and license file hashes rely on controller verification.
  - unity 6000 6: com.unity.render-pipelines.universal@17.6.0 is a defensible candidate for Unity 6000.6.10f1 (40e81493c67d). GitHub run 51426174204 records successful completion of Resolve approved packages twice on base dfba5e5342070c8ee76f4e4e3889fc65711621ff and lists resolver and seat-return artifacts for the supplied attempt. I verified the checked-out base manifest, lockfile, Editor version
    file, and protected workflow against the supplied SHA-256 bindings. The controller dossier supplies the installed package identities and contents. Unity's release notes independently confirm the Editor changeset.
  - il2cpp: Unity 6.6 supports IL2CPP ahead-of-time compilation for Android. URP's Unity-supplied runtime is a suitable candidate for that backend. Graph Authoring and Searcher have Editor assemblies in the supplied inventory, while the build determines which runtime code and shaders reach the player. Project-specific AOT compilation, linking, shader retention, and execution require the sealed
    ARM64 build in Gate 0 (PR-026F).
  - android: Unity 6.6 documents ARM64, Android 8.0/API 26 and above, Vulkan, and OpenGL ES 3.1 and above. This fits Sandspire's ARM64-only, min SDK 26, target SDK 36, Vulkan-first configuration with an OpenGL ES fallback on supported devices. Gate 0 (PR-026F) owns the sealed APK, Ascent on Khalid's phone, the Built-in versus URP visual comparison, and movement-feel acceptance.
  - maintenance: Unity maintains URP alongside the Editor, and the 6000.6.10f1 release notes record URP fixes. Unity's documentation now labels the 6000.6 line unsupported, consistent with its policy of supporting Update releases until the next release. Keep this research scoped to the pinned Editor and exact resolved package set. Recheck the graph, assembly origins, package evidence and Android
    behavior in any separately approved upgrade.
  - size: The checkout has 41 direct requests and 52 lock entries. The supplied resolution has 42 direct requests and 59 installed entries. The seven additions relative to the base lock are URP, Render Pipelines Core, Universal Config, Shader Graph, Graph Authoring, Searcher and Profiling Core. Profiling Core 1.0.3 already appears in the repository's machine policy for the Localization graph. The
    package and resolver artifact inventories establish no APK byte delta. Retained runtime code, assets and shader variants determine the player cost. Unity documents URP shader-variant stripping, and the sealed Gate 0 build is where the APK size can be measured.
  - why: URP Forward and Shader Graph meet GDD §§12.1 and 14.1 and fit the URP and UnityEngine scope in docs/DEPENDENCIES.md and the PR-007A plan. Traversing the supplied installed request edges reaches exactly 14 transitive pins, including dependencies already in the base lock. The recorded installed versions and sources govern the comparison, including built-in Burst 2.0.0 and Collections 6.6.0
    despite lower requested versions. Admission remains NEEDS_LIBRARY until protected approval delivers the qualified candidate-package workflow and the actual resolver output matches all 59 approved entries, including sources, request edges, assembly origins and evidence. At implementation, ProjectSetup must address existing materials as well as newly created materials, and the generator should
    emit only URP references required by Gameplay.Unity and Presentation, with refreshed fingerprints. Run 51426174204 establishes resolver evidence. Acceptance still requires the separate workflow 436444862 aggregate receipt on the exact candidate head and base, with a passing count, zero failures, zero skips, and test-source review confirming membership of the full active post-PR-008ACAA
    EditMode suite. Archived Built-in fixtures, their preflight, and sealed-reference comparison are outside this acceptance. Merge reviews remain required.
  - sources: [Unity 6000.6.10f1 release notes and third-party notices](https://unity.com/releases/editor/whats-new/6000.6.10f1), [URP 17.6 documentation](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.6/manual/index.html), [Unity URP source
    license](https://raw.githubusercontent.com/Unity-Technologies/Graphics/6000.6/staging/Packages/com.unity.render-pipelines.universal/LICENSE.md), [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license), [Unity Editor Software Terms](https://unity.com/legal/editor-terms-of-service/software), [Unity Terms of Service](https://unity.com/legal/terms-of-service), [Unity
    6.6 Android requirements](https://docs.unity3d.com/6000.6/Documentation/Manual/system-requirements.html), [Unity IL2CPP manual](https://docs.unity3d.com/6000.6/Documentation/Manual/il2cpp-introduction.html), [Unity release support](https://unity.com/releases/unity-6/support), [Unity URP shader stripping](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/shader-stripping.html),
    [Sandspire resolver run and artifacts](https://github.com/KhalidWorks/sandspire/actions/runs/51426174204), [owner resolver approval](https://github.com/KhalidWorks/sandspire/issues/12#issuecomment-8006917444), [owner edition confirmation](https://github.com/KhalidWorks/sandspire/issues/12#issuecomment-8025769762), [owner exception
    decision](https://github.com/KhalidWorks/sandspire/issues/12#issuecomment-8028401418), [Sandspire dependency policy at base](https://github.com/KhalidWorks/sandspire/blob/dfba5e5342070c8ee76f4e4e3889fc65711621ff/docs/DEPENDENCIES.md).
  - Resolver dossier SHA-256: `4eddcf8356d47fdff17bc993eb46d4cd577d595079b2cdf064f3b32e61041a5d`
  - Resolver run: `51426174204`
