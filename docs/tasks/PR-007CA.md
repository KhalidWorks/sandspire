# PR-007CA — Unity

<!-- Controller spec SHA-256: 109e6ac356c5c3dee741c8201818e69357ca4be694c4606aa20096b506947ee3 -->

مهمة تأسيس ضمن بوابة `phase.contracts`. الكاتب Terra 6.2. تقدير الخطة 105 أسطر تنفيذ و0 أسطر اختبار.

## Scope

- صف الخطة: أضف نقطة دخول Android موثوق فوق BuildScript تستخدم مشهد Ascent الملتزم وتتطلب SHA صالحًا ومسار APK وتحافظ على الدخول القديم. أعد استخدام ختم APK ونظّف الملفات المؤقتة المملوكة للتشغيل. احفظ ProjectSettings كما يسلسلها Unity المقفل وتحقق من IL2CPP وARM64 فقط وmin SDK 26 وtarget SDK 36 وPortrait وVulkan مع GLES3. أثبت نجاح البناء المباشر من نسخة نظيفة وثبات الملفات المتتبعة ورفض SHA الغائب أو غير الصالح وتنظيف الختم عند الفشل. بعد PR-006C
- طبّق GDD §§14.1 و14.9 و14.12 (ARCH-09) و15.9، وArchitecture §§1 و3 و6 و9 و10.1. تسري بيئة البناء المثبتة في `docs/CONTRACTS.md` §1 (ADR-0001)، وقرار min SDK في ADR-0002، وقفل الأدوات والحزم في ADR-0005. اتبع `docs/LESSONS.md`، خصوصًا تسلسل PlayerSettings وحدود Android.
- يقتصر التنفيذ على أداة البناء وإعدادات اللاعب. خارج النطاق سكربت `build.ps1` وأوضاعه اللاحقة، وملفات CI والسير السحابي، والحزم والأقفال، والمشاهد والأصول، وتغيير عقود المحاكاة أو اللعب، والمخرجات المولّدة المتتبعة.
- حصة مراجع تجميعات الاختبار الداخلية 0 هنا. توضع كل حافة داخلية مباشرة وحصتها، بما فيها المكتشفة أثناء الإعداد أو التنفيذ، في `TestAssemblyReferenceAllowlist.cs`. إذا ظهرت حافة مطلوبة فأبلغ المتحكم قبل التنفيذ لتنسيق الحصة والمسارات وتبعية PR-006E وفق Architecture §3. تبقى المراجع الخارجية في `FoundationLayout.cs`.

## Allowed paths
- `Assets/Editor/BuildScript.cs`
- `ProjectSettings/ProjectSettings.asset`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Dependencies

- PR-006C

## Acceptance

- أضف نقطة دخول batch عامة في `BuildScript` تبني APK من `Assets/Scenes/Ascent.unity` الموجود في Git مباشرة، دون استدعاء تهيئة المشهد أو توليده. حافظ على سلوك `BuildScript.SetupAndBuild` ومدخل القائمة `BuildScript.BuildAndroid`، بما في ذلك مدخلاتهما الاختيارية ومسار الإخراج الافتراضي القائم.
- تتطلب نقطة الدخول الجديدة `SANDSPIRE_SHA` وفق `BuildSha.IsValid` (40 محرفًا سداسيًا عشريًا صغيرًا)، و`SANDSPIRE_APK` بمسار إخراج APK صريح قابل للاستخدام، بما فيه المسارات ذات الفراغات. ارفض المدخلات الغائبة أو غير الصالحة قبل إنشاء الختم أو بدء البناء، مع تشخيص يحدد المدخل ورمز خروج غير صفري. يرجع البناء الناجح 0 بعد اكتمال التنظيف، ويفشل التشغيل عند إخفاق البناء أو التنظيف.
- أعد استخدام ختم `Assets/StreamingAssets/sandspire-sha.txt` وأثبت وجود SHA المطلوب داخل APK. نظّف الختم وملف `.meta` الخاص به في النجاح والفشل، وأزل المجلد وملف `.meta` الخاص به فقط إذا أنشأهما التشغيل وكان المجلد فارغًا. احفظ الآثار والمجلدات والملفات الوصفية الموجودة مسبقًا وارفض تعارض الختم أو ملفه الوصفي.
- احفظ `ProjectSettings.asset` كما يسلسله Unity 6000.6.10f1 (40e81493c67d). تحقّق من الإعدادات الفعلية للبناء: IL2CPP، ARM64 فقط، min SDK 26، target SDK 36، Portrait، وقائمة Android صريحة تبدأ بـVulkan يليها OpenGLES3. أثبت بناء APK مباشرًا من نسخة نظيفة وثبات جميع الملفات المتتبعة بعد التشغيل.

## Tests

- شغّل `python tools/ci/run_all.py` محليًا من جذر المستودع. توقّع رمز خروج 0 و`ALL: PASS`. عند تغيير قائمة فحوص المشغّل يلزم تحديث الاختبارين التجميعيين وتشغيل `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` محليًا بنجاح واشتقاق الأعداد من قائمة الفحوص. تغييرات المشغّل خارج نطاق هذا الصف.
- على جهاز البناء استخدم Unity المقفل وأدوات AndroidPlayer المرفقة حسب AGENTS.md. من نسخة نظيفة افحص `git status --porcelain --untracked-files=no` قبل كل تشغيل وبعده. توقّع خرجًا فارغًا في الحالتين. اضبط `SANDSPIRE_SHA` على ناتج `git rev-parse HEAD` وحدد `SANDSPIRE_APK` إلى ملف جديد خارج نسخة العمل. شغّل `"<Unity>" -batchmode -projectPath "<project>" -buildTarget Android -executeMethod "BuildScript.<trusted-entry>" -logFile "<log>"` بالاسم الفعلي للمدخل الجديد. توقّع رمز 0 وAPK جديدًا وسجل بناء ناجحًا.
- افحص الإعدادات الفعلية من Unity وسجل البناء مقابل القيم في Acceptance. افحص محتويات APK باستخدام أدوات Android المرفقة أو قارئ ZIP من المكتبة القياسية. توقّع ختمًا يساوي SHA التشغيل ومكتبات IL2CPP لـ`arm64-v8a` فقط. أثبت min/target SDK وPortrait في بيان APK. أثبت غياب الختم المؤقت ومرافقاته المملوكة للتشغيل في نسخة العمل.
- أعد أمر Unity نفسه مع مخرجات جديدة لكل محاولة، مرة بلا SHA ومرة بقيمة غير صالحة، ثم مع SHA صالح ومسار APK غائب أو غير صالح. توقّع تشخيصًا محددًا ورمز خروج غير صفري قبل البناء، دون APK أو ختم جديد. مع مدخلات صالحة، أحدث إخفاقًا قابلًا للإعادة بعد إنشاء الختم (مثل مسار يكون أحد مجلداته الأب ملفًا عاديًا إذا وصل التنفيذ إليه بعد الختم). أثبت من السجل أن الإخفاق حصل بعد إنشاء الختم، وأن الخروج غير صفري وحالة الختم ومرافقاته عادت لما قبل المحاولة. جرّب أيضًا تعارض ختم موجود في نسخة قابلة للتخلص منها وتوقّع رفضه مع بقاء محتواه ومرافقاته.
- تحقق من بقاء المدخل القديم ومسار القائمة على نسخة منفصلة لأن التهيئة القديمة تعيد توليد المشهد. ثبّت APK الناجح وشغّله على Android. وثّق إقلاع Ascent بوضع Portrait ولقطة أو فيديو. وفق Architecture §10.1، غطِّ الإخفاقات الصامتة بفحوص البناء أعلاه والحالات الأساسية للعب بتجربة إقلاع المشهد وحركة اللاعب واندفاعه. اعرض المظهر والإحساس للقبول بتجربة مرئية، مع لقطة أو فيديو لأي تغير ظاهر.

## Limits

- `Assets/Editor/BuildScript.cs` — 85 سطر تنفيذ متغيّر، وحد الملف 350 سطرًا لأداة Editor.
- `ProjectSettings/ProjectSettings.asset` — 20 سطر تنفيذ متغيّر بتسلسل Unity.
- `docs/tasks/PR-007CA.md` — 100 سطر متغيّر لمواصفة المهمة ودليلها.
- حصة الاختبارات الجديدة 0 سطر. حد الدالة 40 سطرًا و4 معاملات، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. طبّق بقية حدود Architecture §1، ومنها نوع عام علوي واحد وحتى 3 أنواع غير عامة لكل ملف، و12 حقلًا لكل صنف و10 دوال عامة و5 تبعيات لمنشئ و3 واجهات منفذة.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف، شاملًا الكود والاختبارات ومواصفة المهمة. إذا لم يتسع السقف فتوقف وأبلغ `needs slicing`.
- إذا لم تكفِ المكتبات المسموحة وواجهات Unity المدمجة و.NET BCL، فتوقف وأبلغ بسطر `NEEDS_LIBRARY: yes` ثم اذكر الحاجة غير الملبّاة في السطر التالي.
- سلّم قائمة الملفات والأوامر ومخرجاتها الفعلية، وعدد الفحوص ونتائجها ومدتها، وحجم الإضافات والحذف، ودليل بناء Android وتثبيته وتشغيله، والمشاكل المتبقية. يدرج المتحكم Evidence بعد إعداد المواصفة ويتولى المراجعات وSHAs المراجعة والدمج.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.
- Include Android build and device smoke evidence.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

استعد `Assets/Editor/BuildScript.cs` و`ProjectSettings/ProjectSettings.asset` من نسخة ما قبل PR-007CA معًا. أزل آثار محاولة البناء المؤقتة المملوكة لها إن بقيت. شغّل `python tools/ci/run_all.py` وتوقّع `ALL: PASS`. تحقّق من بناء APK عبر المدخل القديم في نسخة منفصلة وشغّله على Android.
