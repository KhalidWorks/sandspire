# خطة الـPRs الكاملة — برج السراب

أعدّها Claude وراجعها سول (ChatGPT) جولة كاملة، ودُمجت تصحيحاته. النسخة 2 (25 نوفمبر 2026): تخفيض الاختبارات بطلب خالد ودمج العقود في وثيقة واحدة، مع استثناءات سول. المرجع: `docs/GDD-v2.0.md` (ماذا)، `docs/ARCHITECTURE.md` (كيف)، `docs/DEPENDENCIES.md` (بأي مكتبات).

**هذه خريطة نطاق، لا التزام بعدد أسطر.** إذا تحقق المطلوب بأسطر أقل فهذا أفضل. يُسمح بتقسيم PR أو إلغائه إذا أثبت التنفيذ ذلك، وكل تقرير تسليم يسجل الحجم الفعلي والفرق عن التقدير. اكتمال المشروع يُقاس بمعايير GDD والاختبارات وبوابات القبول، لا بالأسطر.

## 1. الملخص

| المرحلة | PRs | كود | اختبارات | المجموع | النطاق | بوابة الخروج |
| --- | --- | --- | --- | --- | --- | --- |
| العقود (قبل أي كود) | 1 | 450 | 0 | 450 | PR-001–PR-001 | اعتماد خالد للعقود |
| التأسيس | 18 | 4,500 | 1,890 | 6,390 | PR-002–PR-019 | CI أخضر + DependencyGate يرفض حزمة تجريبية + 0.2 منقول بلا تغيير سلوك |
| P0 تثبيت النموذج والحركة | 21 | 5,650 | 1,640 | 7,290 | PR-020–PR-040 | Gate 0 (GDD 15.7) |
| P1 شريحة القتال | 40 | 10,200 | 2,430 | 12,630 | PR-041–PR-080 | Gate 1: متعة القتال |
| P2 البرج الأول (وادي الصخور) | 44 | 12,200 | 3,570 | 15,770 | PR-081–PR-124 | Gate 2: البرج الأول |
| P3 الأنظمة المشتركة | 23 | 6,440 | 2,280 | 8,720 | PR-125–PR-147 | الأنظمة مستقرة + iOS/Android حفظ |
| P4 البرجان 2 و3 | 21 | 7,090 | 1,030 | 8,120 | PR-148–PR-168 | Gate 3: قابلية التوسع |
| P5 الأبراج 4–6 | 29 | 9,710 | 1,230 | 10,940 | PR-169–PR-197 | 6 أبراج مكتملة |
| P6 الأبراج 7–10 | 37 | 12,370 | 1,360 | 13,730 | PR-198–PR-234 | Gate 4: الحملة كاملة |
| P7 الموافقة والربح والـBeta | 12 | 3,120 | 1,140 | 4,260 | PR-235–PR-246 | اختبار مغلق ناجح |
| P8 مرشح الإطلاق | 5 | 1,350 | 120 | 1,470 | PR-247–PR-251 | Gate 5: النشر |
| **المجموع** | **251** | **73,080** | **16,690** | **89,770** | | |

المنفذ الأساسي: Claude 154 PR، Codex 97 PR، والمراجع دائمًا الوكيل الآخر. من الأسطر تقريبًا 16,620 سطر بيانات JSON للمحتوى، والباقي كود C# وأدوات.

**البوابات توقف الخطة فعليًا:** إذا فشلت Gate 1 (القتال غير ممتع) لا نبدأ البرج الأول، وإذا فشلت Gate 2 لا نبدأ إنتاج الأبراج التسعة، حتى لو اكتملت أرقام الـPRs.

**الإصلاحات ليست PRs مرقمة مسبقًا:** كل خلل يظهر في Alpha وBeta والمرشح النهائي يأخذ PR خاصًا به بحسب خطورته ونطاقه. نحجز لها سعة تقديرية تقارب 4,000–6,000 سطر خارج هذا الجدول.

## 2. سياسة الاختبارات

**الهدف لعبة تنلعب، مو اختبارات تنجح.** الاختبارات الآلية في حدود 15–20% من مجموع الأسطر، ولا تُكتب إلا حيث الخطأ صامت ولا تكشفه العين.

| النوع | الاختبار |
| --- | --- |
| أخطاء صامتة: الحفظ والترحيل، الذهب والجواهر والمكافآت، المشتريات والإعلانات بحدودها، حساب الضرر، الحتمية والزمن، المحتوى والمعرّفات، التصادم، مدقق الغرف، سحب المهارات، المولّدات الحتمية | اختبارات آلية إلزامية، والمال والحفظ والتصادم والمولّدات بلا سقف نسبي |
| منطق اللعب: الحركة، القتال، المهارات، الأعداء، الزعماء، الغرف | اختبارات قليلة للحالات الأساسية فقط |
| ما تحكم عليه العين: الواجهات، الإحساس، الكاميرا، المؤثرات، الصوت، الأصول، بيانات المحتوى | بلا اختبارات آلية؛ تجربة على المحاكي ورأي خالد |
| طبقة Unity والمحرر | فقط ما لا تكشفه العين: اصطدامات مفقودة، مراجع Prefab مكسورة، ثبات GUID |

- الاختبار يأتي داخل نفس الـPR مع الكود، ولا توجد PRs اختبارات مستقلة إلا لحقن أعطال الحفظ والاستحقاقات وSmoke وحالات حواف الحركة (10–15 حالة)، وكل منها ≤ 200 سطر. نقل 0.2 يحتفظ بـGolden Trace لخمسة سيناريوهات (اندفاع، اصطدام، قتل، استعادة شحنة، سحبة أثناء الضربة).
- **التقدم يُقاس بنسخة تُلعب:** كل مرحلة تنتهي بـAPK يجربه خالد على المحاكي، وكل PR في الأبراج يغيّر شيئًا يُرى أو يُلعب ما عدا التأسيس.
- المراجع يرفض PR فيه اختبارات لشيء بصري أو اختبارات تكرر نفس الحالة.

## 3. سياسة حجم الـPR

| نوع الـPR | المفضّل | الحد |
| --- | --- | --- |
| منطق C# | ≤ 400 سطر تغيير | 600 |
| منطق مع اختبارات | ≤ 500 | 800 استثنائيًا |
| JSON محتوى (ملف مستقل لكل عنصر) | ≤ 700 | 1,000 |
| واجهات UXML/USS | ≤ 500 | 800 |
| إعدادات Unity / أصول ثنائية / ملفات مولدة | لا تُقاس بالأسطر | مراجعة Diff خاصة |

من 501 إلى 800 سطر يحتاج تبريرًا في وصف الـPR وموافقة المراجع، وفوق 800 تقسيم إلزامي. الإضافة والحذف يُحسبان منفصلين. كل PR يُبنى ويُختبر منفردًا.

## 4. التوازي والمنفذين

حد أقصى 3 PRs تنفيذية مفتوحة: **Worker A** Core/Infrastructure، **Worker B** Content/Art، **Worker C** UI والشاشات (يمكن تشغيل عمليتين من نفس الأداة بفروع وWorktrees منفصلة).

ممنوع بالتوازي: تعديل Contracts مع عمل يعتمد على نسختها القديمة، PRان على `Gameplay.unity`، وكيلان على ملف التوازن المركزي، تحديث URP مع إعادة بناء نفس المواد، RewardLedger وSaveRepository معًا بلا عقد معاملات ثابت. لا يكفي اختلاف أسماء الملفات؛ يجب ألا يتعارض PRان في العقد أو الحالة.

المنفذ لا يكون مراجع نفس الـPR. أي commit بعد PASS يلغي المراجعة على الـSHA السابق. التغييرات على Contracts أو Save أو Billing تحتاج مراجعة أشد. وخالد يوافق على الدمج بعد تقرير فيه: المنفذ، المراجع، الـSHA، نتيجة البناء، عدد الاختبارات، الأدلة، والحجم الفعلي.

## 5. رموز المكتبات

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

## 6. الخطة التفصيلية


### العقود (قبل أي كود)

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-001 | Docs | CONTRACTS.md: عقد واحد قصير (المحاكاة والزمن، ملكية الحالة والمعرّفات، المحتوى، الأحداث) | Claude | 450 | 0 | — |

### التأسيس

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-002 | Foundation | المجلدات و21 asmdef بمولد حتمي + اختبار DAG + Composition Root فارغ + README | Codex | 300 | 60 | UE |
| PR-003 | CI | فحوص سريعة: حدود الأسطر لكل نوع، README، الملفات المولدة | Codex | 300 | 120 | PY |
| PR-004 | CI | أداة تحليل C#: طول الدالة، التعقيد، المعاملات، الحقول | Codex | 380 | 150 | NET |
| PR-005 | CI | أداة تحليل C#: نطاق Namespaces + noEngineReferences + مراجع asmdef | Codex | 250 | 100 | NET |
| PR-006 | CI | DependencyGate: Allowlist + فحص UPM وDLL وPlugins + اختبار رفض | Codex | 380 | 200 | PY |
| PR-007 | CI | GitHub Actions + قالب PR + فحص التقرير ونطاق التعديل وSHA المراجع | Codex | 260 | 100 | GHA, PY |
| PR-008 | Unity | انتقال URP فقط + صور مرجعية قبل/بعد | Codex | 150 | 40 | URP |
| PR-009 | Unity | تعطيل وحدات Unity غير المطلوبة بعد فحص المراجع | Codex | 150 | 40 | UE |
| PR-010 | Unity | نقل نموذج 0.2 للهيكل بلا تغيير سلوك + Golden Tests (مقارنة قبل/بعد URP) | Codex | 300 | 80 | UE, UTF |
| PR-011 | Unity | مقارنة سلوكية آلية (نفس المدخلات، القديم مقابل المنقول) | Codex | 200 | 150 | C#, UTF |
| PR-012 | Unity | run_tests.ps1 + build.ps1 كـCLI موحد + تقرير نتائج | Codex | 250 | 0 | UTF |
| PR-013 | Foundation | DeterministicRng بتيارات منفصلة | Codex | 200 | 120 | C# |
| PR-014 | Foundation | Vec2 والرياضيات بلا Unity | Codex | 250 | 110 | C# |
| PR-015 | Foundation | المعرّفات النوعية (ContentId، EntityId، DashId…) | Codex | 200 | 120 | C# |
| PR-016 | Foundation | Buffers وPools نقية بلا تخصيص ذاكرة | Codex | 250 | 110 | C#, PERF |
| PR-017 | Foundation | FixedStepClock 120Hz + Hit-stop + overrun | Codex | 250 | 150 | C# |
| PR-018 | Contracts | ناقل الأحداث النوعي (readonly struct، 0B، ترتيب صريح) | Codex | 280 | 170 | C#, PERF |
| PR-019 | Foundation | واجهة Logging بلا تخصيص في الحلقة | Codex | 150 | 70 | C# |

### P0 تثبيت النموذج والحركة

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-020 | Content | JSON Schemas: balance + enemies + skills | Claude | 350 | 0 | JSON |
| PR-021 | Content | JSON Schemas: rooms + towers + bosses + economy | Claude | 400 | 0 | JSON |
| PR-022 | CI | مدقق المحتوى: Schema + المراجع + المعرّفات المكررة | Codex | 300 | 180 | PY, JSON |
| PR-023 | Content | ContentJsonLoader + DTOs + تحويل لنماذج النطاق | Claude | 350 | 0 | NJ |
| PR-024 | Editor | ContentCatalogGenerator حتمي (تشغيلين = صفر فرق) | Claude | 380 | 200 | NJ, UE |
| PR-025 | Content | content-manifest + الإصدارات الخمسة + البصمات | Claude | 200 | 0 | NJ, PY |
| PR-026 | Content | balance/combat.json + CombatSettings (أرقام GDD 4) | Claude | 250 | 0 | NJ |
| PR-027 | Movement | DashModel في وحدة Movement + اختبارات | Codex | 300 | 140 | C# |
| PR-028 | Movement | PlayerMotor: الجاذبية والسقوط والهبوط | Codex | 320 | 140 | C# |
| PR-029 | Movement | SweptCollision نقي + عقد ICollisionWorld | Codex | 320 | 140 | C# |
| PR-030 | Movement | التمسك بالجدار والانزلاق | Codex | 250 | 110 | C# |
| PR-031 | Movement | إبطاء التصويب ورصيده | Codex | 200 | 90 | C# |
| PR-032 | Movement | مساعد التصويب | Codex | 250 | 110 | C# |
| PR-033 | Movement | حالات الحواف (زوايا، جداران، منصة ضيقة، عدو خلف جدار) | Codex | 0 | 200 | C#, UTF |
| PR-034 | Gameplay.Unity | TouchInputAdapter (EnhancedTouch) | Codex | 220 | 0 | IS, UTF |
| PR-035 | Gameplay.Unity | HeroController محوّل + UnityCollisionWorld (SphereCast) + MotorSnapshot | Codex | 280 | 140 | UE, UTF |
| PR-036 | Presentation | خط التصويب ونقطة الهبوط | Claude | 200 | 0 | UE, URP |
| PR-037 | Presentation | CameraRigAdapter (اتباع عمودي، اهتزاز، تكبير) | Claude | 250 | 0 | CM |
| PR-038 | UI | لوحة إعدادات الإحساس (3 إعدادات متباينة) — 0.3 | Claude | 300 | 0 | UITK |
| PR-039 | Infrastructure | Metrics: Input→Sim منفصل عن Input→Render + عينات الأداء | Codex | 280 | 100 | UE |
| PR-040 | Infrastructure | LocalAnalyticsService (ملفات قياس) | Codex | 250 | 90 | NJ |

### P1 شريحة القتال

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-041 | Combat | HitCandidate + HitRegistry (إصابة واحدة لكل اندفاعة) | Codex | 250 | 150 | C# |
| PR-042 | Combat | DamageCalculator والسقوف (GDD 8.5) | Codex | 250 | 150 | C# |
| PR-043 | Combat | CombatResolver (منسق دورة الضربة) | Codex | 320 | 190 | C# |
| PR-044 | Combat | ComboTracker والنقاط | Codex | 250 | 150 | C# |
| PR-045 | Combat | PlayerState: القلوب والحصانة والحاجز | Codex | 280 | 170 | C# |
| PR-046 | Combat | IHitModifier وخط معالجة المعدّلات | Codex | 200 | 120 | C# |
| PR-047 | Combat | التأثيرات: الإطار + الحرق | Codex | 300 | 180 | C# |
| PR-048 | Combat | التأثيرات: البرودة والتجمد والكهرباء | Codex | 300 | 180 | C# |
| PR-049 | Enemies | EnemyState + EnemyDefinition | Claude | 280 | 80 | C# |
| PR-050 | Enemies | إطار وحدات السلوك + جدولة 10–20Hz | Claude | 320 | 100 | C# |
| PR-051 | Enemies | سلوك الاقتراب والضربة القريبة | Claude | 250 | 80 | C# |
| PR-052 | Enemies | سلوك الرمي والمقذوفات والإنذار | Claude | 300 | 90 | C# |
| PR-053 | Enemies | سلوك الدرع الأمامي | Claude | 250 | 80 | C# |
| PR-054 | Gameplay.Unity | EnemyAgent + Pooling | Codex | 250 | 0 | UE, UTF |
| PR-055 | Editor | مولّد Prefabs الأعداء من البيانات | Claude | 300 | 80 | UE |
| PR-056 | Content | بيانات E01–E03 | Claude | 200 | 0 | JSON |
| PR-057 | Rooms | نموذج الغرفة النصية + المحلل | Claude | 280 | 100 | C# |
| PR-058 | Gameplay.Unity | RoomBuilder (منصات، جدران، نقاط ظهور) | Codex | 300 | 0 | UE, UTF |
| PR-059 | Rooms | الجدران والصخور القابلة للكسر | Claude | 220 | 80 | C# |
| PR-060 | Rooms | أهداف الغرفة: القضاء على الجميع، المخرج | Claude | 250 | 90 | C# |
| PR-061 | Art | خط Blender: تنظيف GLB وتحويل WebP→PNG | Claude | 300 | 0 | BPY |
| PR-062 | Art | خط Blender: LOD والتصدير + سجل الحقوق | Claude | 280 | 0 | BPY, PY |
| PR-063 | Art | فحص تراخيص الأصول + Asset Manifest في CI | Claude | 250 | 0 | PY |
| PR-064 | Presentation | Toon Shader + Outline انتقائي | Claude | 150 | 0 | URP |
| PR-065 | Presentation | AnimatorBridge (Mecanim) للبطل | Claude | 280 | 0 | UE |
| PR-066 | Editor | توليد Animator Controller للبطل (Editor API) | Claude | 250 | 0 | UE |
| PR-067 | Presentation | آثار السيف والاندفاع | Claude | 200 | 0 | UE, URP |
| PR-068 | Presentation | ShatterPool + شظايا معدّة للفصائل | Claude | 300 | 0 | UE |
| PR-069 | Presentation | مؤثرات الإصابة (Pool) | Claude | 220 | 0 | UE |
| PR-070 | Infrastructure | HapticsService (Android JNI + iOS أصلي + Null) | Codex | 300 | 100 | AJNI, UE |
| PR-071 | Presentation | AudioService + Mixer + Pool | Claude | 300 | 0 | UE |
| PR-072 | Presentation | ربط مؤثرات صوت P0 | Claude | 180 | 0 | UE |
| PR-073 | Presentation | اهتزاز الكاميرا والوميض + خيارات الوصول | Claude | 200 | 0 | CM, UE |
| PR-074 | UI | UIFlowController + الملاحة + ViewModel | Claude | 320 | 0 | UITK |
| PR-075 | UI | Localization + ATG + الخطوط + جداول النصوص | Claude | 250 | 0 | LOC, UITK |
| PR-076 | UI | HUD (قلوب، شحنات، تقدم، سلسلة) | Claude | 320 | 0 | UITK |
| PR-077 | Content | 3 غرف Slice: حركة خالصة، سلسلة قتل، درع/خطر | Claude | 300 | 0 | JSON |
| PR-078 | QA | مشهد PlayMode Smoke لدورة غرفة | Codex | 0 | 200 | UTF |
| PR-079 | Infrastructure | CodeCoverage + MemoryProfiler في CI | Codex | 150 | 0 | COV, MEMP |
| PR-080 | QA | أتمتة قياس الأداء على Android فعلي وربطها بالـCommit | Codex | 300 | 60 | PERF, UTF |

### P2 البرج الأول (وادي الصخور)

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-081 | Runs | عقد نقاط استكمال الجولة وملكية حالة الحفظ | Codex | 180 | 110 | C# |
| PR-082 | Runs | RunState + آلة حالات الجولة | Codex | 320 | 130 | C# |
| PR-083 | Gameplay.Unity | RunDirector | Codex | 250 | 0 | UE, UTF |
| PR-084 | Runs | المفترقات والنسخ الخطرة | Codex | 250 | 100 | C# |
| PR-085 | Rooms | الأهداف: المفاتيح، الحماية، الهروب، ميزانية الاندفاع | Codex | 300 | 100 | C# |
| PR-086 | Rooms | إطار الأخطار البيئية | Codex | 280 | 100 | C# |
| PR-087 | Rooms | انتقالات الغرف والظهور | Codex | 250 | 90 | C#, UE |
| PR-088 | Rooms | RoomValidator الساكن | Codex | 320 | 150 | C# |
| PR-089 | Rooms | RoomValidator الديناميكي (محاكاة مسارات) | Codex | 350 | 150 | C# |
| PR-090 | Rooms | RoomGenerator (اختيار القوالب والقواعد) | Codex | 320 | 110 | C# |
| PR-091 | CI | validate_rooms في CI | Codex | 150 | 60 | PY |
| PR-092 | Skills | SkillCatalog + المستويات | Claude | 280 | 170 | C# |
| PR-093 | Skills | SkillDraft (الندرة، الأهلية، التركيبات) | Claude | 350 | 150 | C# |
| PR-094 | Skills | مهارات البرق L01–L03 | Claude | 280 | 100 | C# |
| PR-095 | Skills | مهارات النار F01–F03 | Claude | 280 | 100 | C# |
| PR-096 | Skills | مهارات الجليد I01–I03 | Claude | 280 | 100 | C# |
| PR-097 | Skills | مهارات الاندفاع D01–D03 | Claude | 280 | 100 | C# |
| PR-098 | Skills | مهارات البقاء S01–S03 | Claude | 280 | 100 | C# |
| PR-099 | Bosses | إطار الزعماء (مراحل، أنماط، نقاط ضعف) | Claude | 350 | 90 | C# |
| PR-100 | Gameplay.Unity | BossStateMachine Unity | Codex | 250 | 0 | UE, UTF |
| PR-101 | Bosses | مكتبة أنماط هجوم مشتركة | Claude | 320 | 80 | C# |
| PR-102 | Bosses | M01 رَجْم | Claude | 220 | 60 | C#, JSON |
| PR-103 | Bosses | B01 حارس الصخور | Claude | 300 | 80 | C#, JSON |
| PR-104 | Economy | Wallet + RewardLedger (Idempotent، اختبارات الذرية) | Codex | 300 | 300 | C# |
| PR-105 | Economy | RewardCalculator (معادلات GDD 9.2) | Codex | 220 | 130 | C# |
| PR-106 | Infrastructure | SaveRepository JSON ذري + نسخ احتياطية | Codex | 320 | 220 | NJ |
| PR-107 | Infrastructure | ترحيلات الحفظ | Codex | 200 | 180 | NJ |
| PR-108 | Runs | RunSnapshot والاستئناف من بداية الغرفة | Codex | 280 | 220 | C#, NJ |
| PR-109 | QA | حقن أعطال الحفظ والإغلاق المفاجئ | Codex | 0 | 200 | UTF |
| PR-110 | UI | شاشة اختيار المهارة | Claude | 280 | 0 | UITK, LOC |
| PR-111 | UI | شاشة المفترق | Claude | 220 | 0 | UITK, LOC |
| PR-112 | UI | شاشتا الفوز والخسارة | Claude | 300 | 0 | UITK, LOC |
| PR-113 | UI | شاشة الإيقاف | Claude | 180 | 0 | UITK, LOC |
| PR-114 | UI | القائمة الرئيسية | Claude | 250 | 0 | UITK, LOC |
| PR-115 | UI | شريط صحة الزعيم والتحذيرات | Claude | 200 | 0 | UITK |
| PR-116 | UI | مدير التعليم (الجزء 1: الحركة والقتل) | Claude | 280 | 0 | UITK, LOC |
| PR-117 | UI | مدير التعليم (الجزء 2: الرامي والدرع والمهارة) | Claude | 250 | 0 | UITK, LOC |
| PR-118 | UI | الراوية واللوحات القصصية والترجمة | Claude | 250 | 0 | UITK, LOC |
| PR-119 | Presentation | نظام الموسيقى بالطبقات | Claude | 280 | 0 | UE |
| PR-120 | Content | قوالب T01: 6 ملفات مستقلة (1–6) | Claude | 600 | 0 | JSON |
| PR-121 | Content | قوالب T01: 6 ملفات مستقلة (7–12) | Claude | 600 | 0 | JSON |
| PR-122 | Content | تعريف البرج T01 ولوحته وأخطاره | Claude | 250 | 0 | JSON |
| PR-123 | QA | مشاهد أداء + قياس على الهاتف | Codex | 250 | 50 | PERF, UTF |
| PR-124 | Tools | iOS Smoke Build + توثيق البناء والتوقيع | Codex | 250 | 40 | UE, Xcode |

### P3 الأنظمة المشتركة

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-125 | Infrastructure | Addressables + IAssetLoadingService | Codex | 320 | 110 | ADDR |
| PR-126 | Progression | شجرة التطوير الدائم | Claude | 300 | 150 | C# |
| PR-127 | Economy | الأسلحة W01–W03 وترقياتها | Codex | 320 | 190 | C#, JSON |
| PR-128 | Economy | الدروع والتمائم | Codex | 280 | 170 | C#, JSON |
| PR-129 | Progression | الأختام وتحديات الإتقان | Claude | 300 | 150 | C# |
| PR-130 | Progression | الإنجازات A01–A18 | Claude | 280 | 140 | C#, JSON |
| PR-131 | Progression | الإنجازات A19–A36 | Claude | 280 | 140 | C#, JSON |
| PR-132 | Progression | المهام اليومية والأسبوعية (مصدر اليوم UTC، بلا اتصال) | Claude | 300 | 150 | C# |
| PR-133 | Skills | التركيبات SYN01–SYN06 (L01+L03، L04+F04، L05+F02، F01+F05، F02+F07، I03+I04) | Claude | 300 | 100 | C# |
| PR-134 | Skills | التركيبات SYN07–SYN12 (I03+I07، D03+L02، D04+F08، D05+I04، S03+I05، D07+D08) | Claude | 300 | 100 | C# |
| PR-135 | Skills | SkillBalanceValidator (30 إطلاق + 10 مؤجلة) | Claude | 250 | 90 | C# |
| PR-136 | Tools | محاكاة الاقتصاد (1,000 مسار) | Codex | 450 | 70 | PY |
| PR-137 | Tools | تقرير عتبات الضرر لكل سلاح وعدو | Codex | 300 | 80 | PY |
| PR-138 | UI | خريطة الأبراج | Claude | 280 | 0 | UITK, LOC |
| PR-139 | UI | المستودع: التطوير والأسلحة | Claude | 300 | 0 | UITK, LOC |
| PR-140 | UI | المستودع: الدروع والتمائم والأزياء | Claude | 280 | 0 | UITK, LOC |
| PR-141 | UI | المتجر (ذهب وجواهر) | Claude | 300 | 0 | UITK, LOC |
| PR-142 | UI | الإعدادات (1) | Claude | 250 | 0 | UITK, LOC |
| PR-143 | UI | الإعدادات (2) + المعايرة | Claude | 250 | 0 | UITK, LOC |
| PR-144 | UI | شاشات الإنجازات والمهام | Claude | 300 | 0 | UITK, LOC |
| PR-145 | Infrastructure | SettingsSave | Codex | 150 | 90 | NJ |
| PR-146 | Infrastructure | مزود تخزين اقتصادي متسق (ADR + IL2CPP Android/iOS + Commit/Rollback) | Codex | 350 | 350 | C#, NJ |
| PR-147 | QA | اختبارات الحفظ والاستكمال على Android وiOS | Codex | 0 | 200 | UTF |

### P4 البرجان 2 و3

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-148 | Enemies | T02: سلوكيات جديدة (الارتداد الرملي والحفر) | Claude | 320 | 100 | C# |
| PR-149 | Content | T02: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-150 | Rooms | T02: آلية البيئة والأخطار (كثبان السراب) | Codex | 300 | 100 | C# |
| PR-151 | Bosses | M02: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-152 | Bosses | B02: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-153 | Content | T02: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-154 | Content | T02: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-155 | Art | T02: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-156 | Presentation | T02: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-157 | Enemies | T03: سلوكيات جديدة (الاستدعاء والتقييد بالخيوط) | Claude | 320 | 100 | C# |
| PR-158 | Content | T03: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-159 | Rooms | T03: آلية البيئة والأخطار (كهوف العناكب) | Codex | 300 | 100 | C# |
| PR-160 | Bosses | M03: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-161 | Bosses | B03: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-162 | Content | T03: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-163 | Content | T03: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-164 | Art | T03: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-165 | Presentation | T03: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-166 | Skills | مهارات L04–L06 وF04–F06 | Claude | 320 | 110 | C# |
| PR-167 | Skills | مهارات I04–I06 وD04–D06 وS04–S06 | Claude | 350 | 120 | C# |
| PR-168 | Runs | الصعود اللانهائي | Codex | 300 | 120 | C# |

### P5 الأبراج 4–6

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-169 | Enemies | T04: سلوكيات جديدة (الانفجار والقذف الناري) | Claude | 320 | 100 | C# |
| PR-170 | Content | T04: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-171 | Rooms | T04: آلية البيئة والأخطار (الحرّات البركانية) | Codex | 300 | 100 | C# |
| PR-172 | Bosses | M04: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-173 | Bosses | B04: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-174 | Content | T04: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-175 | Content | T04: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-176 | Art | T04: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-177 | Presentation | T04: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-178 | Enemies | T05: سلوكيات جديدة (الطيران والانقضاض) | Claude | 320 | 100 | C# |
| PR-179 | Content | T05: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-180 | Rooms | T05: آلية البيئة والأخطار (قمم الصقيع) | Codex | 300 | 100 | C# |
| PR-181 | Bosses | M05: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-182 | Bosses | B05: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-183 | Content | T05: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-184 | Content | T05: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-185 | Art | T05: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-186 | Presentation | T05: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-187 | Enemies | T06: سلوكيات جديدة (الهجوم المضاد والصعق) | Claude | 320 | 100 | C# |
| PR-188 | Content | T06: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-189 | Rooms | T06: آلية البيئة والأخطار (حصن العواصف) | Codex | 300 | 100 | C# |
| PR-190 | Bosses | M06: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-191 | Bosses | B06: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-192 | Content | T06: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-193 | Content | T06: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-194 | Art | T06: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-195 | Presentation | T06: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-196 | Runs | التحدي اليومي (بذرة موحدة، محلي) | Codex | 280 | 110 | C# |
| PR-197 | Runs | أنماط صدى البرج | Codex | 250 | 100 | C# |

### P6 الأبراج 7–10

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-198 | Enemies | T07: سلوكيات جديدة (النسخ الوهمية والانتقال) | Claude | 320 | 100 | C# |
| PR-199 | Content | T07: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-200 | Rooms | T07: آلية البيئة والأخطار (أطلال السراب) | Codex | 300 | 100 | C# |
| PR-201 | Bosses | M07: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-202 | Bosses | B07: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-203 | Content | T07: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-204 | Content | T07: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-205 | Art | T07: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-206 | Presentation | T07: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-207 | Enemies | T08: سلوكيات جديدة (الأبراج والإصلاح) | Claude | 320 | 100 | C# |
| PR-208 | Content | T08: بيانات 3 أعداء جدد | Claude | 260 | 0 | JSON |
| PR-209 | Rooms | T08: آلية البيئة والأخطار (المدينة الحديدية) | Codex | 300 | 100 | C# |
| PR-210 | Bosses | M08: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-211 | Bosses | B08: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-212 | Content | T08: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-213 | Content | T08: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-214 | Art | T08: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-215 | Presentation | T08: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-216 | Enemies | T09: سلوكيات جديدة (الدوامات والتيارات) | Claude | 320 | 100 | C# |
| PR-217 | Content | T09: بيانات 2 أعداء جدد | Claude | 200 | 0 | JSON |
| PR-218 | Rooms | T09: آلية البيئة والأخطار (جبال الرياح) | Codex | 300 | 100 | C# |
| PR-219 | Bosses | M09: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-220 | Bosses | B09: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-221 | Content | T09: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-222 | Content | T09: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-223 | Art | T09: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-224 | Presentation | T09: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-225 | Enemies | T10: سلوكيات جديدة (الحماية البلورية والاستدعاء المتقدم) | Claude | 320 | 100 | C# |
| PR-226 | Content | T10: بيانات 2 أعداء جدد | Claude | 200 | 0 | JSON |
| PR-227 | Rooms | T10: آلية البيئة والأخطار (عرش الشظايا) | Codex | 300 | 100 | C# |
| PR-228 | Bosses | M10: الزعيم المصغر | Claude | 220 | 60 | C#, JSON |
| PR-229 | Bosses | B10: الزعيم النهائي | Claude | 320 | 80 | C#, JSON |
| PR-230 | Content | T10: قوالب الغرف 1–6 | Claude | 600 | 0 | JSON |
| PR-231 | Content | T10: قوالب الغرف 7–12 + تعريف البرج | Claude | 700 | 0 | JSON |
| PR-232 | Art | T10: استيراد أصول البرج والأعداء والزعماء | Claude | 120 | 0 | BPY, GLTF |
| PR-233 | Presentation | T10: مؤثرات وصوت وموسيقى البرج | Claude | 220 | 0 | UE, URP |
| PR-234 | Content | القصة: مشاهد الكشف والنهاية | Claude | 250 | 0 | UITK, LOC |

### P7 الموافقة والربح والـBeta

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-235 | Contracts | IAdService وIPurchaseService وICrashReporter | Codex | 150 | 50 | C# |
| PR-236 | UI | الموافقة والخصوصية (+ATT عند الانطباق) قبل تفعيل أي SDK | Claude | 250 | 0 | UITK, LOC |
| PR-237 | Infrastructure | LevelPlay adapter + تحميل مسبق | Codex | 320 | 110 | LP, EDM |
| PR-238 | Infrastructure | سياسة الإعلانات: تعريف الجولة المؤهلة وبداية اليوم وحفظ العدادات بين الجلسات | Codex | 280 | 250 | C# |
| PR-239 | Infrastructure | IAP adapter + كتالوج المنتجات | Codex | 320 | 150 | IAP |
| PR-240 | Infrastructure | إزالة الإعلانات + التحقق من الإيصال + الاستعادة | Codex | 250 | 180 | IAP |
| PR-241 | QA | اختبارات الاستحقاقات: الاستعادة وتكرار الإشعارات وفشل الشراء | Codex | 250 | 150 | IAP, UTF |
| PR-242 | Infrastructure | Firebase Analytics adapter (غير نشط حتى الموافقة) | Codex | 300 | 100 | FB, EDM |
| PR-243 | Infrastructure | Crashlytics adapter | Codex | 150 | 50 | FB |
| PR-244 | UI | أزرار الإعلانات في النتيجة والمتجر والصندوق اليومي | Claude | 250 | 0 | UITK, LOC |
| PR-245 | Content | الترجمة الإنجليزية الكاملة | Claude | 400 | 0 | LOC |
| PR-246 | QA | اختبار A/B لأثر الإعلانات البينية | Codex | 200 | 100 | FB |

### P8 مرشح الإطلاق

| PR | الوحدة | المحتوى | المنفذ | كود | اختبار | المكتبات |
| --- | --- | --- | --- | --- | --- | --- |
| PR-247 | Tools | خط iOS النهائي + التوقيع (خارج المستودع) | Codex | 250 | 0 | UE, Xcode |
| PR-248 | Tools | خط Android Release (AAB) بلا أسرار | Codex | 200 | 0 | UE |
| PR-249 | QA | توسيع قياس الأجهزة لكل الأبراج | Codex | 200 | 40 | PERF, UTF |
| PR-250 | QA | تحسين الأداء والذاكرة | Codex | 400 | 80 | MEMP, PERF |
| PR-251 | Docs | سياسة الخصوصية والتراخيص THIRD_PARTY_NOTICES | Claude | 300 | 0 | — |

## 7. مصفوفة تغطية المحتوى

أي عنصر بلا PR تنفيذ = فجوة في الخطة. ولا يُعتبر عنصر مكتملًا لمجرد اجتياز Schema؛ القبول يُسجَّل بنسخة البناء التي اجتاز عليها.

### المهارات الثلاثون عند الإطلاق

| المهارات | PR التنفيذ والاختبار |
| --- | --- |
| L01–L03 | PR-094 |
| F01–F03 | PR-095 |
| I01–I03 | PR-096 |
| D01–D03 | PR-097 |
| S01–S03 | PR-098 |
| L04–L06، F04–F06 | PR-166 |
| I04–I06، D04–D06، S04–S06 | PR-167 |
| التركيبات SYN01–SYN12 | PR-133, PR-134 |
| المهارات العشر المؤجلة (L07–08، F07–08، I07–08، D07–08، S07–08) | خارج الإطلاق؛ تُخطط مع التوسعات |

### الأعداء والزعماء والغرف

| البرج | الأعداء | الزعيم المصغر | الزعيم النهائي | قوالب الغرف (12 ملفًا) |
| --- | --- | --- | --- | --- |
| T01 | E01–E03: PR-056 | M01: PR-102 | B01: PR-103 | PR-120, PR-121 |
| T02 | E04–E06: PR-149 | M02: PR-151 | B02: PR-152 | PR-153, PR-154 |
| T03 | E07–E09: PR-158 | M03: PR-160 | B03: PR-161 | PR-162, PR-163 |
| T04 | E10–E12: PR-170 | M04: PR-172 | B04: PR-173 | PR-174, PR-175 |
| T05 | E13–E15: PR-179 | M05: PR-181 | B05: PR-182 | PR-183, PR-184 |
| T06 | E16–E18: PR-188 | M06: PR-190 | B06: PR-191 | PR-192, PR-193 |
| T07 | E19–E21: PR-199 | M07: PR-201 | B07: PR-202 | PR-203, PR-204 |
| T08 | E22–E24: PR-208 | M08: PR-210 | B08: PR-211 | PR-212, PR-213 |
| T09 | E25–E26: PR-217 | M09: PR-219 | B09: PR-220 | PR-221, PR-222 |
| T10 | E27–E28: PR-226 | M10: PR-228 | B10: PR-229 | PR-230, PR-231 |

المجموع: 28 عدوًا، 10 زعماء مصغرين، 10 نهائيين، 120 قالبًا.

## 8. ما يبدأ الآن

المسموح الآن: PR-001 (وثيقة العقود الموحدة)، ثم PR-002 إلى PR-007 بحسب الاعتماديات، دون عمل متوازٍ على ملفات العقود المشتركة. بعدها PR-008, PR-009 لتثبيت المشروع قبل النقل.
