# PR plan generator. Each PR: (phase, module, title, role, code_lines, test_lines, libs, deps)
# libs codes -> see LIBS
LIBS = {
 "C#": "C# نقي (بدون مكتبات)",
 "UE": "UnityEngine",
 "IS": "Input System 1.20.1",
 "CM": "Cinemachine 3.1.8",
 "URP": "URP + Shader Graph",
 "UITK": "UI Toolkit + ATG",
 "LOC": "Unity Localization",
 "NJ": "Newtonsoft.Json",
 "GLTF": "glTFast 6.21.0 (Editor)",
 "ADDR": "Addressables",
 "UTF": "Unity Test Framework",
 "PERF": "Performance Testing API",
 "COV": "Code Coverage",
 "MEMP": "Memory Profiler",
 "NET": ".NET 10 LTS + Microsoft.CodeAnalysis",
 "PY": "Python 3.12",
 "JSON": "PY + jsonschema (ملفات بيانات JSON)",
 "BPY": "Blender (bpy)",
 "GHA": "GitHub Actions",
 "LP": "Unity LevelPlay",
 "EDM": "Unity EDM",
 "IAP": "Unity IAP",
 "FB": "Firebase Analytics/Crashlytics",
 "AJNI": "AndroidJNI (مدمج)",
}
P = []
CODEX_MODULES={"CI","Foundation","Contracts","Movement","Combat","Runs","Economy","Infrastructure","Tools","QA","Unity","Gameplay.Unity"}
def owner_for(phase,module,role):
    if module=="Docs": return "Claude"
    if module in ("Content","Art","UI","Skills","Bosses","Enemies","Presentation","Progression"):
        return "Claude"
    if module=="Rooms": return "Claude" if phase=="P1" else "Codex"
    if module=="Editor": return "Claude" if phase in ("P0","P1") else "Codex"
    return "Codex"

def pr(phase, module, title, role, code, test, libs, deps=""):
    P.append(dict(owner=owner_for(phase,module,role), phase=phase, module=module, title=title, role=role, code=code, test=test, libs=libs, deps=deps))

# ---------- G: Governance & contracts (docs) ----------
G="G"
pr(G,"Docs","CONTRACTS.md: عقد واحد قصير (المحاكاة والزمن، ملكية الحالة والمعرّفات، المحتوى، الأحداث)","Architect",450,0,"—")
# ---------- F: Foundation ----------
F="F"
pr(F,"Foundation","المجلدات و21 asmdef بمولد حتمي + اختبار DAG + Composition Root فارغ + README","Architect",300,60,"UE","G")
pr(F,"CI","فحوص سريعة: حدود الأسطر لكل نوع، README، الملفات المولدة","Tools",300,150,"PY","")
pr(F,"CI","أداة تحليل C#: طول الدالة، التعقيد، المعاملات، الحقول","Tools",380,200,"NET","")
pr(F,"CI",(
    'حدود تجميعات C#: ملكية المصدر عبر asmdef/asmref ونطاق Namespaces، ورسم مراجع asmdef '
    'بالاسم وGUID والسقوف والدورات، وفرض noEngineReferences وفحص استخدام واجهات محرك '
    'Unity في التجميعات النقية؛ اختبارات محلية وتوثيق التغطية؛ بعد PR-002 وPR-003 '
    'وPR-004. قرار المالك: يُؤجَّل GitHub Actions ومجلد `.github` بالكامل، بما فيه قالب '
    'PR، حتى قرار المضي أو التوقف للبرج الأول.'
    ),"Tools",420,160,"NET, PY","")
P[-1]["standalone"] = True
pr(F,"CI",(
    'فحص الحتمية بـRoslyn وفق CONTRACTS §1 في الوحدات النقية بما فيها Content ومحولات '
    'Gameplay.Unity المتصلة بالمحاكاة؛ الرموز والأسماء المستعارة واستثناء GetHashCode '
    'وحظر تعداد Dictionary/HashSet إلا في جسم Ordered.CopyKeys؛ اختبارات وتوثيق التغطية '
    'والمراجعة اليدوية؛ بعد PR-005 وقبل PR-007'
    ),"Tools",510,200,"NET, PY","")
P[-1].update(standalone=True, plan_id="PR-005A", writer="Sol 6.2")
pr(F,"CI",(
    'فحص محلي لتقرير التسليم والمراجعة المستقلة وSHA الرأس ونتيجة P0/P1، ونطاق فرق Git '
    'وطرفَي إعادة التسمية، وتطبيع مسارات Windows، واحتساب السقف والأدلة والأصول الثنائية '
    'وفق §3؛ توثيق صيغة التقرير وإدراج test_pr_checks.py في run_all.py؛ بعد PR-005'
    ),"Tools",300,150,"PY","")
P[-1].update(standalone=True, plan_id="PR-005B")
pr(F,"CI","DependencyGate: Allowlist + فحص UPM وDLL وPlugins + اختبار رفض","Tools",380,200,"PY","")
pr(F,"Unity","انتقال URP فقط + صور مرجعية قبل/بعد","Architect",150,50,"URP","F")
pr(F,"Unity","تعطيل وحدات Unity غير المطلوبة بعد فحص المراجع","Architect",150,100,"UE")
pr(F,"Unity","نقل نموذج 0.2 للهيكل بلا تغيير سلوك + Golden Tests (مقارنة قبل/بعد URP)","Architect",300,300,"UE, UTF","")
pr(F,"Unity","مقارنة سلوكية آلية (نفس المدخلات، القديم مقابل المنقول)","QA",200,200,"C#, UTF","")
pr(F,"Unity","run_tests.ps1 + build.ps1 كـCLI موحد + تقرير نتائج","Tools",250,0,"UTF","")
# ---------- Foundation libs ----------
pr(F,"Foundation","DeterministicRng بتيارات منفصلة","Gameplay",200,150,"C#","")
pr(F,"Foundation","Vec2 والرياضيات بلا Unity","Gameplay",250,150,"C#","")
pr(F,"Foundation","المعرّفات النوعية (ContentId، EntityId، DashId…)","Architect",200,120,"C#","")
pr(F,"Foundation","Buffers وPools نقية بلا تخصيص ذاكرة + Sandspire.Foundation.Ordered.CopyKeys بترتيب حتمي ودون تخصيص","Gameplay",250,150,"C#, PERF","")
pr(F,"Foundation","FixedStepClock 120Hz + Hit-stop + overrun","Gameplay",250,180,"C#","")
pr(F,"Contracts","ناقل الأحداث النوعي (readonly struct، 0B، ترتيب صريح)","Architect",280,200,"C#, PERF","")
pr(F,"Foundation","واجهة Logging بلا تخصيص في الحلقة","Tools",150,80,"C#","")
# ---------- P0: Content pipeline + movement ----------
A="P0"
pr(A,"Runs","Runs: minimal SimulationHost — الساعة وتيارات RNG وIHitStopRequester وIEntityIdAllocator وترتيب الخطوة وISimCommandSink وعلامة الإيقاف في RunManager؛ بعد PR-012 وPR-013 وقبل PR-020، واستكمال RunManager في PR-048","Gameplay",250,150,"C#")
P[-1]["standalone"] = True
P[-1]["plan_id"] = "PR-013A"
pr(A,"Content","JSON Schemas: balance + enemies + skills","Content",350,0,"JSON","F")
pr(A,"Content","JSON Schemas: rooms + towers + bosses + economy","Content",400,0,"JSON","")
pr(A,"CI","مدقق المحتوى: Schema + المراجع + المعرّفات المكررة","Tools",300,180,"PY, JSON","")
pr(A,"Content","ContentJsonLoader + DTOs + تحويل لنماذج النطاق","Content",350,200,"NJ","")
pr(A,"Editor","ContentCatalogGenerator حتمي (تشغيلين = صفر فرق)","Tools",380,200,"NJ, UE","")
pr(A,"Content","content-manifest + الإصدارات الخمسة + البصمات","Content",200,100,"NJ, PY","")
pr(A,"Content","balance/combat.json + CombatSettings (أرقام GDD 4)","Content",250,100,"NJ","")
pr(A,"Movement","DashModel في وحدة Movement + اختبارات","Gameplay",300,250,"C#","")
pr(A,"Movement","PlayerMotor: الجاذبية والسقوط والهبوط","Gameplay",320,280,"C#","")
pr(A,"Movement","SweptCollision نقي + عقد ICollisionWorld","Gameplay",320,300,"C#","")
pr(A,"Movement","التمسك بالجدار والانزلاق","Gameplay",250,200,"C#","")
pr(A,"Movement","إبطاء التصويب ورصيده","Gameplay",200,150,"C#","")
pr(A,"Movement","مساعد التصويب","Gameplay",250,200,"C#","")
pr(A,"Movement","حالات الحواف (زوايا، جداران، منصة ضيقة، عدو خلف جدار)","QA",0,400,"C#, UTF","")
pr(A,"Gameplay.Unity","TouchInputAdapter (EnhancedTouch)","Gameplay",220,120,"IS, UTF","")
pr(A,"Gameplay.Unity","HeroController محوّل + UnityCollisionWorld (SphereCast) + MotorSnapshot","Gameplay",280,140,"UE, UTF","")
pr(A,"Presentation","خط التصويب ونقطة الهبوط","VFX",200,60,"UE, URP","")
pr(A,"Presentation","CameraRigAdapter (اتباع عمودي، اهتزاز، تكبير)","VFX",250,80,"CM","")
pr(A,"UI","لوحة إعدادات الإحساس (3 إعدادات متباينة) — 0.3","UI",300,100,"UITK","")
pr(A,"Infrastructure","Metrics: Input→Sim منفصل عن Input→Render + عينات الأداء","Infrastructure",280,120,"UE","")
pr(A,"Infrastructure","LocalAnalyticsService (ملفات قياس)","Infrastructure",250,120,"NJ","")
# ---------- P1: Combat vertical slice ----------
B="P1"
pr(B,"Combat","HitCandidate + HitRegistry (إصابة واحدة لكل اندفاعة)","Gameplay",250,200,"C#","P0")
pr(B,"Combat","DamageCalculator والسقوف (GDD 8.5)","Gameplay",250,250,"C#","")
pr(B,"Combat","CombatResolver (منسق دورة الضربة)","Gameplay",320,280,"C#","")
pr(B,"Combat","ComboTracker والنقاط","Gameplay",250,200,"C#","")
pr(B,"Combat","PlayerState: القلوب والحصانة والحاجز","Gameplay",280,220,"C#","")
pr(B,"Combat","IHitModifier وخط معالجة المعدّلات","Gameplay",200,150,"C#","")
pr(B,"Combat","التأثيرات: الإطار + الحرق","Gameplay",300,200,"C#","")
pr(B,"Combat","التأثيرات: البرودة والتجمد والكهرباء","Gameplay",300,220,"C#","")
pr(B,"Enemies","EnemyState + EnemyDefinition","EnemyAI",280,180,"C#","")
pr(B,"Enemies","إطار وحدات السلوك + جدولة 10–20Hz","EnemyAI",320,220,"C#","")
pr(B,"Enemies","سلوك الاقتراب والضربة القريبة","EnemyAI",250,180,"C#","")
pr(B,"Enemies","سلوك الرمي والمقذوفات والإنذار","EnemyAI",300,220,"C#","")
pr(B,"Enemies","سلوك الدرع الأمامي","EnemyAI",250,180,"C#","")
pr(B,"Gameplay.Unity","EnemyAgent + Pooling","EnemyAI",250,120,"UE, UTF","")
pr(B,"Editor","مولّد Prefabs الأعداء من البيانات","Tools",300,120,"UE","")
pr(B,"Content","بيانات E01–E03","Content",200,60,"JSON","")
pr(B,"Rooms","نموذج الغرفة النصية + المحلل","Content",280,220,"C#","")
pr(B,"Gameplay.Unity","RoomBuilder (منصات، جدران، نقاط ظهور)","Gameplay",300,120,"UE, UTF","")
pr(B,"Rooms","الجدران والصخور القابلة للكسر","Gameplay",220,150,"C#","")
pr(B,"Rooms","أهداف الغرفة: القضاء على الجميع، المخرج","Gameplay",250,180,"C#","")
pr(B,"Art","خط Blender: تنظيف GLB وتحويل WebP→PNG","Art",300,0,"BPY","")
pr(B,"Art","خط Blender: LOD والتصدير + سجل الحقوق","Art",280,0,"BPY, PY","")
pr(B,"Art","فحص تراخيص الأصول + Asset Manifest في CI","Tools",250,150,"PY")
pr(B,"Presentation","Toon Shader + Outline انتقائي","VFX",150,0,"URP","")
pr(B,"Presentation","AnimatorBridge (Mecanim) للبطل","VFX",280,100,"UE","")
pr(B,"Editor","توليد Animator Controller للبطل (Editor API)","Tools",250,60,"UE","")
pr(B,"Presentation","آثار السيف والاندفاع","VFX",200,40,"UE, URP","")
pr(B,"Presentation","ShatterPool + شظايا معدّة للفصائل","VFX",300,100,"UE","")
pr(B,"Presentation","مؤثرات الإصابة (Pool)","VFX",220,60,"UE","")
pr(B,"Infrastructure","HapticsService (Android JNI + iOS أصلي + Null)","Infrastructure",300,100,"AJNI, UE","")
pr(B,"Presentation","AudioService + Mixer + Pool","Audio",300,100,"UE","")
pr(B,"Presentation","ربط مؤثرات صوت P0","Audio",180,40,"UE","")
pr(B,"Presentation","اهتزاز الكاميرا والوميض + خيارات الوصول","VFX",200,60,"CM, UE","")
pr(B,"UI","UIFlowController + الملاحة + ViewModel","UI",320,150,"UITK","")
pr(B,"UI","Localization + ATG + الخطوط + جداول النصوص","UI",250,80,"LOC, UITK","")
pr(B,"UI","HUD (قلوب، شحنات، تقدم، سلسلة)","UI",320,120,"UITK","")
pr(B,"Content","3 غرف Slice: حركة خالصة، سلسلة قتل، درع/خطر","Content",300,0,"JSON","")
pr(B,"QA","مشهد PlayMode Smoke لدورة غرفة","QA",0,300,"UTF","")
pr(B,"Infrastructure","CodeCoverage + MemoryProfiler في CI","Tools",150,0,"COV, MEMP","")
pr(B,"QA","أتمتة قياس الأداء على Android فعلي وربطها بالـCommit","QA",300,200,"PERF, UTF")
# ---------- P2: Tower 1 ----------
C="P2"
pr(C,"Runs","عقد نقاط استكمال الجولة وملكية حالة الحفظ + استكمال RunManager","Gameplay",180,170,"C#","P1")
pr(C,"Runs","RunState + آلة حالات الجولة","Gameplay",320,280,"C#")
pr(C,"Gameplay.Unity","RunDirector","Gameplay",250,120,"UE, UTF","")
pr(C,"Runs","المفترقات والنسخ الخطرة","Gameplay",250,200,"C#","")
pr(C,"Rooms","الأهداف: المفاتيح، الحماية، الهروب، ميزانية الاندفاع","Gameplay",300,220,"C#","")
pr(C,"Rooms","إطار الأخطار البيئية","Gameplay",280,200,"C#","")
pr(C,"Rooms","انتقالات الغرف والظهور","Gameplay",250,150,"C#, UE","")
pr(C,"Rooms","RoomValidator الساكن","Tools",320,250,"C#","")
pr(C,"Rooms","RoomValidator الديناميكي (محاكاة مسارات)","Tools",350,280,"C#","")
pr(C,"Rooms","RoomGenerator (اختيار القوالب والقواعد)","Gameplay",320,280,"C#","")
pr(C,"CI","validate_rooms في CI","Tools",150,60,"PY","")
pr(C,"Skills","SkillCatalog + المستويات","Gameplay",280,200,"C#","")
pr(C,"Skills","SkillDraft (الندرة، الأهلية، التركيبات)","Gameplay",350,300,"C#","")
pr(C,"Skills","مهارات البرق L01–L03","Gameplay",280,220,"C#","")
pr(C,"Skills","مهارات النار F01–F03","Gameplay",280,220,"C#","")
pr(C,"Skills","مهارات الجليد I01–I03","Gameplay",280,220,"C#","")
pr(C,"Skills","مهارات الاندفاع D01–D03","Gameplay",280,220,"C#","")
pr(C,"Skills","مهارات البقاء S01–S03","Gameplay",280,220,"C#","")
pr(C,"Bosses","إطار الزعماء (مراحل، أنماط، نقاط ضعف)","EnemyAI",350,280,"C#","")
pr(C,"Gameplay.Unity","BossStateMachine Unity","EnemyAI",250,120,"UE, UTF","")
pr(C,"Bosses","مكتبة أنماط هجوم مشتركة","EnemyAI",320,220,"C#","")
pr(C,"Bosses","M01 رَجْم","EnemyAI",220,150,"C#, JSON","")
pr(C,"Bosses","B01 حارس الصخور","EnemyAI",300,200,"C#, JSON","")
pr(C,"Economy","Wallet + RewardLedger (Idempotent، اختبارات الذرية)","Infrastructure",300,300,"C#","")
pr(C,"Economy","RewardCalculator (معادلات GDD 9.2)","Gameplay",220,200,"C#","")
pr(C,"Infrastructure","SaveRepository JSON ذري + نسخ احتياطية","Infrastructure",320,220,"NJ","")
pr(C,"Infrastructure","ترحيلات الحفظ","Infrastructure",200,180,"NJ","")
pr(C,"Runs","RunSnapshot والاستئناف من بداية الغرفة","Infrastructure",280,220,"C#, NJ","")
pr(C,"QA","حقن أعطال الحفظ والإغلاق المفاجئ","QA",0,350,"UTF","")
pr(C,"UI","شاشة اختيار المهارة","UI",280,100,"UITK, LOC","")
pr(C,"UI","شاشة المفترق","UI",220,80,"UITK, LOC","")
pr(C,"UI","شاشتا الفوز والخسارة","UI",300,100,"UITK, LOC","")
pr(C,"UI","شاشة الإيقاف","UI",180,60,"UITK, LOC","")
pr(C,"UI","القائمة الرئيسية","UI",250,80,"UITK, LOC","")
pr(C,"UI","شريط صحة الزعيم والتحذيرات","UI",200,60,"UITK","")
pr(C,"UI","مدير التعليم (الجزء 1: الحركة والقتل)","UI",280,120,"UITK, LOC","")
pr(C,"UI","مدير التعليم (الجزء 2: الرامي والدرع والمهارة)","UI",250,100,"UITK, LOC","")
pr(C,"UI","الراوية واللوحات القصصية والترجمة","UI",250,80,"UITK, LOC","")
pr(C,"Presentation","نظام الموسيقى بالطبقات","Audio",280,80,"UE","")
pr(C,"Content","قوالب T01: 6 ملفات مستقلة (1–6)","Content",600,0,"JSON","")
pr(C,"Content","قوالب T01: 6 ملفات مستقلة (7–12)","Content",600,0,"JSON","")
pr(C,"Content","تعريف البرج T01 ولوحته وأخطاره","Content",250,0,"JSON","")
pr(C,"QA","مشاهد أداء + قياس على الهاتف","QA",250,200,"PERF, UTF","")
pr(C,"Tools","iOS Smoke Build + توثيق البناء والتوقيع","Tools",250,100,"UE, Xcode")
# ---------- P3: shared systems ----------
D="P3"
pr(D,"Infrastructure","Addressables + IAssetLoadingService","Infrastructure",320,120,"ADDR","P2")
pr(D,"Progression","شجرة التطوير الدائم","Gameplay",300,250,"C#","")
pr(D,"Economy","الأسلحة W01–W03 وترقياتها","Gameplay",320,250,"C#, JSON","")
pr(D,"Economy","الدروع والتمائم","Gameplay",280,200,"C#, JSON","")
pr(D,"Progression","الأختام وتحديات الإتقان","Gameplay",300,220,"C#","")
pr(D,"Progression","الإنجازات A01–A18","Gameplay",280,200,"C#, JSON","")
pr(D,"Progression","الإنجازات A19–A36","Gameplay",280,200,"C#, JSON","")
pr(D,"Progression","المهام اليومية والأسبوعية (مصدر اليوم UTC، بلا اتصال)","Gameplay",300,220,"C#","")
pr(D,"Skills","التركيبات SYN01–SYN06 (L01+L03، L04+F04، L05+F02، F01+F05، F02+F07، I03+I04)","Gameplay",300,250,"C#","")
pr(D,"Skills","التركيبات SYN07–SYN12 (I03+I07، D03+L02، D04+F08، D05+I04، S03+I05، D07+D08)","Gameplay",300,250,"C#","")
pr(D,"Skills","SkillBalanceValidator (30 إطلاق + 10 مؤجلة)","Tools",250,200,"C#","")
pr(D,"Tools","محاكاة الاقتصاد (1,000 مسار)","Tools",450,100,"PY","")
pr(D,"Tools","تقرير عتبات الضرر لكل سلاح وعدو","Tools",300,80,"PY","")
pr(D,"UI","خريطة الأبراج","UI",280,100,"UITK, LOC","")
pr(D,"UI","المستودع: التطوير والأسلحة","UI",300,100,"UITK, LOC","")
pr(D,"UI","المستودع: الدروع والتمائم والأزياء","UI",280,100,"UITK, LOC","")
pr(D,"UI","المتجر (ذهب وجواهر)","UI",300,100,"UITK, LOC","")
pr(D,"UI","الإعدادات (1)","UI",250,80,"UITK, LOC","")
pr(D,"UI","الإعدادات (2) + المعايرة","UI",250,80,"UITK, LOC","")
pr(D,"UI","شاشات الإنجازات والمهام","UI",300,100,"UITK, LOC","")
pr(D,"Infrastructure","SettingsSave","Infrastructure",150,100,"NJ","")
pr(D,"Infrastructure","مزود تخزين اقتصادي متسق (1): ADR + المزود خلف ISaveRepository","Infrastructure",200,180,"C#, NJ")
pr(D,"Infrastructure","مزود تخزين اقتصادي متسق (2): Commit/Rollback + IL2CPP Android/iOS","Infrastructure",150,170,"C#, NJ")
pr(D,"QA","اختبارات الحفظ والاستكمال على Android وiOS","QA",0,350,"UTF")
# ---------- P4-P6: towers 2..10 ----------
enemy_beh = {2:"الارتداد الرملي والحفر",3:"الاستدعاء والتقييد بالخيوط",4:"الانفجار والقذف الناري",5:"الطيران والانقضاض",6:"الهجوم المضاد والصعق",7:"النسخ الوهمية والانتقال",8:"الأبراج والإصلاح",9:"الدوامات والتيارات",10:"الحماية البلورية والاستدعاء المتقدم"}
names = {2:"كثبان السراب",3:"كهوف العناكب",4:"الحرّات البركانية",5:"قمم الصقيع",6:"حصن العواصف",7:"أطلال السراب",8:"المدينة الحديدية",9:"جبال الرياح",10:"عرش الشظايا"}
for t in range(2,11):
    ph = "P4" if t<=3 else ("P5" if t<=6 else "P6")
    ne = 3 if t<=8 else 2
    pr(ph,"Enemies",f"T{t:02d}: سلوكيات جديدة ({enemy_beh[t]})","EnemyAI",320,240,"C#","P3" if t==2 else "")
    pr(ph,"Content",f"T{t:02d}: بيانات {ne} أعداء جدد","Content",60*ne+80,60,"JSON")
    pr(ph,"Rooms",f"T{t:02d}: آلية البيئة والأخطار ({names[t]})","Gameplay",300,220,"C#")
    pr(ph,"Bosses",f"M{t:02d}: الزعيم المصغر","EnemyAI",220,150,"C#, JSON")
    pr(ph,"Bosses",f"B{t:02d}: الزعيم النهائي","EnemyAI",320,220,"C#, JSON")
    pr(ph,"Content",f"T{t:02d}: قوالب الغرف 1–6","Content",600,0,"JSON")
    pr(ph,"Content",f"T{t:02d}: قوالب الغرف 7–12 + تعريف البرج","Content",700,0,"JSON")
    pr(ph,"Art",f"T{t:02d}: استيراد أصول البرج والأعداء والزعماء","Art",120,0,"BPY, GLTF")
    pr(ph,"Presentation",f"T{t:02d}: مؤثرات وصوت وموسيقى البرج","VFX",220,40,"UE, URP")
# extra skills & modes
pr("P4","Skills","مهارات L04–L06 وF04–F06","Gameplay",320,260,"C#")
pr("P4","Skills","مهارات I04–I06 وD04–D06 وS04–S06","Gameplay",350,280,"C#")
pr("P4","Runs","الصعود اللانهائي","Gameplay",300,220,"C#")
pr("P5","Runs","التحدي اليومي (بذرة موحدة، محلي)","Gameplay",280,200,"C#")
pr("P5","Runs","أنماط صدى البرج","Gameplay",250,180,"C#")
pr("P6","Content","القصة: مشاهد الكشف والنهاية","Content",250,40,"UITK, LOC")
# ---------- P7: Alpha/Beta + monetization ----------
E="P7"
pr(E,"Contracts","IAdService وIPurchaseService وICrashReporter","Architect",150,50,"C#","P6")
pr(E,"UI","الموافقة والخصوصية (+ATT عند الانطباق) قبل تفعيل أي SDK","UI",250,80,"UITK, LOC")
pr(E,"Infrastructure","LevelPlay adapter + تحميل مسبق","Infrastructure",320,150,"LP, EDM")
pr(E,"Infrastructure","سياسة الإعلانات: تعريف الجولة المؤهلة وبداية اليوم وحفظ العدادات بين الجلسات","Infrastructure",280,250,"C#")
pr(E,"Infrastructure","IAP adapter + كتالوج المنتجات","Infrastructure",320,150,"IAP")
pr(E,"Infrastructure","إزالة الإعلانات + التحقق من الإيصال + الاستعادة","Infrastructure",250,180,"IAP")
pr(E,"QA","اختبارات الاستحقاقات: الاستعادة وتكرار الإشعارات وفشل الشراء","QA",250,250,"IAP, UTF")
pr(E,"Infrastructure","Firebase Analytics adapter (غير نشط حتى الموافقة)","Infrastructure",300,120,"FB, EDM")
pr(E,"Infrastructure","Crashlytics adapter","Infrastructure",150,50,"FB")
pr(E,"UI","أزرار الإعلانات في النتيجة والمتجر والصندوق اليومي","UI",250,80,"UITK, LOC")
pr(E,"Content","الترجمة الإنجليزية الكاملة","Content",400,0,"LOC")
pr(E,"QA","اختبار A/B لأثر الإعلانات البينية","QA",200,100,"FB")
# ---------- P8: release ----------
R="P8"
pr(R,"Tools","خط iOS النهائي + التوقيع (خارج المستودع)","Tools",250,0,"UE, Xcode","P7")
pr(R,"Tools","خط Android Release (AAB) بلا أسرار","Tools",200,0,"UE")
pr(R,"QA","توسيع قياس الأجهزة لكل الأبراج","QA",200,100,"PERF, UTF")
pr(R,"QA","تحسين الأداء والذاكرة","QA",400,200,"MEMP, PERF")
pr(R,"Docs","سياسة الخصوصية والتراخيص THIRD_PARTY_NOTICES","Architect",300,0,"—")

# ---------- Test policy (v2, Khalid 2026-11-25) ----------
# Tests only where a bug is silent. What the eye judges (UI, feel, VFX, camera, art, content data) gets 0 tests:
# Khalid judges it on the emulator. Tests ship inside the same PR as the code, never as standalone PRs.
SILENT = ("حفظ","Save","Wallet","Ledger","Reward","IAP","إعلان","استحقاق","الشراء","ترحيل","Snapshot","استكمال","Damage","الضرر","Rng","FixedStep","الأحداث","تخزين","Catalog","المحتوى","المعرّفات","DependencyGate","Settings")
RATIO = {"Economy":0.6,"Combat":0.6,"Infrastructure":0.35,"Foundation":0.45,"Contracts":0.5,"Runs":0.4,"Progression":0.5,
         "CI":0.4,"Tools":0.15,"Movement":0.45,"Skills":0.35,"Enemies":0.3,"Bosses":0.25,"Rooms":0.35,"Content":0.0,
         "Gameplay.Unity":0.0,"Presentation":0.0,"UI":0.0,"Art":0.0,"Editor":0.0,"Unity":0.25,"Docs":0.0}
# Sol review 2026-11-25: keep tests where Khalid's eye cannot catch the bug
NOCAP = ("Wallet","Ledger","SaveRepository","ترحيلات الحفظ","RunSnapshot","IAP","إزالة الإعلانات","سياسة الإعلانات","تخزين اقتصادي","ContentCatalogGenerator","UnityCollisionWorld")
FIXED = {"RoomValidator":150,"SkillDraft":150,"مولّد Prefabs":80,"مقارنة سلوكية":150,"مدقق المحتوى":180}
import re
def apply_test_policy(plist):
    keep=[]; carry=0
    for p in plist:
        if p["code"]==0:  # standalone QA/test PR -> fold into neighbour unless it guards silent failure
            if re.search("حفظ|الاستحقاقات|Smoke|حالات الحواف",p["title"]):
                p["test"]=min(p["test"],200); keep.append(p)
            else:
                carry+=0
            continue
        if any(k in p["title"] for k in NOCAP):  # Sol: no ratio cap on money/save/collision/deterministic generation
            keep.append(p); continue
        for k,v in FIXED.items():
            if k in p["title"]: p["test"]=v; break
        else:
            v=None
        if v is not None: keep.append(p); continue
        r=RATIO.get(p["module"],0.2)
        if any(k in p["title"] for k in SILENT): r=max(r,0.6)
        if p["module"] in ("UI","Presentation","Art","Content") : r=0.0
        p["test"]=int(round(min(p["test"], p["code"]*r)/10.0)*10)
        keep.append(p)
    plist[:]=keep
apply_test_policy(P)
for item in P:
    if item.get("plan_id") == "PR-005B": item["test"] = 150

if __name__=="__main__":
    import collections
    tot=collections.OrderedDict()
    for p in P:
        k=p["phase"]; t=tot.setdefault(k,[0,0,0]); t[0]+=1; t[1]+=p["code"]; t[2]+=p["test"]
    s=[0,0,0]
    for k,v in tot.items():
        print(k, v, v[1]+v[2]); s=[a+b for a,b in zip(s,v)]
    print("TOTAL PRs",s[0],"code",s[1],"tests",s[2],"all",s[1]+s[2])
    big=[p for p in P if p["code"]+p["test"]>800]; print("PRs >800:",len(big))

# ---------- Writers & merge (v3, Khalid 2026-11-25) ----------
# Writers: Luna 6 = most work; Terra 6.2 = medium complexity; Sol 6.2 = very complex. Reviewer: Claude Sonnet 5.5 for all.
SOL_KEYS = ("SimulationHost", "FixedStepClock","ناقل الأحداث","SweptCollision","CombatResolver","Wallet","Ledger","SaveRepository","ترحيلات الحفظ",
            "RunSnapshot","تخزين اقتصادي","RoomValidator الديناميكي","RoomGenerator","ContentCatalogGenerator","DependencyGate",
            "إزالة الإعلانات","سياسة الإعلانات","عقد نقاط استكمال","المجلدات و21","DeterministicRng","نقل نموذج 0.2")
TERRA_MODULES = ("Movement","Combat","Runs","Economy","Progression","Infrastructure","Foundation","Contracts","CI","Unity","Gameplay.Unity")
TERRA_KEYS = ("إطار","SkillDraft","SkillCatalog","التركيبات","RoomValidator","ContentJsonLoader","مدقق المحتوى","BossStateMachine",
              "مكتبة أنماط","Schemas","UIFlowController","Localization","AnimatorBridge","Addressables","IAP","LevelPlay","Firebase",
              "محاكاة الاقتصاد","حقن أعطال","الاستحقاقات","انتقالات الغرف","نموذج الغرفة","المفترقات","الصعود","التحدي اليومي",
              "سلوكيات جديدة","الزعيم","M01","B01","آلية البيئة","إطار الأخطار","سلوك ")
SENSITIVE_KEYS = SOL_KEYS + ("IAP","Contracts","الاستحقاقات","حفظ","SettingsSave","UnityCollisionWorld")
def writer_for(p):
    if p["module"]=="Docs": return "Claude"
    if any(k in p["title"] for k in SOL_KEYS): return "Sol 6.2"
    if p["module"] in TERRA_MODULES or any(k in p["title"] for k in TERRA_KEYS): return "Terra 6.2"
    return "Luna 6"
def cap_for(p):
    m=p["module"]
    if any(k in p["title"] for k in SENSITIVE_KEYS) or m=="Contracts": return 600
    if m=="Docs": return 400
    if m=="Foundation": return 800
    if m in ("Content","Art"): return 2500
    if m in ("UI","Presentation"): return 1000
    if m in ("Editor","CI","Tools","QA"): return 800
    return 1000
def merge(plist):
    for i,p in enumerate(plist): p["owner"]=p.get("writer", writer_for(p)); p["cap"]=cap_for(p); p["i"]=i
    out=[]; open_={}
    for p in plist:
        sens = p["cap"]==600 or p.get("standalone", False)
        mod = "Tooling" if p["module"] in ("QA","Tools","CI") else p["module"]
        key=(p["phase"],mod,p["owner"],p["cap"])
        g=open_.get(key)
        n=p["code"]+p["test"]
        if g and not sens and g["code"]+g["test"]+n<=g["cap"]:
            g["parts"].append(p["title"]); g["code"]+=p["code"]; g["test"]+=p["test"]
            for l in [x.strip() for x in p["libs"].split(",")]:
                if l and l not in g["libs"].split(", "): g["libs"]+=", "+l
        else:
            g=dict(p); g["parts"]=[p["title"]]; out.append(g)
            if not sens: open_[key]=g
    for g in out: g["title"]="؛ ".join(g["parts"])
    plist[:]=out
merge(P)
