# PR-006DB — CI

<!-- Controller spec SHA-256: 6c6ddcd99fa07cb4723162f96ce6daa2c8eaf5997f0ab03bda14a0a9461ab2e6 -->

مهمة تأسيس ضمن بوابة `phase.contracts`. الكاتب Sol 6.2. تقدير الخطة 240 سطر تنفيذ و130 سطر اختبار.

## Scope

- أكمل قاعدة Roslyn من PR-006DA بربط مراجع رموز الحزم غير المؤهلة عبر الاستيرادات والأسماء المستعارة، وفعّلها في نقطة دخول المحلل القائمة. المرجع GDD §§14.1 و14.2 و14.4 و14.9 و14.10 و14.12 (ARCH-02 وARCH-08)، وArchitecture §§1 و3 و9 و10.1.
- العقود السارية هي ADR-0005 في `docs/DEPENDENCIES.md` §§2 و6–7، وADR-0001 في `docs/CONTRACTS.md` §1 لحدود المحاكاة، وADR-localization-dependencies لحافة Localization المقفلة وتأجيل استعمال Addressables المباشر إلى P3. حافظ على مصفوفة المالك والمرحلة وفحص الأسماء الصريحة وتغطية مصادر Assets والحزم المضمّنة المملوكة للمشروع. استخدم ملكية أقرب asmdef أو asmref ثم المالك الافتراضي القائم.
- طبّق استثناءَي 0.2 المقررين في صف الخطة. استثناء Cinemachine يخص `Assets/Editor/ProjectSetup.cs` بمالك المحلل `Editor` (تجميعة Unity الافتراضية للمحرر) و`ProjectSetup.BuildAll()`، مع هدف الاستيراد `Unity.Cinemachine` والأنواع والأعضاء المستعملة حاليًا. استثناء الإدخال يخص `Assets/Scripts/HeroController.cs` بمالك `Assembly-CSharp` و`HeroController.OnEnable()` و`HeroController.ReadInput()`، مع الاستيرادين `UnityEngine.InputSystem` و`UnityEngine.InputSystem.EnhancedTouch` والاسم المستعار `ETouch` بهدف `UnityEngine.InputSystem.EnhancedTouch.Touch` والاستعمالات القائمة في كل دالة.
- طابق المسار النسبي الكامل من جذر المستودع وهوية التجميعة والنوع والدالة والرمز وهدف الاستيراد وموضع الاستعمال البنيوي أو سياقه. احصر الإعفاء في الاستيرادات والاستعمالات القائمة، بما فيها استعمالات الأعضاء عبر أنواع مستنتجة، وقيّد التكرار حتى يفشل نسخ استعمال قائم في الدالة نفسها. يملك PR-008B إزالة الاستثناءين.
- وثّق نطاق الربط ومصادر المراجع وحدود الحل في المحلل المحلي، بما فيها التكوينات الشرطية التي يغطيها الربط والأسماء غير المحلولة أو الملتبسة وما يتطلب تحققًا في Unity. خارج النطاق مشغّل Python وقائمة فحوصه وملف baseline وسياسة الحزم وأقفالها وكود اللعبة وإعدادات Unity وCI السحابي وملفات workflows.
- تُنفذ العينات في مشروع اختبارات .NET القائم. حصة حواف تجميعات اختبارات Unity الداخلية 0، ولا مخرجات مولّدة أو مرافقات `.meta` لهذا الصف. توضع الحواف الداخلية المباشرة وحصصها في `TestAssemblyReferenceAllowlist.cs`، بما فيها الحواف المكتشفة أثناء الإعداد أو التنفيذ. عند اكتشاف حاجة، نسّق مع المتحكم قبل التنفيذ لتسجيل تجميعة الاختبار والهدف والصف المستهلك والحصة والمسارات واعتماد PR-006E. بعد اعتماد ADR-test-assembly-references يجدد الصف المستهلك المخرجات وبصماتها في PR نفسه مع حفظ GUIDs وتسجيل الإضافات والتعديلات والحذف ومرافقات `.meta`. تبقى المراجع الخارجية في `FoundationLayout.cs`.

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

| Criterion | Assertion | Evidence pointer | Impact |
| --- | --- | --- | --- |
| ربط رموز الحزم | `BindsRestrictedSymbols` يثبت تطبيق مصفوفة المالك والمرحلة على الأسماء غير المؤهلة والاستيراد العادي وglobal using وusing static والأسماء المستعارة مع قبول الرموز المحلية المتشابهة والمالك المصرح | `tools/analyzer/tests/PackageNamespaceTests.cs` | عقد حدود استخدام الحزم ADR-0005 |
| فحص المصدر والملكية | `PreservesPackageSourceCoverage` يثبت استمرار فحص الأسماء الصريحة وحدود مقاطع الاسم في Assets والحزم المضمّنة المملوكة واحترام asmdef وasmref والمالك الافتراضي | `tools/analyzer/tests/PackageNamespaceTests.cs` | عقد ملكية المصدر والتجميعات |
| استثناءا 0.2 | `AcceptsOnlyCurrentLegacyUses` يثبت قبول الاستعمالات الحالية في المواضع المحددة ورفض النسخ إلى مسار آخر وتغيير المالك أو النوع أو الدالة أو الرمز أو هدف الاستيراد وإضافة استعمال مختلف أو مكرر في الملف نفسه | `tools/analyzer/tests/PackageNamespaceTests.cs` | عقد الإعفاء المؤقت لمصدر بناء كاميرا Ascent ومصدر إدخال البطل |
| التفعيل المحلي | `PackageViolationsFailAnalyzer` يثبت أن المدخل القائم يخرج برمز غير صفري عند المخالفة حتى مع baseline للقياسات، ويطبع المسار النسبي ورقم السطر الفعلي والمالك والاسم المقيّد والسبب بترتيب حتمي حسب المسار ثم السطر ثم مفتاح ثابت | `tools/analyzer/tests/Program.cs` ومرحلة المحلل في Fast Checks | عقد التشخيص وحالة الخروج |
| حدود الربط | يصف README المراجع وتغطية الفروع والحالات الملتبسة أو غير المحلولة وطريقة التحقق منها | `tools/analyzer/README.md` | عقد تشغيل المحلل المحلي |

لا تغييرات على أصول Unity أو المشاهد أو صيغ الحفظ ضمن هذا الصف.

## Tests

- من جذر المستودع شغّل `dotnet restore tools/analyzer/tests/Analyzer.Tests.csproj --locked-mode` ثم `dotnet run --project tools/analyzer/tests/Analyzer.Tests.csproj --no-restore`. توقّع خروج 0 ونجاح الاختبارات القائمة والجديدة، بما فيها assertions المسماة في القبول. شغّل العينات دائمًا بلا تخطٍ أو شروط بيئية. اختبر ثبات التشخيص عند تبديل ترتيب المدخلات، واستخدم مشروعًا مؤقتًا لإثبات حالتي الخروج 0 وغير صفري من المدخل القائم.
- شغّل `dotnet restore tools/analyzer/Analyzer.csproj --locked-mode` ثم `dotnet run --project tools/analyzer/Analyzer.csproj --no-restore -- .`. توقّع `Analyzer: PASS (0 violations)` وخروج 0 على المستودع مع الاستعمالات الحالية.
- شغّل `python tools/ci/run_all.py` وتوقّع `ALL: PASS` وخروج 0. عند تغيير قائمة فحوص المشغّل في صف مخوّل، حدّث الاختبارين التجميعيين وشغّلهما محليًا عبر `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` وتوقّع خروج 0 من كليهما. اشتق الأعداد المتوقعة من قائمة الفحوص دون تثبيت إجمالي.
- وفق Architecture §10.1 اختبر الإخفاقات الصامتة في الربط والإنفاذ والملكية والإعفاءات. اقتصر على الحالات الأساسية وحالة حافة أو اثنتين عند تغيير منطق اللعب. يتطلب تغيير المظهر أو الإحساس قبولًا مرئيًا بتجربة بشرية ولقطة أو فيديو للتغيير البصري. اختبار اللعب والقبول المرئي ودليل Android لا تنطبق على هذا الصف لأن التغيير في أداة CI محلية.

## Limits

- `tools/analyzer/Program.cs` — 20 سطر تنفيذ متغيّر، وسقف الملف 350 سطرًا.
- `tools/analyzer/PackageNamespaces.cs` — 185 سطر تنفيذ متغيّر، وسقف الملف 350 سطرًا.
- `tools/analyzer/README.md` — 35 سطرًا متغيّرًا من تقدير التنفيذ.
- `tools/analyzer/tests/Program.cs` — 25 سطر اختبار متغيّر، وسقف الملف 400 سطر.
- `tools/analyzer/tests/PackageNamespaceTests.cs` — 105 أسطر اختبار متغيّرة، وسقف الملف 400 سطر.
- `docs/tasks/PR-006DB.md` — 100 سطر للمواصفة قبل إدراج Evidence.
- حدود Architecture §1 للدالة 40 سطرًا و4 معاملات، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. لكل ملف نوع عام واحد على المستوى الأعلى وحتى 3 أنواع غير عامة. لكل صنف 12 حقلًا (20 لـDTO أو Record بلا منطق)، و10 دوال عامة و3 واجهات، وحتى 5 تبعيات للمنشئ.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف، شاملًا الكود والاختبارات ومواصفة المهمة. إذا لم يتسع السقف فتوقف وأبلغ `needs slicing`.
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

استعد من أساس PR-006DA نسخ نقطة دخول المحلل وقاعدة الحزم وREADME واختبارات المحلل. أعد الاستعادة المقفلة وشغّل اختبارات المحلل و`python tools/ci/run_all.py` من جذر المستودع. توقّع خروج 0 من الاختبارات و`ALL: PASS` من المشغّل، مع بقاء قاعدة PR-006DA متاحة لاختباراتها المباشرة.
