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

- `com.unity.nuget.newtonsoft-json@3.2.2` — Approved for `PR-014B`.
  - Transitive pins: none
  - license: حزمة Unity تخضع لـUnity Companion License للمشاريع المعتمدة على Unity، ومكتبة Json.NET المضمّنة مرخّصة بـMIT. تُسجّل الرخصتان في THIRD_PARTY_NOTICES.md.
  - unity 6000 6: حزمة Unity Registry الرسمية، وتصرّح بيانات الإصدار بحد أدنى Unity 2018.4. يُرجّح توافقها مع 6000.6.10f1 بناءً على بيانات الحزمة وتوزيع Unity الرسمي. لم يُشغّل المحرر للتحقق. يُضاف Newtonsoft.Json.dll إلى precompiledReferences في Sandspire.Content عبر المولد مع إبقاء noEngineReferences مفعّلًا.
  - il2cpp: توفّر Unity نسخة AOT مخصّصة لأهداف IL2CPP. القراءة المباشرة بـJsonTextReader والتحقق الصريح من الحقول يحدّان من الاعتماد على Reflection ومن مخاطر حذف الأنواع. لم يُختبر القارئ في بناء IL2CPP لهذا المشروع.
  - android: تُستخدم نسخة AOT المدارة في بناء Android IL2CPP على ARM64. الحزمة لا تتطلب تبعية Android أصلية أو وحدة Unity مدمجة، ويظل التحقق على جهاز المشروع بإعدادات min SDK 26 وtarget SDK 36 معلقًا.
  - maintenance: Unity تصون تغليف UPM ونسختَي Editor وAOT. بيانات الإصدار 3.2.2 توثّق إصلاح DLL عند الترجمة مع .NET Standard 2.0، وتحدد Json.NET 13.0.2 بوصفه الإصدار المضمّن. يُراجع هذا الإصدار المضمّن عند مراجعة التصحيحات.
  - size: تضم الحزمة نسختَي Editor وAOT من DLL مُدار. أثر Android يتحدد بما يحتفظ به UnityLinker وما يحوّله IL2CPP ضمن البناء النهائي. لم يُقَس فرق حجم APK أو AAB.
  - why: تطابق الإصدار المطلوب والمصدر المسموح في docs/DEPENDENCIES.md. تضيف طبقة Sandspire اسم الملف إلى مسار الحقل والسطر والعمود اللذين يتيحهما القارئ. يتطلب العقد الصارم رفض المفاتيح المكررة والتحقق من أسماء الحقول وأنواع القيم، وفحص الصياغة لمنع امتدادات يقبلها JsonTextReader مثل علامات الاقتباس المفردة والفواصل الختامية. بيانات package.json للإصدار المحدد لا تعلن dependencies، وتسجّل حزمة
    الاختبارات في relatedPackages فقط. لا يوجد إدخال للحزمة أو طلب عابر لها في Packages/packages-lock.json الحالي، لذلك لا توجد إصدارات تبعيات مطلوبة أو محلولة لإدراجها.
  - sources: [وثائق Unity للحزمة 3.2.2](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.2/manual/index.html)، [بيانات package.json للإصدار المحدد، نسخة مطابقة منشورة في مرآة](https://raw.githubusercontent.com/needle-mirror/com.unity.nuget.newtonsoft-json/3.2.2/package.json)، [سجل تغييرات Unity ودعم
    AOT](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.2/changelog/CHANGELOG.html)، [رخصة حزمة Unity](https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.2/license/LICENSE.html)، [رخصة Json.NET 13.0.2](https://github.com/JamesNK/Newtonsoft.Json/blob/13.0.2/LICENSE.md)، [قيود
    IL2CPP](https://docs.unity3d.com/6000.0/Documentation/Manual/scripting-restrictions.html)، [متطلبات Android في Unity 6000.6](https://docs.unity3d.com/6000.6/Documentation/Manual/android-requirements-and-compatibility.html)، [مصدر JsonTextReader للإصدار 13.0.2](https://raw.githubusercontent.com/JamesNK/Newtonsoft.Json/13.0.2/Src/Newtonsoft.Json/JsonTextReader.cs)، [خصائص تشخيص
    JsonReaderException](https://www.newtonsoft.com/json/help/html/Properties_T_Newtonsoft_Json_JsonReaderException.htm)، [رفض المفاتيح المكررة](https://www.newtonsoft.com/Json/help/html/T_Newtonsoft_Json_Linq_DuplicatePropertyNameHandling.htm).

- `com.unity.test-framework@1.8.0` — Approved for `PR-016B`.
  - Transitive pins: `com.unity.ext.nunit@2.1.0`, `com.unity.modules.imgui@1.0.0`, `com.unity.modules.jsonserialize@1.0.0`
  - license: Unity Companion License for Unity-dependent projects, as stated in the package's published license.
  - unity 6000 6: Unity documents Test Framework as a core package tied to the Editor version. Sandspire pins Unity Editor 6000.6.10f1, and Packages/packages-lock.json resolves Test Framework to 1.8.0 with source builtin.
  - il2cpp: The proposed EditMode tests and AssetDatabase import run in the Editor. The generated manifest uses explicit entries in ordinal order and requires no runtime reflection under IL2CPP.
  - android: The import and tests run on the Editor host. This use adds no Android player dependency or native plugin. Android device behavior was outside the scope of this research.
  - maintenance: Unity maintains the core package alongside the Editor. The existing project pin keeps this PR within the approved dependency set and requires no package upgrade.
  - size: Zero incremental package download or dependency footprint for this PR because the package and its dependencies are already resolved. EditMode-only tests add no Android player code.
  - why: Use the existing package to verify repeatable manifest generation and metadata preservation in EditMode. Reuse PR-016AC's built-in UnityEditor AssetDatabase workflow to import the new manifest and test script under Assets so Unity creates both .meta companions. Preserve existing GUIDs and record the generated outputs and companion fingerprints in generated_baseline.json.
  - sources: Unity 6.6 core package documentation: https://docs.unity3d.com/6000.6/Documentation/Manual/com.unity.test-framework.html | Unity's 1.8.0 package documentation and license: https://docs.unity3d.com/Packages/com.unity.test-framework@1.8/license/LICENSE.html | Unity 6.6 asset metadata: https://docs.unity.com/en-us/engine/6000.6/manual/assets-and-media/import-assets/asset-metadata | Unity
    6.6 AssetDatabase.Refresh: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/assetdatabase/refresh | Exact dependency edges and resolved versions: project Packages/packages-lock.json and dependency-allowlist.json.
