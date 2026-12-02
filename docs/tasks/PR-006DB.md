# PR-006DB — CI

<!-- Controller spec SHA-256: 530dbc38b8ec2da6241690e6ec162a8a67f57372d1fa6291a7ed5d5ac39d1b3f -->

مهمة تأسيس ضمن بوابة `phase.contracts`. الكاتب Sol 6.2. تقدير الخطة 145 سطر تنفيذ و70 سطر اختبار.

## Scope

- أكمل قاعدة Roslyn من PR-006DA لربط رموز الحزم غير المؤهلة عبر الاستيرادات والأسماء المستعارة وإنفاذ قيودها من نقطة دخول المحلل القائمة. المراجع هي GDD §§14.2 و14.4 و14.9 و14.10 و14.12 (ARCH-02 وARCH-08)، وArchitecture §§1 و3 و9 و10.1 و11. العقود السارية هي ADR-0005 في `docs/DEPENDENCIES.md` §§2–4 و6–7، وADR-0001 في `docs/CONTRACTS.md` §1 لحدود المحاكاة. يظل استثناء Localization في ADR-localization-dependencies محصورًا بحافة الحزم المقفلة ومرجع `Unity.ResourceManager` المصرح به. يبقى Addressables المباشر مؤجلًا إلى P3.
- طبّق استثناءَي نقل 0.2 المقيدين في صف الخطة؛ يزيلهما صف PR-008B عند النقل. خارج النطاق كود النموذج واللعب، إعدادات Unity والحزم والأقفال، سياسة التبعيات، baseline، المشغّل وقائمة فحوصه، وCI السحابي وملفات workflows.
- تستخدم الاختبارات مشروع .NET القائم. حصة حواف تجميعات اختبارات Unity الداخلية 0، ومخرجات التوليد المضافة والمعدلة والمحذوفة ومرافقات `.meta` لا تنطبق. توضع حواف الاختبارات الداخلية المباشرة وحصصها في `TestAssemblyReferenceAllowlist.cs`، بما فيها المكتشفة أثناء الإعداد أو التنفيذ. عند اكتشاف حافة، نسّق مع المتحكم لتسجيل تجميعة الاختبار والهدف والصف المستهلك وحصته وتخصيصها لصف لاحق يعتمد PR-006E بعد اعتماد ADR-test-assembly-references. يسجل الصف المستهلك مخرجاته ومرافقات `.meta`، ويحفظ GUIDs ويجدد البصمات في PR نفسه. تبقى المراجع الخارجية في `FoundationLayout.cs`.

## Dependencies

- PR-006DA

## Allowed paths
- `tools/analyzer/Program.cs`
- `tools/analyzer/PackageNamespaces.cs`
- `tools/analyzer/README.md`
- `tools/analyzer/tests/Program.cs`
- `tools/analyzer/tests/PackageNamespaceTests.cs`

## Allowed libraries
- NET — .NET 10 LTS + Microsoft.CodeAnalysis
- PY — Python 3.12

## Acceptance

- حافظ على مصفوفة القيود والملكية وتغطية الفروع الشرطية من PR-006DA. افحص مصادر C# في `Assets/` والحزم المضمّنة المملوكة للمشروع فقط. استخدم أقرب `asmdef` أو `asmref` ثم مالك Unity الافتراضي كما يعيده المحلل.
- اربط الاستخدام غير المؤهل بهدف الحزمة عبر الاستيراد العادي و`global using` و`using static` والأسماء المستعارة للأنواع والنطاقات، وفق النطاق الفعلي للتوجيه. افصل الاستيرادات العامة بين التجميعات وراعِ حجب الأسماء المحلية. حافظ على فحص الأسماء المؤهلة وحدود مقاطع الأسماء. وثّق في دليل المحلل آلية الربط، وحالات الغموض والأسماء غير المحلولة، وحدود تغطية الأنواع المستنتجة والأعضاء والفروع الشرطية بحسب التنفيذ، وكيفية التحقق محليًا بالأدوات المقفلة.
- قيّد كل استثناء بمسار المستودع الكامل من الجذر والمالك الفعلي والنوع والدالة ورمز الحزمة المحلول وهدف الاستيراد وموضع الاستخدام القائم في بنيته. ثبّت كل استعمال قائم على حدة بحيث يُرفض تكرار الاستعمال داخل الدالة نفسها. طابق الاستيرادات المصرح بها في نطاقها وأبلغ عن أي استعمال غير مصرّح به حتى مع وجود استيراد مطابق. تجنّب الإعفاء على مستوى الملف أو النطاق الاسمي.
  - `Assets/Editor/ProjectSetup.cs`، المالك الافتراضي `Editor`، `ProjectSetup.BuildAll`، وهدف الاستيراد `Unity.Cinemachine`. طابق مواضع `CinemachineBrain` و`CinemachineCamera` و`LensSettings.Default` و`LensSettings.OverrideModes.Orthographic` و`CinemachinePositionComposer` القائمة.
  - `Assets/Scripts/HeroController.cs`، المالك الافتراضي `Assembly-CSharp`. طابق استيرادَي `UnityEngine.InputSystem` و`UnityEngine.InputSystem.EnhancedTouch` والاسم المستعار `ETouch` بهدفه `UnityEngine.InputSystem.EnhancedTouch.Touch`. طابق `EnhancedTouchSupport.Enable()` في `HeroController.OnEnable`، و`ETouch.activeTouches` و`UnityEngine.InputSystem.TouchPhase.Ended` و`Mouse.current` و`Touchscreen.current` في `HeroController.ReadInput`.
- فعّل القاعدة في نقطة الدخول القائمة. اعرض تشخيصات القاعدة بترتيب حتمي حسب المسار النسبي والسطر ومفتاح ثابت لكسر التعادل، مع المالك والاسم المقيد وسبب الرفض. احسبها ضمن المخالفات خارج baseline، وأعد خروجًا غير صفري عند أي مخالفة مع استمرار الفحوص القائمة.

## Tests

- من جذر المستودع شغّل `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode` ثم `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore`. توقّع خروج 0 ونجاح العينات القائمة والجديدة. استخدم عينات .NET تشتغل دائمًا بلا تخطٍّ أو شروط بيئية.
- أثبت ربط الرموز غير المؤهلة عبر أشكال الاستيراد والأسماء المستعارة، والسماح للمالك المصرح ورفض المالك المخالف. غطِّ الحجب وغياب الاستيراد من النطاق الفعلي لمنع إسناد اسم محلي إلى حزمة. أثبت قبول الاستعمالين القديمين ضمن حدودهما ورفض نسخ الملف لمسار آخر ولو بقي اسمه، وتبديل المالك أو الدالة أو الرمز أو هدف الاستيراد، وإضافة استعمال جديد داخل الملف نفسه، بما فيه تكرار استعمال قائم داخل الدالة المصرح بها.
- اختبر نقطة دخول المحلل على عينات معزولة. توقّع خروج 0 للعينة المسموحة، وخروجًا غير صفري للعينة المخالفة حتى مع وجود baseline، وتشخيصًا بالموقع والمالك والاسم المقيد والسبب. بدّل ترتيب المدخلات وتحقّق من ثبات ترتيب التشخيص.
- شغّل `python tools/ci/run_all.py` وتوقّع `Analyzer: PASS` و`ALL: PASS` وخروج 0. التفعيل عبر استدعاء المحلل الموجود. عند تغيير قائمة فحوص المشغّل في صف مخوّل، حدّث الاختبارين التجميعيين وشغّلهما محليًا بالأمرين `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` وتوقّع خروج 0 لكليهما. اشتق أعداد الفحوص المتوقعة من قائمة الفحوص دون تثبيت الإجماليات.
- وفق Architecture §10.1 اختبر الإخفاقات الصامتة في الربط والملكية والإنفاذ. عند تغيير منطق اللعب، اختبر الحالات الأساسية وحالة حافة أو اثنتين. يتطلب أي تغيير في المظهر أو الإحساس قبولًا مرئيًا بالتجربة ولقطة أو فيديو للتغيير البصري. اختبار اللعب والقبول المرئي ودليل Android لا تنطبق على هذا الصف المخصص للمحلل المحلي.

## Limits

- `tools/analyzer/Program.cs` — 15 سطر تنفيذ متغيّر، وسقف الملف 350 سطرًا.
- `tools/analyzer/PackageNamespaces.cs` — 115 سطر تنفيذ متغيّر، وسقف الملف 350 سطرًا.
- `tools/analyzer/README.md` — 15 سطر توثيق متغيّر من حصة التنفيذ.
- `tools/analyzer/tests/Program.cs` — 5 أسطر اختبار متغيّرة، وسقف الملف 400 سطر.
- `tools/analyzer/tests/PackageNamespaceTests.cs` — 65 سطر اختبار متغيّر، وسقف الملف 400 سطر.
- `docs/tasks/PR-006DB.md` — 100 سطر للمواصفة قبل إدراج الدليل.
- حدود Architecture §1 للدالة 40 سطرًا و4 معاملات، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. لكل ملف نوع عام واحد على المستوى الأعلى وحتى 3 أنواع غير عامة. لكل صنف 12 حقلًا (20 لـDTO أو Record بلا منطق)، و10 دوال عامة و3 واجهات، وحتى 5 تبعيات للمنشئ.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف ويشمل الكود والاختبارات ومواصفة المهمة. عند تجاوز السقف توقف وأبلغ `needs slicing`.
- إذا لم تكفِ المكتبات المسموحة وواجهات Unity المدمجة و.NET BCL، فتوقف وأبلغ بسطر `NEEDS_LIBRARY: yes` ثم اذكر الحاجة غير الملبّاة في السطر التالي.
- سجّل في التسليم الملفات والأوامر ومخرجاتها الفعلية وعدد الاختبارات ونتائجها ومدتها وحجم الإضافات والحذف والمشاكل المتبقية. يدرج المتحكم Evidence بعد إعداد المواصفة ويتولى المراجعات وتسجيل SHAs المراجعة والدمج.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

استعد نسخ ملفات التنفيذ والاختبارات الخمسة من الحالة السابقة لـPR-006DB، بما فيها قاعدة PR-006DA واستدعاؤها من الاختبارات. أعد الاستعادة المقفلة وشغّل مشروع اختبارات المحلل ثم `python tools/ci/run_all.py` من جذر المستودع. توقّع خروج 0 ونجاح الفحوص السابقة.
