# PR-006EAA — Foundation

<!-- Controller spec SHA-256: fe0373c3127203074824e631cbaa1e983a6bb2f3582a22e31db910c80d4cc20f -->

مرحلة `foundation`، بوابتا الخطة `phase.contracts` و`test-assembly-adr`. الكاتب Terra 6.2. تقدير الخطة 70 سطر تنفيذ و60 سطر اختبار.

## Scope

- أنشئ مصدر سياسة حواف الاختبار الداخلية المباشرة وحصصها في `TestAssemblyReferenceAllowlist.cs` وفق GDD §§14.4 و14.9 و14.12 (ARCH-01 وARCH-08) وArchitecture §§1 و3 و9 و10.1. العقد الساري هو ADR-0001 في `docs/CONTRACTS.md`، بما فيه قاعدة Foundation للتجميعات، وتخضع كل حافة اختبار داخلية لعضوية القائمة بموجب `docs/ADR/ADR-test-assembly-references.md` المعتمد في 2026-12-02. حافظ على سياسة الحزم في `docs/DEPENDENCIES.md` §§3 و6–7.
- سجّل اسم تجميعة الاختبار والهدف والصف المستهلك لكل حافة. حصة إنشاء المصدر للصف PR-006EAA هي 35 سطرًا مشتركة للحواف الخمس القائمة، وحصة مرافقه 5 أسطر.

| Test assembly | Target | Consuming row |
| --- | --- | --- |
| Sandspire.Tests.Core | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Gameplay.Unity | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Editor | PR-006EAA |

- ضع حصص الحواف الداخلية في المصدر نفسه. لكل حافة تُكتشف لاحقًا، نسّق مع المتحكم لتسجيل التجميعة والهدف والصف المستهلك والحصة واعتمادياته ومساراته قبل إضافتها في الصف المستهلك. يسجل ذلك الصف مخرجات التوليد ومرافقات Unity المضافة والمعدلة والمحذوفة ويجدّد بصماتها مع حفظ GUIDs. تبقى المراجع الخارجية في `FoundationLayout.cs`.
- اجعل فاحص Python يقرأ سياسة C# من جذر المرشح بالمكتبة القياسية. افشل بتشخيص واضح عند فقد المصدر أو تعذر قراءته أو فساد بنيته أو سجلاته. افحص عضوية كل حافة داخلية مباشرة محلولة من التجميعات الثلاث، بما فيها Foundation وContracts. حصص الأسطر تخص تعديلات المصدر. تبقى حدود الإنتاج العددية وقواعد الحل والدورات وحظر اعتماد الإنتاج على الاختبارات سارية. حافظ على الاستدعاء الحالي بجذر صريح أو افتراضي وعلى مسار EditMode القديم.
- يشمل تسليم Unity ملف سياسة Editor الجديد ومرافقه فقط. سجل المخرجات المولّدة المضافة والمعدلة والمحذوفة فارغ، بما فيها مرافقات المخرجات. استبعد أي تغيير في حواف asmdef أو ملفات التوليد الحالية أو البصمات أو GUIDs القائمة أو العقود أو الحزم أو المشاهد أو الحفظ أو منطق اللعب أو مشغّل الفحوص أو CI السحابي أو workflows. ربط `FoundationChecks.CheckGraph` ضمن PR-006EAB.

## Dependencies

- PR-004A
- PR-006DB

## Allowed paths
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs`
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta`
- `tools/ci/check_asmdef_deps.py`
- `tools/ci/test_asmdef_deps.py`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework
- PY — Python 3.12
- NET — .NET 10 LTS + Microsoft.CodeAnalysis

## Acceptance

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| مصدر الحواف والحصص | `BaselinePolicy` يطابق الحواف الخمس وسجلات الصف والحصص ويؤكد قبول رسم المرشح | ملف السياسة وفاحص المرشح المباشر | عقد تبعيات تجميعات الاختبار وأصل C# في Editor ومرافقه |
| تبديل سياسة المرشح | `CandidatePolicySwap` يبدّل مصدر السياسة وحده في جذر العينة ويلاحظ تغير نتيجة الفحص للرسم نفسه | `tools/ci/test_asmdef_deps.py` | عقد جذر المرشح |
| فساد السياسة | `InvalidPolicyFails` يثبت خروجًا غير صفري وتشخيصًا لمسار السياسة عند فقد الملف أو فساده | `tools/ci/test_asmdef_deps.py` | عقد مدخلات الفاحص |
| قبول DAG | `ListedDagPasses` يقبل قائمة عينة تشمل Foundation وContracts وخمسة أهداف داخلية أخرى محلولة في رسم لا دوري | `tools/ci/test_asmdef_deps.py` | عقد عضوية حواف الاختبار |
| رفض حافة بالعدد نفسه | `UnlistedResolvedTargetFails` يستبدل هدفًا بهدف موجود ومحلول خارج القائمة مع ثبات عدد الحواف ويتحقق من خروج غير صفري وتشخيص اسم المصدر والهدف وغياب العضوية | `tools/ci/test_asmdef_deps.py` | عقد العضوية والتشخيص |
| Foundation وContracts | `MissingMembershipFails` يحذف كل هدف على حدة من سياسة العينة مع بقاء حافته وتعريفه في الرسم ويتحقق من رفض العضوية لكل منهما | `tools/ci/test_asmdef_deps.py` | عقد الحواف الداخلية الأساسية |
| ضوابط الرسم القائمة | `GraphGuardsPreserved` يغطي حدود الإنتاج وحظر إنتاج إلى اختبار والدورات وحل الاسم وGUID ورفض المراجع المفقودة والملتبسة وشرط `noEngineReferences` | `tools/ci/test_asmdef_deps.py` | عقد رسم تبعيات الإنتاج والاختبارات |
| المسار القديم | `LegacyPathPreserved` يثبت استمرار قبول تجميعة EditMode القديمة في مسارها واستمرار تشغيل المدخل بجذر صريح أو افتراضي | فاحص المرشح المباشر ومرحلة Unity EditMode لدى المتحكم | `Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef` |
| ثبات المخرجات | `GeneratedArtifactsUnchanged` يثبت نجاح فحص التوليد وخلو فرق المرشح من أي تعديل للحواف أو المخرجات ومرافقات المخرجات والبصمات وGUIDs القائمة | `check_generated.py` وفرق المرشح عن أساسه | asmdefs ومخرجات التوليد وملف البصمات |

## Tests

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

- من جذر المرشح شغّل `python tools/ci/check_asmdef_deps.py .` وتوقّع `asmdef_deps: PASS` وخروج 0. شغّل `python tools/ci/test_asmdef_deps.py` وتوقّع نجاح الحالات القائمة والجديدة وخروج 0. استخدم جذورًا مؤقتة لحالات القبول والرفض وشغّلها بلا تخطٍ أو شروط بيئية.
- من جذر المرشح شغّل `python tools/ci/check_generated.py` وتوقّع `generated: PASS` وخروج 0. افحص فرق المرشح عن أساسه للتحقق من ثبات المخرجات وبصماتها وGUIDs ومن حصر التنفيذ في المسارات المسموحة.
- من جذر المرشح شغّل `python tools/ci/run_all.py` وتوقّع `ALL: PASS` وخروج 0. عند تغيير قائمة فحوص المشغّل في صف مخوّل، حدّث الاختبارين التجميعيين وشغّلهما محليًا عبر `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` وتوقّع خروج 0 من كليهما. اشتق أعداد الفحوص المتوقعة من قائمة الفحوص دون تثبيت الإجمالي.
- يشغّل المتحكم وحده Unity EditMode لإثبات نجاح الترجمة والاختبارات القائمة، بما فيها تجميعة EditMode القديمة.
- وفق Architecture §10.1 ركّز الاختبارات على إخفاقات قراءة السياسة وإنفاذ العضوية وحل الرسم التي قد تمر صامتة. عند تغيير منطق اللعب يكفي اختبار الحالات الأساسية وحالة حافة أو اثنتين. يتطلب تغيير المظهر أو الإحساس قبولًا مرئيًا بتجربة بشرية ولقطة أو فيديو للتغيير البصري. القبول المرئي واختبار اللعب ودليل Android غير منطبقة هنا لأن نطاق الصف سياسة التجميع وفاحصها.

## Limits

- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` — 35 سطر تنفيذ متغيّر، وسقف ملف أداة Editor هو 350 سطرًا.
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta` — 5 أسطر متغيّرة من تقدير التنفيذ.
- `tools/ci/check_asmdef_deps.py` — 30 سطر تنفيذ متغيّر.
- `tools/ci/test_asmdef_deps.py` — 60 سطر اختبار متغيّر.
- `docs/tasks/PR-006EAA.md` — 110 أسطر للمواصفة قبل إدراج Evidence.
- حدود Architecture §1 للدالة 40 سطرًا و4 معاملات، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. في C# لكل ملف نوع عام واحد على المستوى الأعلى وحتى 3 أنواع غير عامة. لكل صنف 12 حقلًا (20 لـDTO أو Record بلا منطق)، و10 دوال عامة و3 واجهات، وحتى 5 تبعيات للمنشئ.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف، شاملًا الكود والاختبارات ومواصفة المهمة. إذا لم يتسع السقف فتوقف وأبلغ `needs slicing`.
- إذا لم تكفِ المكتبات المسموحة وواجهات Unity المدمجة و.NET BCL، فتوقف وأبلغ بسطر `NEEDS_LIBRARY: yes` ثم اذكر الحاجة غير الملبّاة في السطر التالي.
- سجّل في التسليم الملفات والأوامر ومخرجاتها وعدد الاختبارات ونتائجها ومدتها وحجم الإضافات والحذف والمشاكل المتبقية. يدرج المتحكم Evidence بعد إعداد المواصفة ويتولى المراجعات وتسجيل SHAs المراجعة والدمج.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

استعد فاحص Python واختباراته من أساس الصف، وأزل مصدر السياسة الجديد ومرافقه ضمن تراجع الصف. شغّل أوامر Python الأربعة في Tests من الجذر المستعاد وتوقّع نجاحها وخروج 0. تحقق من تطابق المخرجات والبصمات وGUIDs القائمة مع أساس الصف.
