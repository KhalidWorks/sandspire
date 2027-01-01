# بنية المشروع لوكلاء الذكاء الاصطناعي — Sandspire (v2)

كل من يعمل على المشروع وكيل ذكاء اصطناعي (الكتّاب: GPT-6 Luna وGPT-6.2 Terra وGPT-6.2 Sol في Codex؛ المراجع: Claude Sonnet 5.5؛ الوثائق: Claude)، وخالد هو المالك والمعتمد النهائي (غير مبرمج). هذه البنية اتُّفق عليها بين Claude وسول (ChatGPT) في جولتي نقاش، وهي ملزمة. GDD يحدد **ماذا** نبني، وهذا الملف يحدد **كيف**، و`docs/DEPENDENCIES.md` يحدد **بأي مكتبات**.

**الاختبار العملي لنجاح البنية:** إضافة العدو E29 أو الغرفة 121 لا تتطلب تعديل DashModel أو CombatResolver أو CompositionRoot، ما دام المحتوى يستخدم قدرات منفذة مسبقًا.

---

## 1. حدود الأحجام (يفرضها CI)

| النوع | المفضّل | الحد الصارم |
|---|---|---|
| C# منطق (الميزات النقية) | 100–250 سطر | **350** |
| C# MonoBehaviour / Unity Adapter | 80–180 | **250** |
| C# Composition | 80–200 | 300 |
| C# Editor Tools | 100–250 | 350 |
| C# اختبار | 100–300 | 400 |
| C# مولَّد (`*.g.cs`) | — | 600 (المولّد يقسم ما فوقه) |
| JSON تعريف عدو/مهارة/زعيم | 20–120 | 200 |
| JSON قالب غرفة | 30–180 | 300 |
| JSON توازن | 50–200 | 300 |
| UXML / USS | 50–200 / 80–250 | 300 / 400 |
| وثيقة عقد | 50–200 | 300 |

| مقياس داخل الكود | الحد |
|---|---|
| طول الدالة | مفضّل 5–25، **صارم 40** |
| معاملات الدالة | 4 |
| أنواع عامة top-level لكل ملف | 1 (وحتى 3 غير عامة) |
| حقول الصنف | 12 (DTO/Record حتى 20 بلا منطق) |
| تبعيات Constructor | 5 |
| دوال عامة لكل صنف | 10 |
| عمق التداخل | 3 |
| Cyclomatic / Cognitive Complexity | 10 / 15 |
| واجهات ينفذها الصنف | 3 |

**لا سقف لعدد الملفات.** العدد نتيجة طبيعية للحدود أعلاه (قد يصل 300–500 ملف). لا يُقسم كود بطريقة مصطنعة للالتفاف على الحدود.

---

## 2. التنظيم: Feature-first داخل طبقات

```
Assets/_Sandspire/
  Runtime/
    Foundation/            ← أدوات C# نقية (RNG حتمي، Vec2، Ids، Buffers)
    Contracts/             ← واجهات وأحداث وأشكال بيانات مشتركة؛ استثناء معتمد في الخطة: TypedEventBus النقي في PR-013
    Features/
      Movement/  { Core/ Unity/ Tests/ README.md }
      Combat/    { Core/ Unity/ Tests/ README.md }
      Skills/ Enemies/ Bosses/ Rooms/ Runs/ Progression/ Economy/  (نفس الشكل)
    Content/               ← تحميل التعريفات (Catalog)
    Gameplay.Unity/        ← ربط الميزات بعالم Unity
    Presentation/          ← Animation, Camera, VFX, Audio, Haptics
    UI/                    ← Screens (UXML+USS+Controller), HUD, Localization
    Infrastructure/        ← Save, Analytics, Ads, Purchases, Platform
    Composition/           ← GameCompositionRoot (النقطة الوحيدة للإنشاء والربط)
  Editor/                  ← Importers, Validators, Generators, BuildTools
  Generated/               ← مخرجات المولدات فقط (لا تعديل يدوي)
  Content/Data/            ← JSON مصدر الحقيقة للمحتوى
  Scenes/                  ← Bootstrap, MainMenu, Gameplay (ثلاثة فقط)
```

ملكية الوكيل تكون على **مجلد ميزة أو مهمة داخله**، لا على طبقة كاملة.

---

## 3. الوحدات (21 asmdef) ورسم التبعيات

A → B تعني A تعتمد على B. لا مرجع غير مذكور هنا إلا بـ ADR.

| # | Assembly | يعتمد على | Unity؟ |
|---|---|---|---|
| 1 | Sandspire.Foundation | — | لا |
| 2 | Sandspire.Contracts | Foundation | لا |
| 3 | Sandspire.Movement | Foundation, Contracts | لا |
| 4 | Sandspire.Combat | Foundation, Contracts, Movement | لا |
| 5 | Sandspire.Skills | Foundation, Contracts, Combat | لا |
| 6 | Sandspire.Enemies | Foundation, Contracts, Combat | لا |
| 7 | Sandspire.Bosses | Foundation, Contracts, Combat | لا |
| 8 | Sandspire.Rooms | Foundation, Contracts | لا |
| 9 | Sandspire.Economy | Foundation, Contracts | لا |
| 10 | Sandspire.Progression | Foundation, Contracts, Economy | لا |
| 11 | Sandspire.Runs | Foundation, Contracts (+ حتى 5 ميزات، **Orchestrator بحد 6**، ويفضّل واجهات Contracts) | لا |
| 12 | Sandspire.Content | Foundation, Contracts | لا (المستوردات في Editor) |
| 13 | Sandspire.Gameplay.Unity | Foundation + الميزات + Content + Contracts | نعم |
| 14 | Sandspire.Presentation | Foundation, Contracts | نعم |
| 15 | Sandspire.UI | Foundation, Contracts | نعم |
| 16 | Sandspire.Infrastructure | Foundation, Contracts, Economy | نعم |
| 17 | Sandspire.Composition | Foundation + الكل (مستثنى) | نعم |
| 18 | Sandspire.Editor | Foundation + الكل (Editor فقط) | نعم |
| 19–21 | Sandspire.Tests.Core / PlayMode / Editor | قوائم الحواف المباشرة في ADR-test-assembly-references | حسب النوع |

- سياسة قوائم حواف الاختبارات في `ADR/ADR-test-assembly-references.md` مقترحة؛ لا تفعّل قبل اعتماد خالد.
- بعد الاعتماد، ينشئ PR-006E `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
  لحواف الاختبارات الداخلية المباشرة وحصصها لكل من Tests.Core وTests.PlayMode وTests.Editor.
  يسند كل صف مستهلك الحواف اللازمة، بما فيها المكتشفة أثناء الإعداد أو التنفيذ، إلى حصته ويعتمد PR-006E عند الحاجة.
  يحدّث الصف القائمة ويولّد المخرجات وبصماتها في PR نفسه؛ المراجع الخارجية تبقى في `FoundationLayout.cs`.
  تبقى حدود الإنتاج وفحوص الدورات والمراجع المجهولة وحظر اعتماد الإنتاج على الاختبارات سارية.
- وفق ADR-0001، يجوز لكل assembly الاعتماد على Foundation؛ اعتُمد من خالد 2026-11-26.
- حد المراجع الداخلية المباشرة (غير Foundation وContracts): **4** للوحدات المنطقية، **6** لـRuns وPresentation وUI وInfrastructure، **10** لـGameplay.Unity لأنه طبقة الربط لكل الميزات، وComposition وEditor مستثنيان.
- الوحدات المنطقية (1–12) تفعّل `noEngineReferences`.
- **عكس التبعية:** Combat لا يعرف Skills. Combat يعرّف `IHitModifier` في Contracts، وSkills تنفذها، والربط في Composition Root.
- Rooms وBosses لا يعتمدان على Enemies؛ الربط الفعلي في Gameplay.Unity.
- Contracts لا تحتوي أي مرجع لوحدة أعلى منها.

---

## 4. الربط (Wiring)

- **Composition Root يدوي** + Constructor Injection. لا VContainer في البداية.
- ترتيب الإنشاء: الإعدادات والعقود ← الحفظ والمحفظة ← خدمات المحاكاة ← مدير الجولة ← العرض ← ربط UI ← بدء الجلسة.
- MonoBehaviours تأخذ مراجعها عبر `Initialize(...)`؛ لا بحث في `Awake()`.
- **ممنوع في Runtime:** Service Locator، Singletons عامة (`X.Instance`)، `FindObjectOfType`، `Resources.FindObjectsOfTypeAll`، الحقول الساكنة التي تحمل حالة.
- **النطاقات (Scopes):** Application ← Profile ← Run ← Room ← Entity. لا يحتفظ كائن بمرجع لنطاق انتهى.
- تعديلات Composition Root **تُسلسل** ولا تُنفذ بالتوازي.

- يربط Composition محول الإدخال بـ `ISimCommandSink` وPlayerMotor وDashModel وفق ADR-0007 قبل خطوة الحركة.

### الأحداث
- **Direct Calls** لكل ما يحتاج نتيجة أو يؤثر في القتال (مثل `CombatResolver.ApplyHit`). استعادة شحنة القتل تتم داخل تدفق القتال المحدد، لا عبر مستمع لحدث.
- **Typed Events** للإشعار بما حدث فعلًا: `readonly struct`، متزامنة، ترتيب مستمعين صريح، بلا تخصيص ذاكرة، بلا Reflection، ≤ 5 مستمعين لكل حدث محاكاة، ≤ 30 نوع حدث محاكاة، لا إعادة نشر متزامنة، إلغاء الاشتراك إلزامي بنهاية النطاق.
- **جدول ملكية الأحداث** (قسم الأحداث في `docs/CONTRACTS.md`): لكل حدث ناشر واحد ومستهلكون معلنون.

---

## 5. المحتوى بلا ملفات مركزية

- **JSON مصدر الحقيقة**: `Content/Data/{Enemies,Skills,Bosses,Towers,Rooms,Balance,Economy}/`، اسم الملف `<ID>_<snake_case>.json` (مثل `E01_sword_qarin.json`).
- **JSON Schema إلزامي** لكل نوع، بلا `additionalProperties`، مع Min/Max، ثم تحقق دلالي (المراجع، قابلية الغرفة).
- **ContentCatalogGenerator (Editor):** يقرأ JSON، يتحقق، يرتب بالمعرّف، ويولّد Catalog حتميًا. التشغيل مرتين = صفر اختلاف في Git. الـCatalog ليس مصدر حقيقة ويُعاد توليده.
- **ممنوع في Runtime:** اكتشاف المحتوى بـReflection أو `Type.GetType` أو `Activator.CreateInstance`.
- **السلوكيات Modules:** Approach، RangedAttack، Shield، Summon، Teleport، Flying، Charge، Repair… العدو تركيبة سلوكيات بالبيانات. سلوك جديد = وحدة جديدة باختبارات + تسجيلها في Manifest الميزة (يولّده المولد).
- **الزعماء:** BossDefinition ← PhaseDefinitions ← AttackPatterns ← Behavior Modules. لا صنف ضخم لكل زعيم.
- **الإصدارات منفصلة:** schema_version، content_version، balance_version، generator_version، save_schema_version، وكلها في `content-manifest.json` مع بصمات الملفات.
- الترحيل أحادي الاتجاه (v1→v2) بملف Migration وعينات قبل/بعد واختبار.

---

## 6. ملفات Unity (المشاهد والـPrefabs)

| النوع | الإنشاء | التعديل المتزامن |
|---|---|---|
| JSON الغرف | نصي | ملفات مختلفة مسموحة |
| ScriptableObjects المولدة | Importer | ممنوع يدويًا |
| Prefabs الأعداء المتكررة | قالب أساس + توليد | حسب الملكية |
| Prefabs فنية مميزة | Unity Editor مع توثيق | قفل لكل أصل |
| المشاهد الثلاثة | في المستودع | مالك واحد (Architect) |
| مصادر Blender | ملفات مستقلة | قفل لكل أصل |

- Gameplay.unity شبه ثابت: GameRoot، CameraRig، UI Root، Lighting، RoomMountPoint، PresentationRoot. الغرف تُبنى من بياناتها، ولا يفتح وكيل المحتوى المشهد.
- Git: Force Text، Visible Meta، UnityYAMLMerge، LFS للثنائيات، `.meta` دائمًا مع أصلها، لا تعديل يدوي لـYAML مولّد.
- التوليد حتمي: معرف ثابت، GUID محفوظ، ترتيب مستقر، بلا تواريخ أو عشوائية.

---

## 7. الأداء داخل البنية (120Hz)

- محاكاة 120Hz، ≤ 1.5ms CPU للخطوة، ≤ 3ms لكل إطار عند 60 FPS، **0B GC** في الخطوة المستقرة والاندفاع والضربة والأحداث.
- سعات أولية: 128 حدث قتال/خطوة، 512 لطابور الغرفة، عمق آثار ثانوية 4. تجاوز السعة في الاختبار = خطأ حرج وفشل (لا حذف صامت لحدث ضرر أو موت).
- ممنوع في Hot Path: LINQ، Reflection، `GetComponent` المتكرر، دمج النصوص، Logging لكل إطار، Boxing، `new List` لكل تحديث، Closures، async. `foreach` مسموح بعد التحقق.
- AI عالي المستوى 10–20Hz، بحث الأهداف 5–10Hz، الحركة والتصادم ومؤقتات القتال 120Hz.

---

## 8. التسمية والأسلوب

Namespaces `Sandspire.<Feature>.<Area>`، أصناف/دوال/خصائص PascalCase، حقول خاصة `_camelCase`، واجهات `I...`، اختبارات `Scenario_ExpectedResult`، ملفات مولدة `*.g.cs`، ملف C# = اسم نوعه. ممنوع `Common.cs` و`Misc.cs` و`GlobalConstants.cs` وأسماء Helper/Utility العامة. file-scoped namespaces، `sealed` و`readonly` افتراضيًا، لا `catch {}` فارغ، لا `async void`، لا `#pragma warning disable` بلا سبب ورقم مهمة. صفر تحذيرات **جديدة** (Baseline محفوظ).

> استثناء معتمد: قاعدة file-scoped namespaces معلّقة ما دام المشروع يترجم بـ C# 9؛ استخدم block-scoped namespaces. انظر `docs/ADR/ADR-csharp9-block-namespaces.md`.

---

## 9. CI والحوكمة

- قبول هاتف Gate 0 ومدخلات الدليل في ADR-0007؛ تأجيل Foundation وحدوده في ADR-0006.
- شرط نشر تصحيح التصويب قبل الإفلات وتجربة ضبطه على الهاتف في [ADR-0008](ADR/0008-aim-correction-publication.md).
- إنشاء الأصول المتسلسلة بمحرر Unity على GitHub، وحدوده ومحاولاته المرخصة، في [ADR-0009](ADR/0009-hosted-unity-authoring.md).

| المرحلة | الفحوص | الهدف الزمني |
|---|---|---|
| Fast Checks | الأسطر، الدوال، التعقيد، Schema، المعرفات، التبعيات، README، ملفات مولدة غير معدلة | 2 د |
| Compile | ترجمة Assemblies | 5 د |
| EditMode | منطق | 5 د |
| PlayMode Smoke | دورة غرفة | 10 د |
| Content Validation | كل المحتوى + قابلية الغرف | 5 د |
| Android Build | بناء تجريبي | ≤ 30 د |

- فحص الدوال والتعقيد بأداة **.NET + Microsoft.CodeAnalysis** خارج Unity (`tools/analyzer/`).
- اعتمد خالد المسار الثاني في 2026-12-19 عند 03:25Z («الطريق الثاني، نفحصها بالعادي وأجرب على جوالي»)،
  ووافق على توسيع نطاق الفحص قرابة 11:15Z («وافقت، وسّع الفحص العادي وكمل»).
  يشغّل المسار مجموعة EditMode العادية كاملةً على رأس المرشح المستضاف بعد مراجعته، بما في ذلك التغييرات التنفيذية
  المؤهلة. وبعد دمج السلسلة حتى PR-008C، يصدر خالد حكم قبول واحد بعد تجربة النسخة على هاتفه.
  يتطلب حذف عيّنة PR-005G الاختبارية ضمن النطاق المحدد، وانتقال حزم URP في PR-007A، والنقل الذري في PR-008B،
  تأهيلًا موثقًا قبل السماح بالتشغيل لكل تغيير ضمن نطاقه. يحدد [قرار استضافة Unity EditMode](ADR/hosted-unity-editmode.md) شروط الأهلية والتأهيل.
  يُشغّل سير العمل بالطلب فقط، ويطلقه المتحكم وحده من `main` المحمي على مشغّل Windows مستضاف أحادي الاستخدام.
  يُفعّل الترخيص قبل جلب المرشح، وتبقى بيانات الاعتماد في خطوة التفعيل ضمن بيئة `Unity ID` المقصورة على `main`.
  تعمل الاختبارات بحساب منفصل غير إداري مع حظر الاتصال الصادر، وتبقى حالة التفعيل وخطوة رفع النتائج خارج صلاحياته.
  يراجع Sonnet وCodex رأس المرشح الدقيق. يربط إيصال الاختبار الدليل المحلي والنتيجة بالـSHA الدقيق لكل من المرشح
  والأساس وبمحاولة المتحكم والتشغيل.
  يثبت إيصال مستقل خلو مقعد الترخيص ويرتبط بمحاولة المتحكم والتشغيل نفسه.
  يصدر هذا الإيصال عن استعلام `--showEntitlements` دون بيانات اعتماد، وفق قرار الاستضافة.
  يحمي المقعد حجز دائم يديره المتحكم وسقف إشغال يومي بتوقيت UTC. يمنع مفتاح الإيقاف الدائم الطلبات الجديدة،
  ويعطّل سير العمل ويلغي التشغيلات النشطة والمنتظرة.
  تبقى الاستضافة معطلة حتى اكتمال التأهيل. يحجز المتحكم المرشح عند تعطل المسار المستضاف الحصري أو عدم أهليته،
  أو عند غياب الدليل المطلوب. ويعزل مقعد الاستضافة عند تعذّر إثبات حالة الترخيص. تشغيل Unity على حاسوب المالك محظور.
- **الكتّاب حسب التعقيد:** Luna 6 للأغلب (المحتوى، الواجهات، المؤثرات، المهارات، الأعداء، الزعماء)، Terra 6.2 للتعقيد المتوسط (الحركة، القتال، الأنظمة، المحولات، الأدوات)، Sol 6.2 للمعقد جدًا (الزمن، الأحداث، التصادم، الحفظ، المال، المولدات، المشتريات). الكاتب محدد لكل PR في `docs/PR_PLAN.md`.
- **المراجعة:** Claude Sonnet 5.5 يراجع كل PR، وهو من عائلة مختلفة عن الكتّاب. أي P0/P1 تمنع الدمج، وأي commit بعد المراجعة يعيد التحقق. **خالد وحده يعتمد الدمج** بعد تقرير PASS موثق.
- **حماية main:** Actions والـhooks فحص لاحق لا حماية. المطلوب: Branch Protection (يحتاج GitHub Pro لمستودع خاص)، أو منع صلاحية الكتابة المباشرة على main عن الوكلاء (قرار مفتوح لخالد).
- 3 مهام تنفيذية متوازية كحد أولي + مراجع. لا يتشارك وكيلان ملفًا، ولا يغيّر PRان متوازيان عقدًا واحدًا. العقود تُراجع قبل الميزات المعتمدة عليها.
- ملف المهمة يحدد: بند GDD، السبب، المسموح والمحظور، العقود، معايير القبول، الاختبارات، التحقق المرئي، والتراجع.
- يستخدم إعداد المهمة القالب في `docs/tasks/README.md`، ويحدد صف الخطة واعتمادياته وبواباته وحصصه ومساراته.
  ينسق الكاتب تعديلات الصفوف في مطالبة وثائق؛ يرسم المتحكم نسختي الخطة معًا ويتحقق من تطابقهما ومجاميع المراحل.
  تبقى المراجعات وSHAs المراجعة وإدراج Evidence والدمج للمتحكم.
- كل مهمة توليد تسجل جميع مخرجات `check_generated.py` المضافة والمعدلة والمحذوفة، بما فيها `.meta`،
  في نطاقها وتسليمها. تُولّد المخرجات مع حفظ GUIDs القائمة، ثم يُجدّد `tools/ci/generated_baseline.json`
  في PR نفسه بإضافة البصمات الجديدة وتحديث المتغيرة وإزالة سجلات المحذوفات.
- بوابة مهام `tools/ci/` تشغّل أدوات main؛ لا تُطبق تغييرات الأدوات في البوابة إلا بعد الدمج.
  لا تكتب اختبارات تؤكد تغييرات قائمة فحوص الفرع نفسه؛ يوضح قالب المهمة التحقق المحلي المطلوب.
- **الوكيل لا يمنح نفسه PASS النهائي.** تقرير التسليم: Task، Scope، Commit SHA، الملفات، الاختبارات الجديدة، النتائج الحقيقية، البناء، المتبقي، المراجع، الحالة.
- إصدارات الأدوات مثبتة (Unity، الحزم، .NET، Python، Schema Validator، Blender، Analyzers، Actions بـSHA). لا يرفع وكيل إصدار أداة في مهمة محتوى.
- أسرار البناء ومفاتيح التوقيع خارج المستودع ولا يصلها وكيل.

---

## 10. قبل أول سطر كود: وثيقة العقود الموحدة

وثيقة واحدة قصيرة `docs/CONTRACTS.md` (ADR-0001، حوالي 450 سطرًا) بأربعة أقسام:

| القسم | المحتوى |
|---|---|
| المحاكاة والزمن | ترتيب تحديث الأنظمة، مصدر الزمن، الخطوات، Hit-stop، هبوط FPS، دقة التصادم، ترتيب الضرر والمهارات، Replay |
| ملكية الحالة والمعرّفات | مالك واحد لكل حالة قابلة للتغير، وأنواع المعرّفات (content_id، entity_id، run_id، room_instance_id، dash_id، event_id، transaction_id) |
| المحتوى | Schemas، المعرّفات، المولد، الإصدارات، الترحيل |
| الأحداث | كل حدث: الناشر الوحيد، المستهلكون، البيانات، الترتيب |

Claude يكتب المسودة، وسول يراجعها مقابل GDD، وخالد يعتمد. **لا تبدأ TASK-0001 قبل اعتمادها.** الوثيقة تُحدَّث بـADR جديد عند الحاجة، ولا تُكتب تفاصيل لم يحتجها كود بعد.

## 10.1 سياسة الاختبارات

- صفوف التنفيذ تختبر المشي بلا شحنات والكبح والحافة وعزل UI والترقية بلا اندفاع مكرر والترتيب والإعادة ورفض الإصدارات؛ بذور ثابتة وزمن محقون. تفاصيل ADR-0007.

الهدف لعبة تنلعب، مو اختبارات تنجح. الاختبارات الآلية 15–20% من مجموع الأسطر:
- **إلزامية** حيث الخطأ صامت: الحفظ والترحيل، العملات والمكافآت، المشتريات والإعلانات وحدودها، حساب الضرر، الحتمية والزمن، المحتوى والمعرّفات، التصادم، مدقق الغرف، سحب المهارات، المولّدات الحتمية. المال والحفظ والتصادم والمولّدات **بلا سقف نسبي**.
- **قليلة** لمنطق اللعب (الحركة، القتال، المهارات، الأعداء، الزعماء، الغرف): الحالات الأساسية وحالة حافة أو اثنتان.
- **ممنوعة** لما تحكم عليه العين: الواجهات، الإحساس، الكاميرا، المؤثرات، الصوت، الأصول، بيانات المحتوى (يكفيها مدقق Schema). هذه تُجرب على المحاكي برأي خالد.
- **طبقة Unity والمحرر:** فقط ما لا تكشفه العين (اصطدامات مفقودة، مراجع Prefab مكسورة، ثبات GUID).
- نقل 0.2 يحتفظ بـGolden Trace لخمسة سيناريوهات، وحالات حواف الحركة 10–15 حالة (≤ 200 سطر).
- الاختبار داخل نفس PR الكود. المراجع يرفض الاختبارات المكررة أو التي تختبر شكلًا بصريًا.
- التقدم يُقاس بنسخة تُلعب: كل مرحلة تنتهي بـAPK يجربه خالد.

## 11. ترتيب التأسيس

1. وثيقة العقود الموحدة (ADR-0001، `docs/CONTRACTS.md`).
2. **TASK-0001 Foundation:** المجلدات و21 asmdef ورسم التبعيات وComposition Root فارغ وFast Checks وDependencyGate (`docs/DEPENDENCIES.md`).
3. **TASK-0001B:** الانتقال من Built-in إلى URP وتعطيل وحدات Unity غير المطلوبة، مع نسخة مرجعية قبل التحويل.
4. **TASK-0002:** نقل نموذج 0.2 بلا تغيير سلوك + Golden Tests + مقارنة سلوكية آلية بنفس المدخلات بين القديم والمنقول، مع نسخة مرجعية قابلة للاسترجاع.
5. **TASK-0003:** Balance JSON + Schema + Generated Catalog.
6. **TASK-0004:** فصل PlayerMotor عن HeroController.
7. **TASK-0005:** إعدادات إحساس 0.3 واختبار الهاتف.
