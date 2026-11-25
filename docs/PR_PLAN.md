# خطة الـPRs الكاملة — شظايا السراب

أعدّها Claude وراجعها سول (ChatGPT) جولة كاملة، ودُمجت تصحيحاته. المرجع: `docs/GDD-v2.0.md` (ماذا)، `docs/ARCHITECTURE.md` (كيف)، `docs/DEPENDENCIES.md` (بأي مكتبات).

**هذه خريطة نطاق، لا التزام بعدد أسطر.** إذا تحقق المطلوب بأسطر أقل فهذا أفضل. يُسمح بتقسيم PR أو إلغائه إذا أثبت التنفيذ ذلك، وكل تقرير تسليم يسجل الحجم الفعلي والفرق عن التقدير. اكتمال المشروع يُقاس بمعايير GDD والاختبارات وبوابات القبول، لا بالأسطر.

## 1. الملخص

| المرحلة | PRs | كود | اختبارات | المجموع | النطاق | بوابة الخروج |
| --- | --- | --- | --- | --- | --- | --- |
| العقود (قبل أي كود) | 4 | 950 | 0 | 950 | PR-001–PR-004 | اعتماد خالد للعقود |
| التأسيس | 18 | 4,500 | 2,540 | 7,040 | PR-005–PR-022 | CI أخضر + DependencyGate يرفض حزمة تجريبية + 0.2 منقول بلا تغيير سلوك |
| P0 تثبيت النموذج والحركة | 21 | 5,650 | 3,300 | 8,950 | PR-023–PR-043 | Gate 0 (GDD 15.7) |
| P1 شريحة القتال | 40 | 10,200 | 5,330 | 15,530 | PR-044–PR-083 | Gate 1: متعة القتال |
| P2 البرج الأول (وادي الصخور) | 44 | 12,200 | 7,410 | 19,610 | PR-084–PR-127 | Gate 2: البرج الأول |
| P3 الأنظمة المشتركة | 23 | 6,440 | 4,000 | 10,440 | PR-128–PR-150 | الأنظمة مستقرة + iOS/Android حفظ |
| P4 البرجان 2 و3 | 21 | 7,090 | 2,620 | 9,710 | PR-151–PR-171 | Gate 3: قابلية التوسع |
| P5 الأبراج 4–6 | 29 | 9,710 | 3,170 | 12,880 | PR-172–PR-200 | 6 أبراج مكتملة |
| P6 الأبراج 7–10 | 37 | 12,370 | 3,760 | 16,130 | PR-201–PR-237 | Gate 4: الحملة كاملة |
| P7 الموافقة والربح والـBeta | 12 | 3,120 | 1,460 | 4,580 | PR-238–PR-249 | اختبار مغلق ناجح |
| P8 مرشح الإطلاق | 5 | 1,350 | 300 | 1,650 | PR-250–PR-254 | Gate 5: النشر |
| **المجموع** | **254** | **73,580** | **33,890** | **107,470** | | |

المنفذ الأساسي: Claude 157 PR، Codex 97 PR، والمراجع دائمًا الوكيل الآخر. من الأسطر تقريبًا 16,620 سطر بيانات JSON للمحتوى، والباقي كود C# وأدوات.

**البوابات توقف الخطة فعليًا:** إذا فشلت Gate 1 (القتال غير ممتع) لا نبدأ البرج الأول، وإذا فشلت Gate 2 لا نبدأ إنتاج الأبراج التسعة، حتى لو اكتملت أرقام الـPRs.

**الإصلاحات ليست PRs مرقمة مسبقًا:** كل خلل يظهر في Alpha وBeta والمرشح النهائي يأخذ PR خاصًا به بحسب خطورته ونطاقه. نحجز لها سعة تقديرية تقارب 4,000–6,000 سطر خارج هذا الجدول.

## 2. سياسة حجم الـPR

| نوع الـPR | المفضّل | الحد |
| --- | --- | --- |
| منطق C# | ≤ 400 سطر تغيير | 600 |
| منطق مع اختبارات | ≤ 500 | 800 استثنائيًا |
| اختبارات فقط | ≤ 500 | 800 |
| JSON محتوى (ملف مستقل لكل عنصر) | ≤ 700 | 1,000 |
| واجهات UXML/USS | ≤ 500 | 800 |
| إعدادات Unity / أصول ثنائية / ملفات مولدة | لا تُقاس بالأسطر | مراجعة Diff خاصة |

من 501 إلى 800 سطر يحتاج تبريرًا في وصف الـPR وموافقة المراجع، وفوق 800 تقسيم إلزامي. الإضافة والحذف يُحسبان منفصلين. كل PR يُبنى ويُختبر منفردًا.

## 3. التوازي والمنفذين

حد أقصى 3 PRs تنفيذية مفتوحة: **Worker A** Core/Infrastructure، **Worker B** Content/Art، **Worker C** UI/اختبارات مستقلة (يمكن تشغيل عمليتين من نفس الأداة بفروع وWorktrees منفصلة).

ممنوع بالتوازي: تعديل Contracts مع عمل يعتمد على نسختها القديمة، PRان على `Gameplay.unity`، وكيلان على ملف التوازن المركزي، تحديث URP مع إعادة بناء نفس المواد، RewardLedger وSaveRepository معًا بلا عقد معاملات ثابت. لا يكفي اختلاف أسماء الملفات؛ يجب ألا يتعارض PRان في العقد أو الحالة.

المنفذ لا يكون مراجع نفس الـPR. أي commit بعد PASS يلغي المراجعة على الـSHA السابق. التغييرات على Contracts أو Save أو Billing تحتاج مراجعة أشد. وخالد يوافق على الدمج بعد تقرير فيه: المنفذ، المراجع، الـSHA، نتيجة البناء، عدد الاختبارات، الأدلة، والحجم الفعلي.

## 4. رموز المكتبات

| الرمز | المكتبة |
| --- | --- |
| C# | C# نقي (بدون مكتبات) |
| UE | UnityEngine |
| IS | Input System 1.20.1 |
| CM | Cinemachine 3.1.8 |
| URP | URP + Shader Graph |
| UITK | UI Toolkit + ATG |
| LOC | Unity Localization |
| NJ | Newtonsoft.Json |
| GLTF | glTFast 6.21.0 (Editor) |
| ADDR | Addressables |
| UTF | Unity Test Framework |
| PERF | Performance Testing API |
| COV | Code Coverage |
| MEMP | Memory Profiler |
| NET | .NET 8 + Microsoft.CodeAnalysis |
| PY | Python 3.12 |
| JSON | PY + jsonschema (ملفات بيانات JSON) |
| BPY | Blender (bpy) |
| GHA | GitHub Actions |
| LP | Unity LevelPlay |
| EDM | Unity EDM |
| IAP | Unity IAP |
| FB | Firebase Analytics/Crashlytics |
| AJNI | AndroidJNI (مدمج) |
| Xcode | أدوات بناء وتوقيع Apple |

رمز UE لا يعني السماح بأي API من أي وحدة؛ حدود كل asmdef في ARCHITECTURE القسم 3 وDEPENDENCIES القسم 7.

## 5. الخطة التفصيلية


### العقود (قبل أي كود)

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-001 | Docs | ADR-0001 عقد المحاكاة (الزمن، الخطوات، Hit-stop، ترتيب الأنظمة، Replay) | Claude | 250 | 0 | — |
| PR-002 | Docs | ADR-0002 ملكية الحالة وأنواع المعرّفات | Claude | 200 | 0 | — |
| PR-003 | Docs | ADR-0003 عقد المحتوى (Schemas، المعرّفات، المولد، الإصدارات) | Claude | 300 | 0 | — |
| PR-004 | Docs | ADR-0004 جدول ملكية الأحداث | Claude | 200 | 0 | — |

### التأسيس

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-005 | Foundation | المجلدات و21 asmdef بمولد حتمي + اختبار DAG + Composition Root فارغ + README | Codex | 300 | 60 | UE |
| PR-006 | CI | فحوص سريعة: حدود الأسطر لكل نوع، README، الملفات المولدة | Codex | 300 | 150 | PY |
| PR-007 | CI | أداة تحليل C#: طول الدالة، التعقيد، المعاملات، الحقول | Codex | 380 | 200 | NET |
| PR-008 | CI | أداة تحليل C#: نطاق Namespaces + noEngineReferences + مراجع asmdef | Codex | 250 | 150 | NET |
| PR-009 | CI | DependencyGate: Allowlist + فحص UPM وDLL وPlugins + اختبار رفض | Codex | 380 | 200 | PY |
| PR-010 | CI | GitHub Actions + قالب PR + فحص التقرير ونطاق التعديل وSHA المراجع | Codex | 260 | 100 | GHA, PY |
| PR-011 | Unity | انتقال URP فقط + صور مرجعية قبل/بعد | Codex | 150 | 50 | URP |
| PR-012 | Unity | تعطيل وحدات Unity غير المطلوبة بعد فحص المراجع | Codex | 150 | 100 | UE |
| PR-013 | Unity | نقل نموذج 0.2 للهيكل بلا تغيير سلوك + Golden Tests (مقارنة قبل/بعد URP) | Codex | 300 | 300 | UE, UTF |
| PR-014 | Unity | مقارنة سلوكية آلية (نفس المدخلات، القديم مقابل المنقول) | Codex | 200 | 200 | C#, UTF |
| PR-015 | Unity | run_tests.ps1 + build.ps1 كـCLI موحد + تقرير نتائج | Codex | 250 | 0 | UTF |
| PR-016 | Foundation | DeterministicRng بتيارات منفصلة | Codex | 200 | 150 | C# |
| PR-017 | Foundation | Vec2 والرياضيات بلا Unity | Codex | 250 | 150 | C# |
| PR-018 | Foundation | المعرّفات النوعية (ContentId، EntityId، DashId…) | Codex | 200 | 120 | C# |
| PR-019 | Foundation | Buffers وPools نقية بلا تخصيص ذاكرة | Codex | 250 | 150 | C#, PERF |
| PR-020 | Foundation | FixedStepClock 120Hz + Hit-stop + overrun | Codex | 250 | 180 | C# |
| PR-021 | Contracts | ناقل الأحداث النوعي (readonly struct، 0B، ترتيب صريح) | Codex | 280 | 200 | C#, PERF |
| PR-022 | Foundation | واجهة Logging بلا تخصيص في الحلقة | Codex | 150 | 80 | C# |

### P0 تثبيت النموذج والحركة

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-023 | Content | JSON Schemas: balance + enemies + skills | Claude | 350 | 0 | JSON |
| PR-024 | Content | JSON Schemas: rooms + towers + bosses + economy | Claude | 400 | 0 | JSON |
| PR-025 | CI | مدقق المحتوى: Schema + المراجع + المعرّفات المكررة | Codex | 300 | 180 | PY, JSON |
| PR-026 | Content | ContentJsonLoader + DTOs + تحويل لنماذج النطاق | Claude | 350 | 200 | NJ |
| PR-027 | Editor | ContentCatalogGenerator حتمي (تشغيلين = صفر فرق) | Claude | 380 | 200 | NJ, UE |
| PR-028 | Content | content-manifest + الإصدارات الخمسة + البصمات | Claude | 200 | 100 | NJ, PY |
| PR-029 | Content | balance/combat.json + CombatSettings (أرقام GDD 4) | Claude | 250 | 100 | NJ |
| PR-030 | Movement | DashModel في وحدة Movement + اختبارات | Codex | 300 | 250 | C# |
| PR-031 | Movement | PlayerMotor: الجاذبية والسقوط والهبوط | Codex | 320 | 280 | C# |
| PR-032 | Movement | SweptCollision نقي + عقد ICollisionWorld | Codex | 320 | 300 | C# |
| PR-033 | Movement | التمسك بالجدار والانزلاق | Codex | 250 | 200 | C# |
| PR-034 | Movement | إبطاء التصويب ورصيده | Codex | 200 | 150 | C# |
| PR-035 | Movement | مساعد التصويب | Codex | 250 | 200 | C# |
| PR-036 | Movement | حالات الحواف (زوايا، جداران، منصة ضيقة، عدو خلف جدار) | Codex | 0 | 400 | C#, UTF |
| PR-037 | Gameplay.Unity | TouchInputAdapter (EnhancedTouch) | Codex | 220 | 120 | IS, UTF |
| PR-038 | Gameplay.Unity | HeroController محوّل + UnityCollisionWorld (SphereCast) + MotorSnapshot | Codex | 280 | 140 | UE, UTF |
| PR-039 | Presentation | خط التصويب ونقطة الهبوط | Claude | 200 | 60 | UE, URP |
| PR-040 | Presentation | CameraRigAdapter (اتباع عمودي، اهتزاز، تكبير) | Claude | 250 | 80 | CM |
| PR-041 | UI | لوحة إعدادات الإحساس (3 إعدادات متباينة) — 0.3 | Claude | 300 | 100 | UITK |
| PR-042 | Infrastructure | Metrics: Input→Sim منفصل عن Input→Render + عينات الأداء | Codex | 280 | 120 | UE |
| PR-043 | Infrastructure | LocalAnalyticsService (ملفات قياس) | Codex | 250 | 120 | NJ |

### P1 شريحة القتال

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-044 | Combat | HitCandidate + HitRegistry (إصابة واحدة لكل اندفاعة) | Codex | 250 | 200 | C# |
| PR-045 | Combat | DamageCalculator والسقوف (GDD 8.5) | Codex | 250 | 250 | C# |
| PR-046 | Combat | CombatResolver (منسق دورة الضربة) | Codex | 320 | 280 | C# |
| PR-047 | Combat | ComboTracker والنقاط | Codex | 250 | 200 | C# |
| PR-048 | Combat | PlayerState: القلوب والحصانة والحاجز | Codex | 280 | 220 | C# |
| PR-049 | Combat | IHitModifier وخط معالجة المعدّلات | Codex | 200 | 150 | C# |
| PR-050 | Combat | التأثيرات: الإطار + الحرق | Codex | 300 | 200 | C# |
| PR-051 | Combat | التأثيرات: البرودة والتجمد والكهرباء | Codex | 300 | 220 | C# |
| PR-052 | Enemies | EnemyState + EnemyDefinition | Claude | 280 | 180 | C# |
| PR-053 | Enemies | إطار وحدات السلوك + جدولة 10–20Hz | Claude | 320 | 220 | C# |
| PR-054 | Enemies | سلوك الاقتراب والضربة القريبة | Claude | 250 | 180 | C# |
| PR-055 | Enemies | سلوك الرمي والمقذوفات والإنذار | Claude | 300 | 220 | C# |
| PR-056 | Enemies | سلوك الدرع الأمامي | Claude | 250 | 180 | C# |
| PR-057 | Gameplay.Unity | EnemyAgent + Pooling | Codex | 250 | 120 | UE, UTF |
| PR-058 | Editor | مولّد Prefabs الأعداء من البيانات | Claude | 300 | 120 | UE |
| PR-059 | Content | بيانات E01–E03 | Claude | 200 | 60 | JSON |
| PR-060 | Rooms | نموذج الغرفة النصية + المحلل | Claude | 280 | 220 | C# |
| PR-061 | Gameplay.Unity | RoomBuilder (منصات، جدران، نقاط ظهور) | Codex | 300 | 120 | UE, UTF |
| PR-062 | Rooms | الجدران والصخور القابلة للكسر | Claude | 220 | 150 | C# |
| PR-063 | Rooms | أهداف الغرفة: القضاء على الجميع، المخرج | Claude | 250 | 180 | C# |
| PR-064 | Art | خط Blender: تنظيف GLB وتحويل WebP→PNG | Claude | 300 | 0 | BPY |
| PR-065 | Art | خط Blender: LOD والتصدير + سجل الحقوق | Claude | 280 | 0 | BPY, PY |
| PR-066 | Art | فحص تراخيص الأصول + Asset Manifest في CI | Claude | 250 | 150 | PY |
| PR-067 | Presentation | Toon Shader + Outline انتقائي | Claude | 150 | 0 | URP |
| PR-068 | Presentation | AnimatorBridge (Mecanim) للبطل | Claude | 280 | 100 | UE |
| PR-069 | Editor | توليد Animator Controller للبطل (Editor API) | Claude | 250 | 60 | UE |
| PR-070 | Presentation | آثار السيف والاندفاع | Claude | 200 | 40 | UE, URP |
| PR-071 | Presentation | ShatterPool + شظايا معدّة للفصائل | Claude | 300 | 100 | UE |
| PR-072 | Presentation | مؤثرات الإصابة (Pool) | Claude | 220 | 60 | UE |
| PR-073 | Infrastructure | HapticsService (Android JNI + iOS أصلي + Null) | Codex | 300 | 100 | AJNI, UE |
| PR-074 | Presentation | AudioService + Mixer + Pool | Claude | 300 | 100 | UE |
| PR-075 | Presentation | ربط مؤثرات صوت P0 | Claude | 180 | 40 | UE |
| PR-076 | Presentation | اهتزاز الكاميرا والوميض + خيارات الوصول | Claude | 200 | 60 | CM, UE |
| PR-077 | UI | UIFlowController + الملاحة + ViewModel | Claude | 320 | 150 | UITK |
| PR-078 | UI | Localization + ATG + الخطوط + جداول النصوص | Claude | 250 | 80 | LOC, UITK |
| PR-079 | UI | HUD (قلوب، شحنات، تقدم، سلسلة) | Claude | 320 | 120 | UITK |
| PR-080 | Content | 3 غرف Slice: حركة خالصة، سلسلة قتل، درع/خطر | Claude | 300 | 0 | JSON |
| PR-081 | QA | مشهد PlayMode Smoke لدورة غرفة | Codex | 0 | 300 | UTF |
| PR-082 | Infrastructure | CodeCoverage + MemoryProfiler في CI | Codex | 150 | 0 | COV, MEMP |
| PR-083 | QA | أتمتة قياس الأداء على Android فعلي وربطها بالـCommit | Codex | 300 | 200 | PERF, UTF |

### P2 البرج الأول (وادي الصخور)

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-084 | Runs | عقد نقاط استكمال الجولة وملكية حالة الحفظ | Codex | 180 | 170 | C# |
| PR-085 | Runs | RunState + آلة حالات الجولة | Codex | 320 | 280 | C# |
| PR-086 | Gameplay.Unity | RunDirector | Codex | 250 | 120 | UE, UTF |
| PR-087 | Runs | المفترقات والنسخ الخطرة | Codex | 250 | 200 | C# |
| PR-088 | Rooms | الأهداف: المفاتيح، الحماية، الهروب، ميزانية الاندفاع | Codex | 300 | 220 | C# |
| PR-089 | Rooms | إطار الأخطار البيئية | Codex | 280 | 200 | C# |
| PR-090 | Rooms | انتقالات الغرف والظهور | Codex | 250 | 150 | C#, UE |
| PR-091 | Rooms | RoomValidator الساكن | Codex | 320 | 250 | C# |
| PR-092 | Rooms | RoomValidator الديناميكي (محاكاة مسارات) | Codex | 350 | 280 | C# |
| PR-093 | Rooms | RoomGenerator (اختيار القوالب والقواعد) | Codex | 320 | 280 | C# |
| PR-094 | CI | validate_rooms في CI | Codex | 150 | 60 | PY |
| PR-095 | Skills | SkillCatalog + المستويات | Claude | 280 | 200 | C# |
| PR-096 | Skills | SkillDraft (الندرة، الأهلية، التركيبات) | Claude | 350 | 300 | C# |
| PR-097 | Skills | مهارات البرق L01–L03 | Claude | 280 | 220 | C# |
| PR-098 | Skills | مهارات النار F01–F03 | Claude | 280 | 220 | C# |
| PR-099 | Skills | مهارات الجليد I01–I03 | Claude | 280 | 220 | C# |
| PR-100 | Skills | مهارات الاندفاع D01–D03 | Claude | 280 | 220 | C# |
| PR-101 | Skills | مهارات البقاء S01–S03 | Claude | 280 | 220 | C# |
| PR-102 | Bosses | إطار الزعماء (مراحل، أنماط، نقاط ضعف) | Claude | 350 | 280 | C# |
| PR-103 | Gameplay.Unity | BossStateMachine Unity | Codex | 250 | 120 | UE, UTF |
| PR-104 | Bosses | مكتبة أنماط هجوم مشتركة | Claude | 320 | 220 | C# |
| PR-105 | Bosses | M01 رَجْم | Claude | 220 | 150 | C#, JSON |
| PR-106 | Bosses | B01 حارس الصخور | Claude | 300 | 200 | C#, JSON |
| PR-107 | Economy | Wallet + RewardLedger (Idempotent، اختبارات الذرية) | Codex | 300 | 300 | C# |
| PR-108 | Economy | RewardCalculator (معادلات GDD 9.2) | Codex | 220 | 200 | C# |
| PR-109 | Infrastructure | SaveRepository JSON ذري + نسخ احتياطية | Codex | 320 | 220 | NJ |
| PR-110 | Infrastructure | ترحيلات الحفظ | Codex | 200 | 180 | NJ |
| PR-111 | Runs | RunSnapshot والاستئناف من بداية الغرفة | Codex | 280 | 220 | C#, NJ |
| PR-112 | QA | حقن أعطال الحفظ والإغلاق المفاجئ | Codex | 0 | 350 | UTF |
| PR-113 | UI | شاشة اختيار المهارة | Claude | 280 | 100 | UITK, LOC |
| PR-114 | UI | شاشة المفترق | Claude | 220 | 80 | UITK, LOC |
| PR-115 | UI | شاشتا الفوز والخسارة | Claude | 300 | 100 | UITK, LOC |
| PR-116 | UI | شاشة الإيقاف | Claude | 180 | 60 | UITK, LOC |
| PR-117 | UI | القائمة الرئيسية | Claude | 250 | 80 | UITK, LOC |
| PR-118 | UI | شريط صحة الزعيم والتحذيرات | Claude | 200 | 60 | UITK |
| PR-119 | UI | مدير التعليم (الجزء 1: الحركة والقتل) | Claude | 280 | 120 | UITK, LOC |
| PR-120 | UI | مدير التعليم (الجزء 2: الرامي والدرع والمهارة) | Claude | 250 | 100 | UITK, LOC |
| PR-121 | UI | الراوية واللوحات القصصية والترجمة | Claude | 250 | 80 | UITK, LOC |
| PR-122 | Presentation | نظام الموسيقى بالطبقات | Claude | 280 | 80 | UE |
| PR-123 | Content | قوالب T01: 6 ملفات مستقلة (1–6) | Claude | 600 | 0 | JSON |
| PR-124 | Content | قوالب T01: 6 ملفات مستقلة (7–12) | Claude | 600 | 0 | JSON |
| PR-125 | Content | تعريف البرج T01 ولوحته وأخطاره | Claude | 250 | 0 | JSON |
| PR-126 | QA | مشاهد أداء + قياس على الهاتف | Codex | 250 | 200 | PERF, UTF |
| PR-127 | Tools | iOS Smoke Build + توثيق البناء والتوقيع | Codex | 250 | 100 | UE, Xcode |

### P3 الأنظمة المشتركة

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-128 | Infrastructure | Addressables + IAssetLoadingService | Codex | 320 | 120 | ADDR |
| PR-129 | Progression | شجرة التطوير الدائم | Claude | 300 | 250 | C# |
| PR-130 | Economy | الأسلحة W01–W03 وترقياتها | Codex | 320 | 250 | C#, JSON |
| PR-131 | Economy | الدروع والتمائم | Codex | 280 | 200 | C#, JSON |
| PR-132 | Progression | الأختام وتحديات الإتقان | Claude | 300 | 220 | C# |
| PR-133 | Progression | الإنجازات A01–A18 | Claude | 280 | 200 | C#, JSON |
| PR-134 | Progression | الإنجازات A19–A36 | Claude | 280 | 200 | C#, JSON |
| PR-135 | Progression | المهام اليومية والأسبوعية (مصدر اليوم UTC، بلا اتصال) | Claude | 300 | 220 | C# |
| PR-136 | Skills | التركيبات SYN01–SYN06 (L01+L03، L04+F04، L05+F02، F01+F05، F02+F07، I03+I04) | Claude | 300 | 250 | C# |
| PR-137 | Skills | التركيبات SYN07–SYN12 (I03+I07، D03+L02، D04+F08، D05+I04، S03+I05، D07+D08) | Claude | 300 | 250 | C# |
| PR-138 | Skills | SkillBalanceValidator (30 إطلاق + 10 مؤجلة) | Claude | 250 | 200 | C# |
| PR-139 | Tools | محاكاة الاقتصاد (1,000 مسار) | Codex | 450 | 100 | PY |
| PR-140 | Tools | تقرير عتبات الضرر لكل سلاح وعدو | Codex | 300 | 80 | PY |
| PR-141 | UI | خريطة الأبراج | Claude | 280 | 100 | UITK, LOC |
| PR-142 | UI | المستودع: التطوير والأسلحة | Claude | 300 | 100 | UITK, LOC |
| PR-143 | UI | المستودع: الدروع والتمائم والأزياء | Claude | 280 | 100 | UITK, LOC |
| PR-144 | UI | المتجر (ذهب وجواهر) | Claude | 300 | 100 | UITK, LOC |
| PR-145 | UI | الإعدادات (1) | Claude | 250 | 80 | UITK, LOC |
| PR-146 | UI | الإعدادات (2) + المعايرة | Claude | 250 | 80 | UITK, LOC |
| PR-147 | UI | شاشات الإنجازات والمهام | Claude | 300 | 100 | UITK, LOC |
| PR-148 | Infrastructure | SettingsSave | Codex | 150 | 100 | NJ |
| PR-149 | Infrastructure | مزود تخزين اقتصادي متسق (ADR + IL2CPP Android/iOS + Commit/Rollback) | Codex | 350 | 350 | C#, NJ |
| PR-150 | QA | اختبارات الحفظ والاستكمال على Android وiOS | Codex | 0 | 350 | UTF |

### P4 البرجان 2 و3

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-151 | Enemies | T02: سلوكيات جديدة (الارتداد الرملي والحفر) | Claude | 320 | 240 | C# |
| PR-152 | Content | T02: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-153 | Rooms | T02: آلية البيئة والأخطار (كثبان السراب) | Codex | 300 | 220 | C# |
| PR-154 | Bosses | M02: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-155 | Bosses | B02: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-156 | Content | T02: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-157 | Content | T02: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-158 | Art | T02: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-159 | Presentation | T02: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-160 | Enemies | T03: سلوكيات جديدة (الاستدعاء والتقييد بالخيوط) | Claude | 320 | 240 | C# |
| PR-161 | Content | T03: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-162 | Rooms | T03: آلية البيئة والأخطار (كهوف العناكب) | Codex | 300 | 220 | C# |
| PR-163 | Bosses | M03: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-164 | Bosses | B03: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-165 | Content | T03: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-166 | Content | T03: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-167 | Art | T03: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-168 | Presentation | T03: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-169 | Skills | مهارات L04–L06 وF04–F06 | Claude | 320 | 260 | C# |
| PR-170 | Skills | مهارات I04–I06 وD04–D06 وS04–S06 | Claude | 350 | 280 | C# |
| PR-171 | Runs | الصعود اللانهائي | Codex | 300 | 220 | C# |

### P5 الأبراج 4–6

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-172 | Enemies | T04: سلوكيات جديدة (الانفجار والقذف الناري) | Claude | 320 | 240 | C# |
| PR-173 | Content | T04: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-174 | Rooms | T04: آلية البيئة والأخطار (الحرّات البركانية) | Codex | 300 | 220 | C# |
| PR-175 | Bosses | M04: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-176 | Bosses | B04: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-177 | Content | T04: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-178 | Content | T04: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-179 | Art | T04: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-180 | Presentation | T04: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-181 | Enemies | T05: سلوكيات جديدة (الطيران والانقضاض) | Claude | 320 | 240 | C# |
| PR-182 | Content | T05: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-183 | Rooms | T05: آلية البيئة والأخطار (قمم الصقيع) | Codex | 300 | 220 | C# |
| PR-184 | Bosses | M05: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-185 | Bosses | B05: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-186 | Content | T05: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-187 | Content | T05: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-188 | Art | T05: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-189 | Presentation | T05: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-190 | Enemies | T06: سلوكيات جديدة (الهجوم المضاد والصعق) | Claude | 320 | 240 | C# |
| PR-191 | Content | T06: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-192 | Rooms | T06: آلية البيئة والأخطار (حصن العواصف) | Codex | 300 | 220 | C# |
| PR-193 | Bosses | M06: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-194 | Bosses | B06: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-195 | Content | T06: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-196 | Content | T06: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-197 | Art | T06: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-198 | Presentation | T06: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-199 | Runs | التحدي اليومي (بذرة موحدة، محلي) | Codex | 280 | 200 | C# |
| PR-200 | Runs | أنماط صدى البرج | Codex | 250 | 180 | C# |

### P6 الأبراج 7–10

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-201 | Enemies | T07: سلوكيات جديدة (النسخ الوهمية والانتقال) | Claude | 320 | 240 | C# |
| PR-202 | Content | T07: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-203 | Rooms | T07: آلية البيئة والأخطار (أطلال السراب) | Codex | 300 | 220 | C# |
| PR-204 | Bosses | M07: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-205 | Bosses | B07: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-206 | Content | T07: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-207 | Content | T07: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-208 | Art | T07: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-209 | Presentation | T07: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-210 | Enemies | T08: سلوكيات جديدة (الأبراج والإصلاح) | Claude | 320 | 240 | C# |
| PR-211 | Content | T08: بيانات 3 أعداء جدد | Claude | 260 | 60 | JSON |
| PR-212 | Rooms | T08: آلية البيئة والأخطار (المدينة الحديدية) | Codex | 300 | 220 | C# |
| PR-213 | Bosses | M08: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-214 | Bosses | B08: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-215 | Content | T08: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-216 | Content | T08: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-217 | Art | T08: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-218 | Presentation | T08: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-219 | Enemies | T09: سلوكيات جديدة (الدوامات والتيارات) | Claude | 320 | 240 | C# |
| PR-220 | Content | T09: بيانات 2 أعداء جدد | Claude | 200 | 60 | JSON |
| PR-221 | Rooms | T09: آلية البيئة والأخطار (جبال الرياح) | Codex | 300 | 220 | C# |
| PR-222 | Bosses | M09: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-223 | Bosses | B09: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-224 | Content | T09: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-225 | Content | T09: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-226 | Art | T09: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-227 | Presentation | T09: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-228 | Enemies | T10: سلوكيات جديدة (الحماية البلورية والاستدعاء المتقدم) | Claude | 320 | 240 | C# |
| PR-229 | Content | T10: بيانات 2 أعداء جدد | Claude | 200 | 60 | JSON |
| PR-230 | Rooms | T10: آلية البيئة والأخطار (عرش الشظايا) | Codex | 300 | 220 | C# |
| PR-231 | Bosses | M10: الزعيم المصغر | Claude | 220 | 150 | C#, JSON |
| PR-232 | Bosses | B10: الزعيم النهائي | Claude | 320 | 220 | C#, JSON |
| PR-233 | Content | T10: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-234 | Content | T10: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-235 | Art | T10: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-236 | Presentation | T10: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 40 | UE, URP |
| PR-237 | Content | القصة: مشاهد الكشف والنهاية | Claude | 250 | 40 | UITK, LOC |

### P7 الموافقة والربح والـBeta

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-238 | Contracts | IAdService وIPurchaseService وICrashReporter | Codex | 150 | 50 | C# |
| PR-239 | UI | الموافقة والخصوصية (+ATT عند الانطباق) قبل تفعيل أي SDK | Claude | 250 | 80 | UITK, LOC |
| PR-240 | Infrastructure | LevelPlay adapter + تحميل مسبق | Codex | 320 | 150 | LP, EDM |
| PR-241 | Infrastructure | سياسة الإعلانات: تعريف الجولة المؤهلة وبداية اليوم وحفظ العدادات بين الجلسات | Codex | 280 | 250 | C# |
| PR-242 | Infrastructure | IAP adapter + كتالوج المنتجات | Codex | 320 | 150 | IAP |
| PR-243 | Infrastructure | إزالة الإعلانات + التحقق من الإيصال + الاستعادة | Codex | 250 | 180 | IAP |
| PR-244 | QA | اختبارات الاستحقاقات: الاستعادة وتكرار الإشعارات وفشل الشراء | Codex | 250 | 250 | IAP, UTF |
| PR-245 | Infrastructure | Firebase Analytics adapter (غير نشط حتى الموافقة) | Codex | 300 | 120 | FB, EDM |
| PR-246 | Infrastructure | Crashlytics adapter | Codex | 150 | 50 | FB |
| PR-247 | UI | أزرار الإعلانات في النتيجة والمتجر والصندوق اليومي | Claude | 250 | 80 | UITK, LOC |
| PR-248 | Content | الترجمة الإنجليزية الكاملة | Claude | 400 | 0 | LOC |
| PR-249 | QA | اختبار A/B لأثر الإعلانات البينية | Codex | 200 | 100 | FB |

### P8 مرشح الإطلاق

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-250 | Tools | خط iOS النهائي + التوقيع (خارج المستودع) | Codex | 250 | 0 | UE, Xcode |
| PR-251 | Tools | خط Android Release (AAB) بلا أسرار | Codex | 200 | 0 | UE |
| PR-252 | QA | توسيع قياس الأجهزة لكل الأبراج | Codex | 200 | 100 | PERF, UTF |
| PR-253 | QA | تحسين الأداء والذاكرة | Codex | 400 | 200 | MEMP, PERF |
| PR-254 | Docs | سياسة الخصوصية والتراخيص THIRD_PARTY_NOTICES | Claude | 300 | 0 | — |

## 6. مصفوفة تغطية المحتوى

أي عنصر بلا PR تنفيذ واختبار = فجوة في الخطة. ولا يُعتبر عنصر مكتملًا لمجرد اجتياز Schema؛ القبول يُسجَّل بنسخة البناء التي اجتاز عليها.

### المهارات الثلاثون عند الإطلاق

| المهارات | PR التنفيذ والاختبار |
| --- | --- |
| L01–L03 | PR-097 |
| F01–F03 | PR-098 |
| I01–I03 | PR-099 |
| D01–D03 | PR-100 |
| S01–S03 | PR-101 |
| L04–L06، F04–F06 | PR-169 |
| I04–I06، D04–D06، S04–S06 | PR-170 |
| التركيبات SYN01–SYN12 | PR-136, PR-137 |
| المهارات العشر المؤجلة (L07–08، F07–08، I07–08، D07–08، S07–08) | خارج الإطلاق؛ تُخطط مع التوسعات |

### الأعداء والزعماء والغرف

| البرج | الأعداء | الزعيم المصغر | الزعيم النهائي | قوالب الغرف (12 ملفًا) |
| --- | --- | --- | --- | --- |
| T01 | E01–E03: PR-059 | M01: PR-105 | B01: PR-106 | PR-123, PR-124 |
| T02 | E04–E06: PR-152 | M02: PR-154 | B02: PR-155 | PR-156, PR-157 |
| T03 | E07–E09: PR-161 | M03: PR-163 | B03: PR-164 | PR-165, PR-166 |
| T04 | E10–E12: PR-173 | M04: PR-175 | B04: PR-176 | PR-177, PR-178 |
| T05 | E13–E15: PR-182 | M05: PR-184 | B05: PR-185 | PR-186, PR-187 |
| T06 | E16–E18: PR-191 | M06: PR-193 | B06: PR-194 | PR-195, PR-196 |
| T07 | E19–E21: PR-202 | M07: PR-204 | B07: PR-205 | PR-206, PR-207 |
| T08 | E22–E24: PR-211 | M08: PR-213 | B08: PR-214 | PR-215, PR-216 |
| T09 | E25–E26: PR-220 | M09: PR-222 | B09: PR-223 | PR-224, PR-225 |
| T10 | E27–E28: PR-229 | M10: PR-231 | B10: PR-232 | PR-233, PR-234 |

المجموع: 28 عدوًا، 10 زعماء مصغرين، 10 نهائيين، 120 قالبًا.

## 7. ما يبدأ الآن

المسموح الآن: PR-001–PR-004 (العقود الأربعة)، ثم PR-005 إلى PR-010 بحسب الاعتماديات، دون عمل متوازٍ على ملفات العقود المشتركة. بعدها PR-011, PR-012 لتثبيت المشروع قبل النقل.
