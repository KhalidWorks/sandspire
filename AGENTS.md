# قواعد العمل — Sandspire

كل من يعمل على المشروع وكيل ذكاء اصطناعي، وخالد المالك والمراجع النهائي (غير مبرمج).

**اقرأ بالترتيب:** هذا الملف ← `docs/ARCHITECTURE.md` (كيف نبني: الوحدات والملكية والفحوص) ← `docs/DEPENDENCIES.md` (المكتبات المسموحة والممنوعة) ← ملف مهمتك في `docs/tasks/` ← أقسام `docs/GDD-v2.0.md` المذكورة في المهمة. لا تحتاج قراءة المشروع كله.

**Read docs/LESSONS.md before every task and follow every lesson.**

عند التعارض: GDD يحدد ماذا نبني، وARCHITECTURE يحدد كيف.

## مبادئ ثابتة
1. فصل المحاكاة عن العرض: المنطق يحسم الضربة والقتل، والأنيميشن عرض فقط (GDD 14.2).
2. مصدر واحد للحقيقة لكل قيمة: PlayerState، DashModel، EnemyState، CombatResolver، EconomyService، RewardLedger، RunManager.
3. المحتوى بيانات (ScriptableObjects)، لا نسخ أنظمة.
4. حدود الأحجام في ARCHITECTURE القسم 1 (منطق ≤ 350 سطر، MonoBehaviour ≤ 250، دالة ≤ 40).
5. لا تبعيات دائرية: Core لا يعرف UI/VFX/Audio/Save.
6. محاكاة ثابتة 120Hz مع Interpolation. لا `UnityEngine.Random` متفرق؛ مولّد مستقل بـ Seed.
7. كل مكافأة أو شراء عبر RewardLedger بمفتاح فريد (Idempotent).
8. لا تغيير صامت للتوازن؛ القيم في ملفات إعدادات، وأي تغيير لقاعدة معتمدة = ADR في `docs/ADR/`.

## الهيكل والحدود
كل التفاصيل في `docs/ARCHITECTURE.md`: Feature-first، 21 asmdef برسم تبعيات مغلق، Composition Root يدوي، حدود الأحجام (منطق 350 سطر، MonoBehaviour 250، اختبار 400، دالة 40)، وممنوع Service Locator وSingletons.

## المكتبات
قائمة مغلقة في `docs/DEPENDENCIES.md`. لا تثبّت أي حزمة أو DLL خارجها، ولا تحدّث إصدارًا داخل مهمة لعب.

## المعرّفات الثابتة
T01–T10، قوالب الغرف T01-01–T10-12، E01–E28، M01–M10، B01–B10، L/F/I/D/S01–08، SYN01–12، W01–W06، ARM00–ARM03، C01–C06، A01–A36. لا تتغير بتغيّر الاسم الظاهر.

## قبل أي PR شغّل
`python tools/ci/run_all.py` ويجب أن ينجح كله.

## شروط كل PR
- نطاق صغير مرتبط ببند في الوثيقة (اذكر رقم القسم).
- تُعد المواصفة بقالب `docs/tasks/README.md`، وتُنسق تعديلات الخطة مع المتحكم وفق ARCHITECTURE 9.
- تسجّل مهام التوليد كل المخرجات المضافة والمعدلة والمحذوفة مع `.meta`، وتحفظ GUIDs وتجدد البصمات في PR نفسه.
- اختبارات فقط حيث الخطأ صامت (الحفظ، العملات، المشتريات، الضرر، الحتمية) وحالات أساسية لمنطق اللعب. لا اختبارات للواجهات والإحساس والمؤثرات (ARCHITECTURE 10.1).
- تقرير: الملفات، الاختبارات ونتائجها، المشاكل المتبقية، ودليل تشغيل Android عند الحاجة.
- لقطة أو فيديو لأي تغيير بصري (أنيميشن، مؤثرات، واجهة).
- مراجعة مستقلة قبل الدمج، ولا دمج مع P0/P1 مفتوحة (GDD 15.6).
- «تم الإصلاح» بدون دليل = غير مقبول.

## البناء على جهاز Suknana
- المتغيرات: SANDSPIRE_SDK / SANDSPIRE_NDK / SANDSPIRE_JDK تشير لأدوات Unity المضمّنة في AndroidPlayer.
- `JAVA_TOOL_OPTIONS` و`SDKMANAGER_OPTS` = `-Duser.language=en -Duser.country=US -Duser.region=US` (لغة النظام العربية تكسر sdkmanager).
- المحاكي للاختبار الوظيفي فقط (1–15 إطار)؛ الأداء يُقاس على هاتف حقيقي.
- Android: IL2CPP، ARM64، min SDK 26 (ADR-0002)، target 36، Portrait.

## اللغة
الواجهة عربية RTL أساسية + إنجليزية. عالم اللعب واتجاه السحب ومواضع HUD لا تنعكس.
