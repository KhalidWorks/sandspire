# TASK-0004: فصل PlayerMotor والتصادم
- الدور: Gameplay
- الفرع: agent/gameplay/task-0004
- المسموح تعديله: `Core/Movement/**`، `Gameplay/Player/**`، `Tests/**`
- بند GDD: 14.5 (PlayerMotor + DashModel)
- يعتمد على: TASK-0001، TASK-0003

## المطلوب
استخراج الحركة والجاذبية والهبوط والجدران والتصادم على المسار من HeroController إلى `Core/Movement/PlayerMotor.cs` و`SweptCollision.cs` (C# نقي)، وHeroController يصبح مدخلات + ربط فقط.

## معايير القبول
- [ ] ≥ 30 اختبار EditMode للحركة (الزوايا، جداران، منصة ضيقة، عدو خلف جدار، سرعات سقوط مختلفة)
- [ ] نفس الإحساس في 0.2 (فيديو مقارنة على المحاكي)
