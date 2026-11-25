# TASK-0003: نقل أرقام الحركة إلى ملف بيانات
- الدور: Content
- الفرع: agent/content/task-0003
- المسموح تعديله: `Assets/_MirageShards/Content/**`، `Assets/_MirageShards/Editor/Importers/**`
- بند GDD: 4.1 · ARCHITECTURE: R6
- يعتمد على: TASK-0001

## المطلوب
`Content/Data/balance/combat.json` بكل قيم GDD 4.1 (سرعة 26، مدى 1.5–6.5، شحنات 2، تجدد 1.2، جاذبية 30، hit-stop 60/100…)، ومستورد يحولها إلى ScriptableObject يقرؤه Core عبر عقد في Contracts.

## معايير القبول
- [ ] لا أرقام توازن مكتوبة في DashModel
- [ ] تغيير رقم في JSON يغيّر السلوك بعد الاستيراد (اختبار EditMode)
