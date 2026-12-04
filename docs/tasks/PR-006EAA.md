# PR-006EAA — Foundation

<!-- Controller spec SHA-256: ccb748ceb8ce153bdcb5c8d7043a453fa883b153e118e2043166e7c42dbf1eb0 -->

مهمة تأسيس (foundation) ضمن بوابتَي `phase.contracts` و`test-assembly-adr`. الكاتب Terra 6.2. تقدير الخطة 70 سطر تنفيذ و60 سطر اختبار.

## Scope

- أنشئ مصدر سياسة الحواف الداخلية المباشرة لتجميعات الاختبار في `TestAssemblyReferenceAllowlist.cs` داخل تجميعة المحرر. المرجع GDD §§14.4 و14.9 و14.12 (ARCH-01 وARCH-02 وARCH-08)، وArchitecture §§1 و3 و9 و10.1. العقود السارية هي حدود التجميعات في Architecture §3، وADR-0001 في `docs/CONTRACTS.md`، وحدود المكتبات في ADR-0005، و`docs/ADR/ADR-test-assembly-references.md` المعتمد في 2026-12-02.
- سجّل اسم التجميعة والهدف والصف المستهلك لكل حافة قائمة ضمن حصة المصدر البالغة 35 سطرًا. تسجّل الصفوف المستهلكة كل حافة داخلية مكتشفة أثناء الإعداد أو التنفيذ وحصتها في المصدر نفسه. إذا ظهرت حاجة خارج الحواف الخمس، نسّق تخصيصها مع المتحكم في الصف المستهلك قبل التنفيذ. تبقى المراجع الخارجية في `FoundationLayout.cs`.

| تجميعة الاختبار | الهدف الداخلي المباشر | الصف المستهلك لحصة التسجيل الأولية |
| --- | --- | --- |
| Sandspire.Tests.Core | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.PlayMode | Sandspire.Gameplay.Unity | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Foundation | PR-006EAA |
| Sandspire.Tests.Editor | Sandspire.Editor | PR-006EAA |

- اقرأ مصدر C# من جذر المرشح الممرر للفاحص، أو جذر المستودع الحالي في التشغيل الافتراضي، بالمكتبة القياسية لـPython. أخرج فشلًا صريحًا مع مسار السياسة وسبب الخطأ عند غياب المصدر أو تعذر قراءته أو فساد بنيته، بما فيه السجلات الناقصة أو الملتبسة. طبّق عضوية القائمة على كل هدف داخلي مباشر محلول، بما فيه Foundation وContracts، بعد الحل بالاسم أو GUID. حصص الأسطر توثّق تكلفة التنفيذ، وعضوية القائمة تحكم قبول الحافة.
- حافظ على حدود الإنتاج وقواعدها، بما فيها حظر اعتماد الإنتاج على الاختبارات، وفحص الدورات والحل بالاسم وGUID والمراجع المفقودة أو الملتبسة و`noEngineReferences` ومسار اختبارات EditMode القديم في `Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef` بمرجعه إلى `Sandspire.Core`. يملك PR-006EAB تطبيق السياسة في `FoundationChecks.CheckGraph`، ويملك PR-006EC ربطها بالمولّد.
- خارج النطاق تغيير أي حافة فعلية أو ملف asmdef أو GUID قائم أو مخرج مولّد أو بصمة، وتعديل مشغّل الفحوص أو الحزم أو إعدادات Unity أو CI السحابي أو workflows. جرد المخرجات المولّدة المضافة والمعدلة والمحذوفة ومرافقات تلك المخرجات فارغ. ملف `.meta` المسموح هو مرافق المصدر الجديد. لا أثر على أصول اللعب أو المشاهد أو صيغ الحفظ.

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
| السياسة الأولية | `InitialEdgesMatchLayout` يطابق الحواف الخمس مع المراجع المباشرة القائمة ويتحقق من تسجيل التجميعة والهدف والصف والحصة | `TestAssemblyReferenceAllowlist.cs` وفحص المرشح المباشر | عقد مراجع تجميعات الاختبار |
| مصدر المرشح | `CandidatePolicySwap` يبدّل السياسة وحدها تحت جذر عينة مؤقتة فيتغير حكم الفاحص على الرسم نفسه | `tools/ci/test_asmdef_deps.py` | عقد اختيار جذر الفاحص |
| فساد السياسة | `InvalidPolicyFailsClosed` يثبت خروجًا غير صفري وتشخيص مسار السياسة وسبب الرفض عند غيابها أو فسادها | `tools/ci/test_asmdef_deps.py` | عقد إنفاذ سياسة الاختبار |
| DAG بقائمة موسعة | `ExplicitSevenTargetDagPasses` يقبل رسمًا بلا دورات بحواف اختبار إلى Foundation وContracts وخمسة أهداف داخلية أخرى مدرجة | `tools/ci/test_asmdef_deps.py` | عقد عضوية حواف الاختبار |
| رفض هدف محلول | `SameCountUnlistedTargetFails` يستبدل هدفًا بآخر محلول غير مدرج ويثبت فشلًا مع تشخيص تجميعة المصدر والهدف وغياب العضوية مع ثبات عدد الحواف | `tools/ci/test_asmdef_deps.py` | عقد تشخيص عضوية الحافة |
| عضوية Foundation وContracts | `FoundationAndContractsRequireMembership` يحذف إدراج كل هدف على حدة من سياسة العينة مع إبقاء الحافة الفعلية ويثبت رفضها بالعضوية | `tools/ci/test_asmdef_deps.py` | عقد العضوية لكل هدف داخلي |
| قواعد الرسم القائمة | `GraphRulesPreserved` يحافظ على تغطية حدود الإنتاج والدورات وحل الاسم وGUID ورفض المراجع المفقودة والملتبسة وعلم المحرك وحظر إنتاج إلى اختبار والمسار القديم | `tools/ci/test_asmdef_deps.py` وفحص EditMode لدى المتحكم | عقود الرسم وتجميعة الاختبار القديمة |
| ثبات المخرجات | `GeneratedOutputsUnchanged` يثبت نجاح فحص التوليد وخلو الفرق من تغييرات asmdef والمخرجات والبصمات وGUIDs القائمة | `tools/ci/check_generated.py` وفرق المرشح مع أساسه | أصول Foundation المولّدة ومرافقات Unity |

## Tests

- من جذر المرشح شغّل `python tools/ci/check_asmdef_deps.py .` وتوقّع `asmdef_deps: PASS` وخروج 0. شغّل `python tools/ci/test_asmdef_deps.py` وتوقّع نجاح الحالات القائمة والجديدة وخروج 0. شغّل عينات القبول والرفض دائمًا بلا تخطٍ أو شروط بيئية.
- من الجذر نفسه شغّل `python tools/ci/check_generated.py` وتوقّع خروج 0 وثبات المخرجات والبصمات. افحص فرق المرشح مع أساسه للتأكد من حصر التغييرات في المسارات المحجوزة والمواصفة. شغّل `python tools/ci/run_all.py` وتوقّع `ALL: PASS` وخروج 0.
- عند تغيير قائمة فحوص المشغّل في صف مخوّل، حدّث الاختبارين التجميعيين وشغّلهما محليًا عبر `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` وتوقّع خروج 0 من كليهما. اشتق أعداد الفحوص المتوقعة من قائمة الفحوص دون تثبيت الإجمالي.
- شغّل فحوص Python المباشرة بأدوات المرشح لإثبات هذه السياسة. يستخدم Fast Checks لدى المتحكم أدوات `main`. يتولى المتحكم وحده تشغيل Unity EditMode على المرشح ويُنتظر نجاحه مع بقاء تغطية مسار الاختبارات القديم. أرفق نتائج الأوامر المحلية الفعلية في التسليم.
- وفق Architecture §10.1 غطِّ الإخفاقات الصامتة في قراءة السياسة والحل والعضوية. عند تغيير منطق اللعب تُغطّى الحالات الأساسية وحالات الحافة اللازمة. يتطلب تغيير المظهر أو الإحساس قبولًا مرئيًا بتجربة بشرية ولقطة أو فيديو. اختبار اللعب والقبول المرئي ودليل Android خارج نطاق صف أدوات التأسيس هذا.

The gate runs tools/ci from main; your tools/ci edits apply after merge. Do not write tests that assert your branch's own tools/ci changes (e.g. the run_all.py checks list).

## Limits

- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs` — 35 سطر تنفيذ متغيّر، وسقف أداة Editor هو 350 سطرًا.
- `Assets/_Sandspire/Editor/Generators/TestAssemblyReferenceAllowlist.cs.meta` — 5 أسطر تنفيذ متغيّرة.
- `tools/ci/check_asmdef_deps.py` — 30 سطر تنفيذ متغيّر.
- `tools/ci/test_asmdef_deps.py` — 60 سطر اختبار متغيّر.
- `docs/tasks/PR-006EAA.md` — 100 سطر للمواصفة قبل إدراج Evidence.
- حدود Architecture §1 للدالة 40 سطرًا و4 معاملات، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. لكل ملف C# نوع عام واحد على المستوى الأعلى وحتى 3 أنواع غير عامة. لكل صنف 12 حقلًا (20 لـDTO أو Record بلا منطق)، و10 دوال عامة و3 واجهات وحتى 5 تبعيات للمنشئ.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف، شاملًا الكود والاختبارات ومواصفة المهمة. إذا لم يتسع السقف فتوقف وأبلغ `needs slicing`.
- إذا لم تكفِ المكتبات المسموحة وواجهات Unity المدمجة و.NET BCL، فتوقف وأبلغ بسطر `NEEDS_LIBRARY: yes` ثم اذكر الحاجة غير الملبّاة في السطر التالي.
- سجّل في التسليم الملفات والأوامر ومخرجاتها الفعلية وعدد الاختبارات ونتائجها ومدتها وحجم الإضافات والحذف والمشاكل المتبقية. يدرج المتحكم Evidence بعد إعداد المواصفة ويتولى المراجعات وتسجيل SHAs المراجعة والموافقة والدمج.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

استعد فاحص Python واختباراته من أساس PR-006EAA وأزل مصدر السياسة المضاف ومرافقه معًا ضمن تراجع التنفيذ. أعد تشغيل فاحص التبعيات واختباراته و`python tools/ci/check_generated.py` و`python tools/ci/run_all.py` من جذر النسخة المستعادة. توقّع خروج 0 وعودة أحكام الفاحص السابقة وثبات المخرجات المولّدة.
