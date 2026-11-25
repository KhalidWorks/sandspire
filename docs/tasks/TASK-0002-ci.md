# TASK-0002: الفحوص الآلية وGitHub Actions
- الدور: Tools
- الفرع: agent/tools/task-0002
- المسموح تعديله: `tools/**`، `.github/workflows/**`
- بند: ARCHITECTURE 1، 7
- يعتمد على: —

## المطلوب
إكمال `tools/ci` بـ `check_module_readme.py` و`check_magic_numbers.py` وفحص R8 (لا `UnityEngine.Random`/`Time.deltaTime` في Core)، و`run_tests.ps1` لتشغيل Unity batchmode وإخراج نتائج XML. وworkflow في GitHub Actions يشغّل `run_all.py` على كل PR (بدون Unity).

## معايير القبول
- [ ] كل فحص يفشل على مثال مخالف مقصود ويُنجح على المشروع الحالي
- [ ] الـworkflow يعمل على PR تجريبي
