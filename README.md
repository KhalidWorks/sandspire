# Sandspire

لعبة جوال أكشن (اندفاع وتقطيع) بشاشة عمودية ويد واحدة. Unity 6.6 (6000.6.10f1)، Android أولًا ثم iOS.

- **وثيقة التصميم المعتمدة:** [`docs/GDD-v2.0.md`](docs/GDD-v2.0.md) — المرجع لكل قرار. أي تغيير في قاعدة معتمدة يُوثَّق في `docs/ADR/`.
- **قواعد العمل للوكلاء:** [`AGENTS.md`](AGENTS.md) (ونفسها في `CLAUDE.md`).
- **الحالة:** نموذج Unity 0.2 (اندفاع، تقطيع، قياسات، 8 اختبارات EditMode). المرحلة التالية P0 → 0.3 (القسم 15.8).

## البناء محليًا (Windows)
`C:\Users\Ghala\mu-tools\build.ps1` يشغّل الاختبارات ثم البناء ثم اختبار المحاكي. البناء يحتاج متغيرات SANDSPIRE_SDK / SANDSPIRE_NDK / SANDSPIRE_JDK ولغة Java بالإنجليزي (انظر AGENTS.md).

## الأصول الكبيرة
النماذج والصور والصوت عبر Git LFS (`.gitattributes`). شغّل `git lfs install` قبل أول clone.
