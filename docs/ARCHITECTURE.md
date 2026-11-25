# بنية المشروع لوكلاء الذكاء الاصطناعي — شظايا السراب

كل من يعمل على هذا المشروع وكيل ذكاء اصطناعي (Claude Code، Codex، وغيرهما)، وخالد هو المالك والمراجع النهائي وليس مبرمجًا. لذلك البنية مصممة بحيث:

1. **يفهم الوكيل أي جزء من ملفاته وحدها**، بدون أن يقرأ المشروع كله.
2. **لا يتصادم وكيلان**: لكل مجلد مالك واحد، وحدود واضحة.
3. **الآلة تفرض القواعد** لا الذاكرة: سكربتات فحص تمنع الدمج عند المخالفة.
4. **كل شيء نصي وقابل للمقارنة (diff)**: المحتوى في ملفات JSON لا في واجهة محرر Unity.
5. **كل مهمة لها ملف** بمعايير قبول قابلة للتحقق، وتقرير تسليم بصيغة ثابتة.

المرجع التصميمي: `docs/GDD-v2.0.md`. هذا الملف يحدد **كيف** نبني، والوثيقة تحدد **ماذا** نبني.

---

## 1. القواعد الذهبية للوكلاء

| # | القاعدة | كيف تُفرض |
|---|---|---|
| R1 | ملف C# ≤ 600 سطر (المفضّل 150–350) | `tools/ci/check_line_limit.py` |
| R2 | كل وحدة (Module) = مجلد = ملف `.asmdef` واحد = دور مالك واحد | `tools/ci/check_asmdef_deps.py` |
| R3 | التبعيات تتبع جدول القسم 3 فقط؛ لا تبعيات دائرية | `check_asmdef_deps.py` |
| R4 | كل مجلد وحدة فيه `README.md` (الغرض، الواجهة العامة، التبعيات، المالك، الاختبارات) | `tools/ci/check_module_readme.py` |
| R5 | العقود (`Contracts/`) لا تتغير إلا بـ ADR في `docs/ADR/` | مراجعة + `CODEOWNERS` |
| R6 | المحتوى (أبراج، غرف، أعداء، مهارات، اقتصاد) في `Content/Data/*.json`؛ لا قيم توازن مكتوبة داخل الكود | `tools/ci/check_magic_numbers.py` على `Core/` |
| R7 | المعرّفات ثابتة وفريدة (T01، E01، L01، ARM00، C01، A01…) | `tools/ci/check_content_ids.py` |
| R8 | لا `UnityEngine.Random` ولا `Time.deltaTime` داخل `Core/`؛ المحاكاة تأخذ الزمن والبذرة كمدخلات | فحص نصي في CI |
| R9 | `Core/` C# نقي بلا `UnityEngine` (عدا أنواع رياضية مسموحة عبر `Contracts/Math`) | `check_asmdef_deps.py` (noEngineReferences) |
| R10 | PR واحد = مهمة واحدة = وحدة واحدة (إلا إذا نصّت المهمة على غير ذلك) | قالب PR + مراجعة |
| R11 | لا PASS بدون تشغيل الاختبارات فعليًا وإرفاق الناتج | تقرير التسليم |
| R12 | الوكيل لا يعدّل ملفات خارج نطاق مهمته، ولو رأى خطأ يفتح مهمة جديدة | مراجعة |

---

## 2. خريطة المستودع

```
/
├─ AGENTS.md / CLAUDE.md        ← نقطة الدخول لأي وكيل (اقرأها أولًا)
├─ docs/
│  ├─ GDD-v2.0.md               ← ماذا نبني
│  ├─ ARCHITECTURE.md           ← هذا الملف: كيف نبني
│  ├─ ADR/                      ← قرارات تغيّر قاعدة معتمدة
│  ├─ tasks/                    ← مهمة لكل ملف: TASK-0001-*.md
│  ├─ reports/                  ← تقارير التسليم والقياسات لكل APK
│  └─ contracts/                ← شرح العقود وأمثلة الأحداث
├─ tools/
│  ├─ ci/                       ← سكربتات الفحص (Python) تعمل محليًا وفي GitHub Actions
│  └─ build/                    ← build.ps1، emutest.ps1، webp2png.mjs
├─ Assets/_MirageShards/        ← كل كود اللعبة وأصولها (القسم 3)
├─ Packages/ ProjectSettings/   ← Unity
└─ .github/                     ← قوالب PR والمهام وسير العمل
```

---

## 3. الوحدات والملكية والتبعيات

| الوحدة (asmdef) | المجلد | المالك (دور الوكيل) | يعتمد على | Unity؟ |
|---|---|---|---|---|
| `Mirage.Contracts` | `Contracts/` | Architect | — | لا |
| `Mirage.Core` | `Core/` | Gameplay (الحركة والقتال)، Systems (الاقتصاد والتوليد) | Contracts | لا |
| `Mirage.Content` | `Content/` | Content | Contracts | نعم (Importers فقط في Editor) |
| `Mirage.Gameplay` | `Gameplay/` | Gameplay، EnemyAI | Core، Contracts، Content | نعم |
| `Mirage.Presentation` | `Presentation/` | Art Pipeline / VFX | Contracts | نعم |
| `Mirage.UI` | `UI/` | UI/Localization | Contracts | نعم |
| `Mirage.Infrastructure` | `Infrastructure/` | Infrastructure | Core، Contracts | نعم |
| `Mirage.Composition` | `Composition/` | Architect | الجميع | نعم |
| `Mirage.Editor` | `Editor/` | Tools | الجميع (Editor فقط) | نعم |
| `Mirage.Tests.*` | `Tests/` | QA + مالك الوحدة | الوحدة المختبرة | حسب النوع |

**التواصل بين الوحدات يكون بالأحداث والعقود فقط.** مثال: `CombatResolver` (Core) يصدر `EnemyDefeated`، و`Presentation` يستمع ويعرض التحطم، و`Economy` يسجل الاستحقاق. لا وحدة تستدعي تنفيذ وحدة أخرى مباشرة إلا عبر واجهة في `Contracts/`.

مجلد واحد = مالك واحد في أي وقت. إذا احتاجت مهمة تعديل وحدتين، تُقسم إلى مهمتين أو يُذكر ذلك صراحة في ملف المهمة.

---

## 4. خطة الملفات (الإطلاق الأول للبرج الأول: P0–P2)

القائمة التالية هي الملفات المخطط لها حتى Gate 2. كل ملف له مسؤولية واحدة. الأرقام تقدير أولي للأسطر.

### Contracts/ (Architect)
| الملف | المسؤولية | ~أسطر |
|---|---|---|
| `Ids/ContentId.cs` | نوع معرّف ثابت (T01، E01…) مع التحقق | 80 |
| `Math/Vec2.cs` | متجه رياضي بلا Unity لاستخدام Core | 120 |
| `Events/CombatEvents.cs` | DashStarted، SwordHit، EnemyDefeated، PlayerDamaged… | 150 |
| `Events/RunEvents.cs` | RoomStarted، RoomCompleted، RunFailed، SkillOffered… | 120 |
| `Events/IEventBus.cs` | ناقل أحداث بسيط ومتزامن | 60 |
| `Services/ISaveService.cs`، `IAnalyticsService.cs`، `IAdService.cs`، `IHapticsService.cs`، `IAudioService.cs` | واجهات الخدمات | 30–60 لكل |
| `Data/*.cs` | أشكال بيانات المحتوى (TowerDef، RoomTemplateDef، EnemyDef، SkillDef…) | 60–150 لكل |

### Core/ (C# نقي)
| الملف | المسؤولية | ~أسطر |
|---|---|---|
| `Simulation/FixedStepClock.cs` | مراكم 120Hz، سقف 6 خطوات، تسجيل overrun | 120 |
| `Simulation/DeterministicRng.cs` | مولّد عشوائي ببذرة وتيارات منفصلة | 120 |
| `Movement/DashModel.cs` | السحبة، المدى، الشحنات، التجدد (موجود في 0.2، يُنقل) | 250 |
| `Movement/PlayerMotor.cs` | الموضع، الجاذبية، الهبوط، الجدران | 350 |
| `Movement/SweptCollision.cs` | التصادم على المسار | 250 |
| `Combat/CombatResolver.cs` | تنسيق دورة الضربة | 300 |
| `Combat/DamageCalculator.cs` | المعادلة والسقوف (GDD 8.5) | 200 |
| `Combat/HitRegistry.cs` | إصابة واحدة لكل (dash_id, enemy_id) | 100 |
| `Combat/ComboTracker.cs` | السلاسل والمضاعف | 150 |
| `Combat/StatusEffects.cs` | الحرق، البرودة، الكهرباء، التجمد | 300 |
| `Skills/SkillCatalog.cs`، `SkillDraft.cs`، `SkillEffects.cs`، `Synergies.cs` | المهارات والسحب والتركيبات | 200–400 لكل |
| `Run/RunState.cs`، `RunFlow.cs` | حالة الجولة وانتقالاتها | 250–350 |
| `Generation/RoomGenerator.cs`، `RoomValidator.cs` | التوليد والتحقق | 350–500 |
| `Economy/RewardLedger.cs`، `RewardCalculator.cs`، `Wallet.cs` | المكافآت والمعاملات | 150–300 |

### Gameplay/ (ربط بـUnity)
`Player/HeroController.cs` (مدخلات + تشغيل Core)، `Player/TouchInput.cs`، `Enemies/EnemyAgent.cs`، `Enemies/Behaviors/*.cs` (مكوّن لكل سلوك: Telegraph، Projectile، Shield، Summon…)، `Bosses/BossStateMachine.cs`، `Rooms/RoomBuilder.cs`، `RunFlow/RunDirector.cs`.

### Presentation/
`Characters/HeroVisual.cs`، `Animation/AnimatorBridge.cs`، `Camera/CameraRig.cs`، `VFX/ShatterPool.cs`، `VFX/SwordTrail.cs`، `Audio/AudioService.cs`، `Haptics/HapticsService.cs`.

### UI/
`Screens/*` (MainMenu، TowerSelect، SkillPick، Branch، Result، Settings، Armory، Shop) كل شاشة = `UXML + USS + Controller.cs`، و`HUD/HudView.cs`، و`Localization/Strings.ar.json` و`Strings.en.json`.

### Infrastructure/
`Save/SaveService.cs`، `Save/Migrations/*.cs`، `Analytics/LocalAnalytics.cs`، `Ads/AdService.cs` (P7)، `Purchases/IapService.cs` (P7)، `Bootstrap/Bootstrap.cs`.

### Content/
```
Content/Data/
  towers/T01.json …            ← تعريف البرج
  rooms/T01/T01-R01-01.json …  ← قالب غرفة (هندسة نصية + أعداء + أخطار + هدف)
  enemies/E01.json …
  bosses/M01.json، B01.json …
  skills/L01.json …، synergies/SYN01.json …
  economy/rewards.json، upgrades.json، weapons.json، equipment.json
  balance/combat.json          ← كل أرقام القسم 4 (سرعة، جاذبية، hit-stop…)
```
المحرر يحوّلها تلقائيًا إلى ScriptableObjects عبر `Editor/Importers/`. **الوكيل يكتب JSON فقط ولا يلمس ملفات .asset يدويًا.**

---

## 5. الغرف كنص (مهم للوكلاء)

قوالب الغرف تُكتب بشبكة نصية يقرؤها الوكيل ويكتبها بسهولة، ويحولها المستورد إلى منصات وأعداء:

```json
{
  "id": "T01-R03-02",
  "tower": "T01",
  "grid": [
    "#..........#",
    "#....E1....#",
    "#..====....#",
    "#.........B#",
    "#.P........#",
    "############"
  ],
  "legend": { "#": "wall", "=": "platform", "B": "breakable_wall", "P": "player_spawn", "E1": "E01" },
  "objective": "defeat_all",
  "tags": ["teaches_breakable"]
}
```

المدقق (`RoomValidator`) يشغّل كل قالب آليًا ويرفض غير القابل للاجتياز قبل أن يصل لأي إنسان.

---

## 6. المهام والتسليم

### ملف المهمة `docs/tasks/TASK-0001-<slug>.md`
```
# TASK-0001: نقل نموذج 0.2 إلى الهيكل المستهدف
- الدور: Architect
- الوحدات المسموح تعديلها: Assets/_MirageShards/** , Assets/Scripts/** (حذف بعد النقل)
- بند GDD: 14.3، 14.4
- يعتمد على: —
## المطلوب
## معايير القبول (قابلة للتحقق آليًا قدر الإمكان)
- [ ] كل الاختبارات الحالية (8) ناجحة بدون تعديل منطقها
- [ ] check_asmdef_deps.py ناجح
- [ ] بناء Android ناجح وAPK يعمل على المحاكي
## خارج النطاق
```

### تقرير التسليم (يُلصق في PR وفي `docs/reports/`)
```
TASK: TASK-0001     BRANCH: agent/architect/task-0001     COMMIT: <sha>
FILES CHANGED: <قائمة>
TESTS: EditMode 8/8 PASS (مرفق الناتج)   PlayMode n/a
CI CHECKS: line_limit PASS · asmdef PASS · ids PASS · readme PASS
BUILD: Android PASS (APK 42MB)   EMULATOR: PASS (لقطات مرفقة)
OPEN ISSUES: —
STATUS: PASS | BLOCKED | INCOMPLETE
```
لا يُكتب PASS إلا إذا شُغّلت كل الفحوص فعليًا.

### تسمية الفروع
`agent/<role>/task-XXXX` — مثل `agent/gameplay/task-0012`. فرع `main` محمي، والدمج عبر PR بعد نجاح CI ومراجعة مستقلة (وكيل Reviewer أو خالد).

---

## 7. الفحوص الآلية (tools/ci)

| السكربت | يفحص |
|---|---|
| `check_line_limit.py` | لا ملف `.cs` فوق 600 سطر |
| `check_asmdef_deps.py` | التبعيات تطابق جدول القسم 3، ولا دوائر، وCore بلا UnityEngine |
| `check_module_readme.py` | كل مجلد وحدة فيه README بالأقسام الخمسة |
| `check_content_ids.py` | المعرّفات فريدة وصيغتها صحيحة ومراجعها موجودة |
| `check_magic_numbers.py` | لا أرقام توازن داخل Core (تُقرأ من balance/*.json) |
| `validate_rooms.py` (P2) | كل قالب غرفة يمر على المدقق |
| `run_tests.ps1` | Unity batchmode: EditMode ثم PlayMode، ويخرج ملف نتائج |

تعمل كلها محليًا على جهاز Suknana، وفي GitHub Actions للفحوص التي لا تحتاج Unity. اختبارات Unity في CI تحتاج ترخيص Unity كسر (secret) يضيفه خالد بنفسه لاحقًا.

---

## 8. خطة الانتقال من 0.2

1. **TASK-0001** (Architect): إنشاء المجلدات والـasmdefs ونقل كود 0.2 بلا تغيير سلوك.
2. **TASK-0002** (Tools): سكربتات `tools/ci` الأساسية + GitHub Actions.
3. **TASK-0003** (Content): نقل أرقام `DashTuning` إلى `balance/combat.json` + مستورد.
4. **TASK-0004** (Gameplay): فصل `PlayerMotor` و`SweptCollision` عن `HeroController`.
5. **TASK-0005** (Gameplay + UI): إعدادات إحساس متباينة جدًا لنسخة 0.3 (ملاحظة خالد: «ما فرقت»).
بعدها تبدأ مهام P1 (ثلاث غرف) حسب GDD 15.8.
