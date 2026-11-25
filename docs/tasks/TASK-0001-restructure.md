# TASK-0001: نقل نموذج 0.2 إلى الهيكل المستهدف
- الدور: Architect
- الفرع: agent/architect/task-0001
- المسموح تعديله: `Assets/_MirageShards/**`، `Assets/Scripts/**`، `Assets/Editor/**`
- بند GDD: 14.3، 14.4 · ARCHITECTURE: 2، 3، 4
- يعتمد على: —

## المطلوب
إنشاء مجلدات `Assets/_MirageShards/{Contracts,Core,Gameplay,Presentation,UI,Infrastructure,Composition,Content,Editor,Tests}` بملفات asmdef حسب جدول ARCHITECTURE 3، ونقل كود 0.2 إليها **بدون تغيير السلوك**: DashModel → Core/Movement، Metrics → Infrastructure/Analytics، Haptics → Presentation/Haptics، SwordTrail/HeroVisual/CameraTarget → Presentation، HudOverlay → UI (تشخيص)، HeroController/Target → Gameplay، ProjectSetup/BuildScript → Editor. README.md لكل وحدة بالأقسام الخمسة.

## معايير القبول
- [ ] الاختبارات الثمانية الحالية ناجحة بلا تعديل منطقها
- [ ] `python tools/ci/run_all.py` = PASS
- [ ] بناء Android ناجح، والـAPK يشتغل على المحاكي ولقطات emutest مرفقة
- [ ] لا ملفات متبقية في `Assets/Scripts/`

## خارج النطاق
أي تعديل على قيم اللعب أو سلوك الحركة.
