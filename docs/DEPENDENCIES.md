# المكتبات والحزم المعتمدة (ADR-0005) — Sandspire

قائمة مغلقة (Allowlist) اتفق عليها Claude وسول. **أي مكتبة أو حزمة أو DLL أو Native Plugin خارج هذه القائمة ممنوعة** وتحتاج ADR جديدًا وموافقة خالد. وجود مكتبة في خارطة الطريق لا يعطي أي وكيل حق تثبيتها قبل مرحلتها.

ثلاث حالات فقط:
- **Allowed Now**: مسموحة الآن بإصدار مقفل.
- **Approved for Phase**: مسموحة عند بلوغ المرحلة المذكورة وبعد فحص التوافق.
- **Forbidden**: ممنوعة.

## 1. الموجود فعلًا (من Packages/manifest.json — 2026-11-25)

| الحزمة | الإصدار المثبت |
|---|---|
| com.unity.inputsystem | 1.20.1 |
| com.unity.cinemachine | 3.1.8 |
| com.unity.cloud.gltfast | 6.21.0 |
| com.unity.ide.rider / ide.visualstudio | 3.1.0 / 2.0.26 (أدوات تطوير فقط) |
| Unity Editor | 6000.6.10f1 |

ملاحظة مهمة: **URP غير مثبت**، والمشروع حاليًا على Built-in Render Pipeline. الانتقال في مهمة مستقلة TASK-0001B (القسم 6).

## 2. Runtime

| المكتبة | الحالة | الإصدار / المصدر | مسموح في (asmdef) | نمط الاستخدام الإلزامي |
|---|---|---|---|---|
| URP + Shader Graph | Allowed Now (TASK-0001B) | الحزمة المرتبطة بـUnity 6.6، يُقفل في packages-lock | Presentation، Gameplay.Unity | نتائج القتال لا تعتمد على الكاميرا أو الـShader |
| Input System (EnhancedTouch) | Allowed Now | 1.20.1 | Gameplay.Unity فقط | خلف `IInputSource` و`TouchInputAdapter`؛ Movement وCombat لا يرون Touch API |
| Cinemachine 3 | Allowed Now | 3.1.8 | Presentation فقط | خلف `CameraRigAdapter` |
| UI Toolkit + Advanced Text Generator | Allowed Now (TASK-0005) | مدمج | UI | العربي عبر ATG (HarfBuzz/ICU)، dynamic font assets فقط؛ الشاشات عبر `UIFlowController` وViewModels؛ الشاشة لا تمنح ذهبًا |
| Unity Localization | Allowed Now (TASK-0005) | com.unity.localization 1.5.14؛ القفل وفق ADR-localization-dependencies | UI، Editor | النصوص في String Tables بمفاتيح ثابتة (`ui.run.start`)؛ لا نصوص نهائية في C#؛ JSON المحتوى يحمل `localization_key` فقط؛ العربية افتراضية |
| glTFast | Allowed Now (استيراد فقط) | 6.21.0 | Editor / الاستيراد | لا تحميل GLB وقت اللعب؛ Core لا يعتمد عليه؛ يُتحقق أن كود اللعبة لا يستدعيه في Runtime |
| Newtonsoft.Json | Allowed Now (TASK-0003) | com.unity.nuget.newtonsoft-json من Unity Registry، يُقفل الإصدار | Content، Infrastructure، Editor | خلف `IContentLoader` و`ISaveRepository`؛ DTOs عند الحدود ثم نماذج نطاق؛ ممنوع داخل محاكاة 120Hz وممنوع في Core |
| Unity Awaitable | Allowed Now | مدمج | Gameplay.Unity، Presentation، UI، Infrastructure | لا async في المحاكاة؛ العقود تستخدم Task/ValueTask؛ لا `async void`؛ التحميل قابل للإلغاء |
| Addressables | تبعية Localization مقفلة في P0؛ الاستخدام المباشر في P3 | 2.11.2 وفق ADR-localization-dependencies | Infrastructure، Editor للاستخدام المباشر في P3 | خلف `IAssetLoadingService`؛ لا إدراج مباشر في manifest أو استخدام API مباشر في P0 |
| SQLite | Approved for P3 بشرط ADR مستقل | المزوّد يُختار في ADR بعد اختبار Android ARM64 وiOS IL2CPP | Infrastructure فقط | خلف `ISaveRepository` |
| Unity LevelPlay (وسيط الإعلانات) | Approved for P7 | الإصدار يُقفل في P7 | Infrastructure فقط | خلف `IAdService`؛ مكافأة بعد تأكيد الاكتمال بمعرّف في RewardLedger؛ ضوابط GDD 13.1 |
| Unity External Dependency Manager (EDM) | Approved for P7 | حزمة Unity الرسمية (بديل EDM4U من Google المتوقف منذ 26 أكتوبر 2026) | Editor/Build | لا يُثبت EDM4U معه إلا بعد فحص توافق الوسيط |
| Unity IAP | Approved for P7 | com.unity.purchasing، يُقفل في P7 | Infrastructure فقط | خلف `IPurchaseService`؛ تحقق الإيصال قبل المنح؛ كل شراء في RewardLedger |
| Firebase Analytics + Crashlytics | Approved for P7 | يُقفل في P7 | Infrastructure فقط | خلف `IAnalyticsService` و`ICrashReporter`؛ موافقة الخصوصية أولًا |
| الاهتزاز | Allowed Now | كود خاص بلا مكتبة | Infrastructure / Platform | `IHapticsService` + `AndroidHapticsAdapter` و`IosHapticsAdapter` و`NullHapticsAdapter`؛ Combat يطلب `HapticEvent` فقط |
| Google Play Games / Game Center / Cloud Save | بعد الإطلاق + ADR | — | Infrastructure | — |

## 3. Editor وCI

| الأداة | الحالة | الإصدار | الاستخدام |
|---|---|---|---|
| Unity Test Framework | Allowed Now | Core Package مع 6000.6.10f1 | Sandspire.Tests.* |
| Performance Testing API | Allowed Now | Core Package | اختبارات الأداء |
| Unity Profiler + FrameTimingManager | Allowed Now | مدمج | القياس (Metrics Adapter) |
| Code Coverage | Approved for P1 | com.unity.testtools.codecoverage، يُقفل | CI |
| Memory Profiler | Approved for P1 | com.unity.memoryprofiler، يُقفل | Editor وQA |
| .NET SDK | Allowed Now (TASK-0001) | .NET 10 LTS، Patch مقفل في `global.json` | أداة التحليل خارج Unity |
| Microsoft.CodeAnalysis.CSharp | Allowed Now (TASK-0001) | NuGet، مقفل في `packages.lock.json` | طول الدوال والتعقيد ونطاق الاستخدام |
| Python | Allowed Now | 3.12.x مقفل | سكربتات CI |
| jsonschema (Python) | Allowed Now (TASK-0003) | مقفل مع Hash في `requirements.txt` | فحص JSON Schema في CI (لا تحقق Schema داخل اللعبة) |
| Blender | Allowed Now (P1) | إصدار مسجل في `tools.lock.json` | معالجة الأصول، **وتحويل خامات WebP إلى PNG** قبل الاستيراد (glTFast لا يقرأ EXT_texture_webp) |

تستخدم بوابة EditMode المستضافة مراجعة Unity Editor من `ProjectSettings/ProjectVersion.txt`.
تُتحقق بصمة SHA-256 المثبتة لمثبّت المحرر المستقل قبل تشغيله. تشمل البصمة المحرر وتبعيات التشغيل المرفقة.
يُتحقق من بصمة عميل الترخيص المرفق بصورة مستقلة قبل التفعيل وقبل إرجاع الترخيص.
يُثبّت كل من إجراءَي `checkout` و`upload-artifact` على SHA وفق [قرار استضافة Unity EditMode](ADR/hosted-unity-editmode.md).
تُحفظ أسرار حساب Unity حصرًا في بيئة `Unity ID` المقصورة على `main`.
تبقى إضافة تبعيات اللعبة خاضعة للقائمة المغلقة وموافقة المالك.

## 4. الممنوع صراحة

| الممنوع | البديل المعتمد |
|---|---|
| Zenject / Extenject / VContainer | Composition Root يدوي |
| UniTask | Unity Awaitable |
| DOTween / PrimeTween / أي Tween خارجي | USS Transitions + Animator + `UiTweenRunner` داخلي صغير (موقع، حجم، شفافية، لون فقط) |
| RTLTMPro / Arabic Support / عكس الحروف يدويًا | Advanced Text Generator |
| UnityGLTF أو أي مستورد GLB ثانٍ | glTFast |
| JsonUtility للعقود الرسمية | Newtonsoft.Json |
| NJsonSchema في Runtime | jsonschema في CI |
| AppLovin MAX / AdMob / وسيط ثانٍ | Unity LevelPlay (P7) |
| Google Play Billing مباشرة | Unity IAP (P7) |
| EDM4U كاعتماد جديد | Unity EDM (P7) |
| Node / gltf-transform / sharp | Blender Pipeline |
| مكتبات Event Bus خارجية | Typed Events داخلية |
| MessagePack / Protobuf / Odin Serializer | JSON |
| Visual Scripting / VFX Graph / DOTS Physics / AI Navigation / Animation Rigging / Recorder | C#، Particle System، حركة مخصصة، Blender Rig + Animator |
| مكتبات AI سلوك تجارية | EnemyAI الخاص بالمشروع |

## 5. وحدات Unity المدمجة

تُعطّل في PR مستقل بعد فحص المراجع والبناء: terrain، terrainphysics، vehicles، cloth، wind، xr، video، umbra، tilemap، vectorgraphics، unityanalytics، ai، physics2d، physicscore2d، tetgen. وتبقى physics (3D)، animation، audio، imageconversion، ui، uielements، jsonserialize، androidjni وما يلزم للبناء. معيار PASS: لا أخطاء ترجمة، لا Missing Components، لا مواد وردية، والحركة والبناء على Android ناجحة.

## 6. قفل الإصدارات وتحديثها

| الملف | الوظيفة |
|---|---|
| `ProjectSettings/ProjectVersion.txt` | إصدار Unity |
| `Packages/manifest.json` + `packages-lock.json` | حزم Unity (لا يُعدّل lock يدويًا) |
| `global.json` + `packages.lock.json` | .NET وNuGet |
| `requirements.txt` بـHashes | Python |
| `tools.lock.json` | Blender والأدوات الخارجية |
| `dependency-allowlist.json` | هذه القائمة بصيغة آلية |
| `THIRD_PARTY_NOTICES.md` | التراخيص |

- لا تحديث مكتبة داخل مهمة لعب؛ كل تحديث في PR مستقل بعنوان `dependency-update` مع مقارنة قبل/بعد واختبارات ونسخة تراجع.
- ممنوع `latest` والـWildcards والفروع العائمة؛ مصدر Git يحتاج Commit SHA ثابتًا.
- تحديث Unity Editor يحتاج ADR.
- وتيرة المراجعة: Allowlist كل PR، التراخيص والثغرات أسبوعيًا، Patch شهريًا، Minor كل 3 أشهر، Major بـADR.

## 7. بوابة التبعيات (DependencyGate) — أول فحص في CI

تفحص: manifest وlock، Embedded Packages، Scoped Registries، مصادر Git، ملفات asmdef، أي DLL داخل Assets، مجلدات Plugins (aar، jar، framework، xcframework)، NuGet، وPython.

تفشل عند: مكتبة خارج القائمة، إصدار مختلف، مصدر غير مصرح، DLL أو AAR غير مسجل، ترخيص غير معتمد، lock مفقود أو غير متسق، تغيير إصدار Unity بلا ADR، أو استخدام Namespace في مكان غير مسموح:
- `UnityEngine.InputSystem` في Gameplay.Unity فقط
- `Unity.Cinemachine` في Presentation فقط
- `UnityEngine.UIElements` في UI وEditor فقط
- `Newtonsoft.Json` في Content وInfrastructure وEditor فقط
- `UnityEngine.AddressableAssets` في Infrastructure وEditor فقط
- محظور تمامًا الآن: `DG.Tweening`، `Cysharp.Threading.Tasks`، `UnityEngine.Purchasing` و`Firebase.*` و`Unity.Services.LevelPlay` قبل P7

استثناء P0 المعتمد في `ADR/ADR-localization-dependencies.md` يسمح فقط بحافة الحزم المقفلة
`com.unity.localization` → `com.unity.addressables`، ومرجع `Unity.ResourceManager` الخارجي من
`Sandspire.UI` و`Sandspire.Editor` فقط عند استدعاءات Localization التي ترجع `AsyncOperationHandle`.
يمنع البوابة الإدراج المباشر لـAddressables في P0 والحواف الأخرى والمستهلكين غير المصرح لهم.
الاستخدام المباشر ومرجع API المباشر يبقيان في P3 وفق عقد Infrastructure وEditor أعلاه.

PR-006F ينفذ الاستثناء واختبارات السماح والمنع في DependencyGate و`FoundationLayout.cs`.
توضع حواف الاختبارات الداخلية المباشرة وحصص أسطرها، بما فيها المكتشفة أثناء التنفيذ، في
`TestAssemblyReferenceAllowlist.cs`؛ المراجع الخارجية تبقى في `FoundationLayout.cs`.
PR-025D يملك إدخال الحزم والقفل الدقيق وتفعيل المراجع وإثبات ترجمة استدعاءات UI وEditor.
يقارن PR-025D حل Unity الفعلي حرفيًا بالقائمة الكاملة المعتمدة في ADR، بما فيها الإصدارات والمصادر
وجميع الحواف ومراجع assemblies ومصادرها؛ عند أي اختلاف يوقف الإدخال ويبلغ `NEEDS_LIBRARY: yes`.

**شرط قبول TASK-0001:** DependencyGate يكتشف ويرفض حزمة تجريبية غير معتمدة دخلت من UPM ومن DLL ومن Native Plugin (اختبار السماح والمنع معًا).

## 8. متى تدخل كل مكتبة

| المرحلة | ما يُسمح بإدخاله |
|---|---|
| TASK-0001 | Allowlist، DependencyGate، .NET، Python |
| TASK-0001B | URP + Shader Graph، وتعطيل الوحدات غير المطلوبة |
| TASK-0002 / 0004 | لا مكتبات جديدة |
| TASK-0003 | Newtonsoft.Json وjsonschema |
| TASK-0005 (0.3) | UI Toolkit + Localization 1.5.14 + ATG؛ تبعية Addressables 2.11.2 المقفلة فقط وفق ADR |
| P1 | Code Coverage، Memory Profiler، Blender في الخط |
| P3 | إدراج Addressables المباشر واستخدام API في Infrastructure وEditor؛ SQLite بـADR مستقل |
| P7 | LevelPlay، EDM، Unity IAP، Firebase Analytics وCrashlytics |
| بعد الإطلاق | السحابة ولوحات الترتيب بـADR وموافقة خالد |
