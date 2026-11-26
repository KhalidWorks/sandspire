# Sandspire

لعبة جوال أكشن (اندفاع وتقطيع) بشاشة عمودية ويد واحدة. Unity 6.6 (6000.6.10f1)، Android أولًا ثم iOS.

- **وثيقة التصميم المعتمدة:** [`docs/GDD-v2.0.md`](docs/GDD-v2.0.md) — المرجع لكل قرار. أي تغيير في قاعدة معتمدة يُوثَّق في `docs/ADR/`.
- **قواعد العمل للوكلاء:** [`AGENTS.md`](AGENTS.md) (ونفسها في `CLAUDE.md`).
- **الحالة:** نموذج Unity 0.2 (اندفاع، تقطيع، قياسات، 8 اختبارات EditMode). المرحلة التالية P0 → 0.3 (القسم 15.8).

## البناء محليًا (Windows)
`C:\Users\Ghala\mu-tools\build.ps1` يشغّل الاختبارات ثم البناء ثم اختبار المحاكي. البناء يحتاج متغيرات SANDSPIRE_SDK / SANDSPIRE_NDK / SANDSPIRE_JDK ولغة Java بالإنجليزي (انظر AGENTS.md).

## الأصول الكبيرة
النماذج والصور والصوت عبر Git LFS (`.gitattributes`). شغّل `git lfs install` قبل أول clone.

## التأسيس (PR-002)

`Assets/_Sandspire/Runtime` يقسّم كل ميزة إلى `Core` للمنطق والحالة، و`Unity` للمحوّلات، و`Tests` للفحوص. أدوات المحرر في `Editor`، ومصادر المحتوى في `Content/Data`، ونقطة الربط في `Runtime/Composition`. يعرّف [FoundationLayout.cs](Assets/_Sandspire/Editor/Generators/FoundationLayout.cs) الهيكل والوحدات الـ21 وفق Architecture §§2–4. تستعيد ملفات `.gitkeep` المجلدات الفارغة عند checkout، ويعيد التوليد إنشاء المفقود مع حفظ GUIDs.
في Unity `6000.6.10f1`، شغّل التوليد مرتين ثم الفحص في عملية مستقلة. يفحص الرسم ورفض دورة مصطنعة وثبات المسارات والبايتات وGUIDs. يشير رمز خروج غير صفري إلى إخفاق.
```text
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Editor.Generators.FoundationGenerator.Generate -logFile -
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Tests.Editor.FoundationChecks.Run -logFile -
python tools/ci/check_asmdef_deps.py
python tools/ci/run_all.py
```
