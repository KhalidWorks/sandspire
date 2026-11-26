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

يحتوي `Assets/_Sandspire/Runtime` على Foundation وContracts وميزات اللعبة. لكل ميزة
`Core` للمنطق وملكية الحالة، و`Unity` للمحوّلات التابعة لـ`Sandspire.Gameplay.Unity`،
و`Tests` لفحوص المنطق التابعة لـ`Sandspire.Tests.Core`. توجد أدوات المحرر في
`Editor` وفحوصه في `Tests/Editor`، ومصادر المحتوى في `Content/Data` والمخرجات في
`Generated`. نقطة الربط اليدوي `GameCompositionRoot` في `Runtime/Composition`.

مصدر تعريفات الوحدات الـ21 ومساراتها هو
[FoundationLayout.cs](Assets/_Sandspire/Editor/Generators/FoundationLayout.cs)، وفق
Architecture §§2–4. عدّل المصدر ثم أعد التوليد. تُحفظ ملفات `.meta` وتبقى GUIDs
الموجودة كما هي. تستعيد الخطوة التالية المجلدات الفارغة من ملفاتها الوصفية بعد
checkout وقبل فتح Unity لأول مرة. شغّلها من جذر المستودع في PowerShell.

```powershell
Get-ChildItem Assets/_Sandspire -Recurse -Filter *.meta -File |
    Where-Object { Select-String -LiteralPath $_.FullName -Pattern '^folderAsset: yes$' -Quiet } |
    ForEach-Object { New-Item -ItemType Directory -Force -Path ($_.FullName -replace '\.meta$', '') | Out-Null }
```

استخدم Unity `6000.6.10f1`. شغّل أمر التوليد مرتين ثم أمر الفحص في عملية Unity
مستقلة. يفحص الأمر رسم التبعيات وحالة دورة مصطنعة، ويقارن مسارات التوليد وبايتاته
ومعرّفاته عبر تشغيلين في مجلد مؤقت. أي إخفاق يعطي رمز خروج غير صفري.

```text
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Editor.Generators.FoundationGenerator.Generate -logFile -
"<Unity executable>" -batchmode -quit -projectPath "<repo>" -executeMethod Sandspire.Tests.Editor.FoundationChecks.Run -logFile -
python tools/ci/check_asmdef_deps.py
python tools/ci/run_all.py
```
