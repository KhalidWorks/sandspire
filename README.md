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

يوزّع `Assets/_Sandspire/Runtime` الميزات إلى `Core` للمنطق والحالة، و`Unity` للمحوّلات، و`Tests` للفحوص. أدوات المحرر في `Editor`، ومصادر المحتوى في `Content/Data`، و`GameCompositionRoot` في `Runtime/Composition`.

عدّل [FoundationLayout.cs](Assets/_Sandspire/Editor/Generators/FoundationLayout.cs) لتغيير الهيكل أو تعريفات الوحدات الـ21 وفق Architecture §§2–4. تستعيد ملفات `.gitkeep` المجلدات الفارغة تلقائيًا عند checkout. يعيد أمر التوليد إنشاء أي مجلد محجوز مفقود ويحافظ على GUIDs الموجودة.

استخدم Unity `6000.6.10f1`. شغّل أمر التوليد مرتين ثم أمر الفحص في عملية Unity مستقلة. يفحص الأمر الرسم ودورة مصطنعة وثبات المسارات والبايتات وGUIDs عبر تشغيلين في مجلد مؤقت. يعطي أي إخفاق رمز خروج غير صفري.

```text
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Editor.Generators.FoundationGenerator.Generate -logFile -
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Tests.Editor.FoundationChecks.Run -logFile -
python tools/ci/check_asmdef_deps.py
python tools/ci/run_all.py
```
