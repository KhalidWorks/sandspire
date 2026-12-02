# PR-007CC — Unity

<!-- Controller spec SHA-256: 078d303826fd272adfed8f06c681611e238a1a387b8b94db5cacc24b79421cb5 -->

مهمة تأسيس ضمن بوابة `phase.contracts`. الكاتب Terra 6.2. تقدير الخطة 115 سطر تنفيذ و0 أسطر اختبار.

## Scope

- أكمل أمر البناء المحلي في PowerShell بأوضاع `Tests` و`Android` و`All`. أعد استخدام تشغيل EditMode والتحقق من Git من PR-007CB ونقطة دخول Ascent الموثوقة من PR-007CA.
- طبّق GDD §§14.1 و14.9 و14.12 (ARCH-08 وARCH-09) و15.4 و15.9، وArchitecture §§1 و3 و9 و10.1. تسري بيئة الاختبار المرجعية في `docs/CONTRACTS.md` §1 (ADR-0001)، وmin SDK وفق ADR-0002، وقفل الأدوات والحزم وفق ADR-0005 و`docs/DEPENDENCIES.md`. استخدم Unity 6000.6.10f1 بالمراجعة 40e81493c67d وUTF 1.8.0 المضمّن وفق قفل المشروع.
- خارج النطاق CI السحابي وملفات سير العمل وأدوات الفحص المحلي والحزم والأقفال وإعدادات Unity ونقاط الدخول والمشاهد والأصول ومنطق اللعب والاختبارات المتتبعة. لا مخرجات توليد متتبعة أو ملفات Unity `.meta` ضمن الصف.
- حصة مراجع الاختبارات الداخلية 0 سطر ولا حواف جديدة لازمة للاختبارات القائمة. توضع كل حافة داخلية مباشرة وحصتها، بما فيها المكتشفة أثناء الإعداد أو التنفيذ، في `TestAssemblyReferenceAllowlist.cs` مع تجميعة المصدر والهدف والصف المستهلك. تبقى المراجع الخارجية في `FoundationLayout.cs`. عند اكتشاف حافة لازمة، نسّق مع المتحكم قبل تعديل الحجز لتحديد الحصة والمسارات وتبعية PR-006E وإعادة التوليد مع حفظ GUIDs وتجديد البصمات وفق Architecture §3. تفعيل السياسة مشروط باعتماد ADR الخاص بها.

## Allowed paths
- `tools/build/build.ps1`

## Allowed libraries
- UE — UnityEngine
- UTF — Unity Test Framework

## Dependencies

- PR-007CB، ويشمل اعتمادها على PR-007CA لنقطة الدخول الموثوقة.

## Acceptance

- يشغّل `Tests` اختبارات EditMode القائمة ويتحقق من XML كما في PR-007CB. يشغّل `Android` مرحلة البناء وحدها. يشغّل `All` الاختبارات أولًا ولا يبدأ البناء إلا بعد نجاحها والتحقق من حالة Git. سجّل حالة كل مرحلة وسبب `NOT RUN` عند اختيار وضع يستثنيها أو عند تعذر الوصول إليها. يعيد الأمر رمزًا غير صفري عند إخفاق أي مرحلة مطلوبة.
- استخدم SDK وNDK وOpenJDK من AndroidPlayer في تثبيت Unity المقفل، عبر `SANDSPIRE_SDK` و`SANDSPIRE_NDK` و`SANDSPIRE_JDK`. اضبط `JAVA_TOOL_OPTIONS` و`SDKMANAGER_OPTS` على `-Duser.language=en -Duser.country=US -Duser.region=US`. مرّر SHA ومسار APK صريحًا إلى `BuildScript.BuildTrustedAndroid` عبر `SANDSPIRE_SHA` و`SANDSPIRE_APK`. ادعم المسارات ذات الفراغات واحفظ المخرجات خارج الملفات المتتبعة.
- اشترط SHA كاملًا صالحًا يطابق `HEAD` ونظافة الفهرس ونسخة العمل للملفات المتتبعة قبل كل مرحلة وبعدها، حتى عند فشل Unity. ارفض تغير الرأس أو الملفات المتتبعة وتعذر التحقق منهما، وإخفاق بدء Unity أو رمز خروجه غير الصفري. سجّل Unity وSHA وحالة المرحلة ورمز الخروج والسجل، ونتيجة الاختبارات وعددها ومدتها وXML حيث ينطبق.
- اشترط APK من المحاولة الحالية، قابلًا للقراءة بوصفه أرشيف APK، وحجمه أكبر من صفر، وفيه ختم `assets/sandspire-sha.txt` مطابق تمامًا لرأس Git بعد إزالة نهاية السطر مثل قارئ التشغيل. ارفض APK القديم أو الغائب أو التالف أو الخالي من ختم صالح أو المطابق لرأس آخر حتى مع رمز Unity صفر. سجّل المسار والحجم بالبايت ونتيجة مطابقة الختم قبل إعلان نجاح Android.

## Tests

- من جذر المستودع شغّل `python tools/ci/run_all.py` وتوقّع رمز 0 و`ALL: PASS`. إذا تغيرت قائمة فحوص المشغّل يلزم تحديث الاختبارين التجميعيين وتشغيل `python tools/ci/test_fast_checks.py` و`python tools/analyzer/tests/runner_test.py` محليًا بنجاح، مع اشتقاق أعداد الفحوص المتوقعة من القائمة. تغيير المشغّل خارج حجز هذا الصف.
- في PowerShell ومن نسخة نظيفة، حدّد `$unity` و`$project` و`$output` بمسارات فعلية تحتوي على فراغات، ثم نفّذ `$sha = git -C "$project" rev-parse HEAD`. اضبط `$mode` على `Tests` ثم `Android` ثم `All` في محاولات ذات مخرجات مستقلة، وشغّل لكل محاولة `& "$project/tools/build/build.ps1" -Mode $mode -UnityPath "$unity" -ProjectPath "$project" -OutputDir "$output" -Sha "$sha"`. توقّع رمز 0 في الحالات الثلاث، وEditMode ناجحًا فقط في `Tests`، وAPK جديدًا فقط في `Android`، ونجاح الاختبارات ثم البناء في `All`. طابق الحالات والسجلات وXML والأحجام والختم مع المخرجات الفعلية. افحص `git -C "$project" status --porcelain --untracked-files=no` و`git -C "$project" rev-parse HEAD` قبل التشغيل وبعده وتوقّع حالة فارغة ورأسًا مطابقًا.
- وفق Architecture §10.1، تحقّق من نتائج حالات `DashModelTests` الأساسية وحالات الحافة القائمة و`BuildShaTests` في XML. شغّل PlayMode القائمة حيث تنطبق باستخدام `& "$unity" -batchmode -projectPath "$project" -runTests -testPlatform PlayMode -testResults "<xml>" -logFile "<log>"` بمخرجات جديدة، وتوقّع رمز 0 ونتائج ناجحة للحالات المنفذة. وثّق سبب عدم انطباقها إن غابت حالات مناسبة. استخرج الأعداد والمدد الفعلية من XML. استخدم المعاينة على Android لقبول المظهر والإحساس.
- أعد أوامر الأوضاع بتجارب محلية مضبوطة في نسخة قابلة للتخلص منها لكشف الإخفاقات الصامتة. في `All` أحدث خروج Unity غير صفريًا أو اجعل XML غائبًا أو تالفًا أو فارغًا أو فاشلًا مع آثار نجاح سابقة، وتوقّع رمزًا غير صفري وAndroid بحالة `NOT RUN` مع سببها ودون استدعاء البناء. في `Android` أعد التشغيل مع خروج Unity غير صفري ومع خروج صفر مصحوب بكل من APK قديم أو غائب أو فارغ أو تالف أو بختم غائب أو مخالف. توقّع الرفض مع تشخيص السبب. جرّب SHA غائبًا وتالفًا ومختلفًا، وفهرسًا أو نسخة عمل متسخة، وتغير الرأس أو ملف متتبع أثناء الاختبارات أو البناء. توقّع رفضًا قبل بدء المرحلة أو بعد انتهائها وفق موضع التغير، حتى لو نجح Unity.
- افحص APK الناجح بأدوات Android المضمّنة وقارئ ZIP. توقّع IL2CPP وARM64 فقط وmin SDK 26 وtarget SDK 36 وPortrait، وتحقق من Vulkan مع GLES3 احتياطيًا في إعدادات البناء. ثبّت الملف الفعلي عبر `adb install -r "<apk>"` وتوقّع `Success`. شغّل نشاط التطبيق عبر `adb shell am start -W -n "<package>/<activity>"` بالمعرّفات الفعلية من APK وتوقّع بدء Ascent بنجاح. التقط سجل الجلسة الجديدة عبر `adb logcat -d` وطابق سطر `SANDSPIRE BUILD_SHA <sha>` مع ختم APK ورأس Git وملخص الأمر.
- جرّب على Android السحب والتصويب والاندفاع والاصطدام واستعادة التحكم في Ascent. وثّق قبول الحركة والإحساس والمظهر مقارنة بالنسخة المرجعية، مع لقطة أو فيديو من APK الموثّق وملخص للمشاهدات وبيانات الجهاز. المحاكي للفحص الوظيفي وفق AGENTS.md.

## Limits

- `tools/build/build.ps1` — 115 سطر تنفيذ متغيّر، و0 أسطر اختبارات جديدة.
- `docs/tasks/PR-007CC.md` — 100 سطر متغيّر للمواصفة ودليلها.
- وفق Architecture §1، الحد الصارم للدالة 40 سطرًا، و4 معاملات للدوال المساعدة، وعمق التداخل 3، والتعقيد الدوري 10 والمعرفي 15. حدود ملفات C# وأصول Unity غير منطبقة على التنفيذ المحصور في PowerShell.
- سقف PR هو 800 سطر متغيّر بمجموع الإضافات والحذف للكود والاختبارات ومواصفة المهمة. إذا لم يتسع السقف فتوقف وأبلغ `needs slicing`.
- إذا لم تكفِ المكتبات المسموحة وواجهات Unity المدمجة و.NET BCL، فتوقف وأبلغ بسطر `NEEDS_LIBRARY: yes` ثم اذكر الحاجة غير الملبّاة في السطر التالي.
- سلّم قائمة الملفات وحجم الإضافات والحذف والأوامر ومخرجاتها الفعلية وعدد الاختبارات ونتائجها ومدتها والمشاكل المتبقية وأدلة APK وAndroid والقبول المرئي. يدرج المتحكم Evidence ويتولى المراجعات وSHAs المراجعة والدمج.

## Evidence

- List the changed files.
- Include the commands run and their actual output.
- Report test counts, results, and duration.
- Report change sizes, including added and deleted lines.
- List remaining issues.
- Include Android build and device smoke evidence.

The autopilot runs Sonnet and Codex reviews, records reviewed SHAs, and merges after the gate and both reviews pass. The writer does not perform these steps.

## Rollback

استعد سكربت البناء من الحالة السابقة لـPR-007CC. أزل مخرجات المحاولات التي أنشأها الأمر عند الحاجة. شغّل `python tools/ci/run_all.py` وتوقّع `ALL: PASS`، ثم أعد أمر `Tests` على الرأس المستعاد وتحقّق من نجاح EditMode وXML وثبات الملفات المتتبعة. في نسخة منفصلة، تحقّق من نقطة دخول Android الموثوقة مباشرة باستخدام SHA الرأس المستعاد ومخرج جديد، وتوقّع APK بختم مطابق.
