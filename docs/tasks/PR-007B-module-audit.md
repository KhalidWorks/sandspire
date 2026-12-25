# PR-007B Unity module audit

Audit baseline: PR-007A `93fcd0906d7ba49782e309172b1c266d17a7153b`; immediate base:
`5d530469603706bb9aa8baa1968430adb3bbb2f8`. Between them only `docs/PR_PLAN.md` and
`docs/plan/plan.json` changed; no package, project setting, asset or source changes.
Inputs: Dependencies §§5–7 (ADR-0005), Architecture §§1, 3, 6, 9, 10.1, 11,
GDD §§14.1–14.2, 14.4, 14.9, 15.6–15.9, CONTRACTS §§1–2, 4, ADR-0006,
`docs/ADR/hosted-unity-editmode.md`, `docs/ADR/ADR-urp-acceptance-at-gate-0.md`,
`Packages/manifest.json`, `Packages/packages-lock.json`, project asmdefs, `Assets/Scenes/Ascent.unity`,
`Assets/Scripts`, `Assets/Editor`, `Assets/Models/Hero.glb`, and `tools/build/build.ps1`.
No simulation, event, save, 120 Hz or interpolation contract change is proposed.

## Method and limitations

Manifest and lock are the recorded graph, not proof of Unity's resolved registered packages. All IDs below
are `com.unity.modules.<name>` at manifest/lock 1.0.0. Incoming edges refer to lock dependencies; an
empty edge list means none recorded there, not absence from Unity's implicit engine assemblies. Source
search covered `Assets` C# and asmdefs, including conditional code. It is a textual search, not a compiler
or exhaustive semantic analysis. Asmdefs do not establish actual implicit engine assembly references.
`Assets/Scenes/Ascent.unity` is text serialization; its BoxColliders, particles, Cinemachine and legacy
scripts are observable, but text inspection cannot establish imported sub-assets or missing components.
`Assets/Models/Hero.glb` is an imported binary; importer dependencies and generated components are unknown.
No Unity inspection was performed: registered package graph, player/Editor compilation assemblies,
`AssetDatabase.GetDependencies`, `SerializedObject`, and missing-script counts remain unverified.
In particular, no claim below proves a module absent from all code, packages, assets, plugins or Android.

The permitted generic APIs are CPython 3.12 `json`, `pathlib` and `argparse`; Editor read-only file
inspection uses `System.IO.File` and `System.IO.Path`. Unity's pinned APIs are
`PackageInfo.GetAllRegisteredPackages`, `CompilationPipeline.GetAssemblies` for Editor and player,
`AssetDatabase.GetDependencies`, `SerializedObject`, and `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount`.
The base analyzer's pinned Roslyn `CSharpSyntaxTree.ParseText` is available outside Unity if semantic
source inspection is needed. Existing `tools/ci/dependency_gate.py` (`read_object`, `check`) and
`tools/ci/check_asmdef_deps.py` (`read_external_policy`) supply policy checks. No package was added.

## Dispositions

Every candidate is **defer**: retain the present package graph pending the common evidence above, an
Android player build and runtime smoke, and a separately controller-qualified exact head/base package
diff under the hosted Unity EditMode ADR. No removal or new assembly edge is authorized by this audit.
`none` below means no incoming edge in the recorded lock; it is not proof of no implicit dependency.
The candidate source search found no matching explicit API or asmdef module-name references for the
listed module names; this does not cover aliases, package internals, binary imports or generated assemblies.

| Candidate | Lock incoming edges | Specific reason / additional gap |
|---|---|---|
| terrain | terrainphysics | Resolve terrainphysics first; inspect imported terrain data and Editor/player assemblies. |
| terrainphysics | none | Inspect terrain colliders and Android physics integration. |
| vehicles | none | Inspect WheelCollider serialization and native Android plugin use. |
| cloth | none | Depends on physics; inspect imported hero and cloth components. |
| wind | none | Inspect scene/imported WindZone and effects. |
| xr | none | Depends on physics, jsonserialize, subsystems; inspect conditional XR and Android loaders. |
| video | none | Depends on audio, ui, unitywebrequest; inspect serialized video and Android codecs. |
| umbra | none | Inspect occlusion data and player build/runtime behavior. |
| tilemap | none | Depends on physics2d; inspect imported tilemaps and Editor importers. |
| vectorgraphics | none | Depends on uielements, imageconversion, imgui; inspect vector imports and UI. |
| unityanalytics | none | Depends on unitywebrequest and jsonserialize; inspect Android services/plugins. |
| ai | none | Inspect NavMesh data, components and Android runtime. |
| physics2d | tilemap | Depends on physicscore2d; resolve tilemap and inspect 2D scene/imported physics. |
| physicscore2d | physics2d | Resolve both upstream modules and inspect player native physics. |
| tetgen | none | Inspect import/build native processing and Android runtime. |

Required retentions below are **retain**, including when an explicit project call is not found: §5
requires them and the unresolved Editor, import and Android evidence above prevents a narrower claim.

| Module | Evidence and recorded incoming edges |
|---|---|
| physics | `HeroFrame.cs` SphereCast; `HeroController.cs` CheckSphere; Ascent BoxColliders. Incoming: cloth, terrainphysics, vehicles, xr, uielements. Player movement and Editor oracle use it. |
| animation | `HeroVisual.cs` Animation; `ProjectSetup.cs` inspects Animator; hero GLB imports clips. Incoming: director, uielements. Player and Editor use. |
| audio | Incoming: director, video, unitywebrequestaudio, unitywebrequestwww. Actual Ascent audio and Android use remain unverified. |
| imageconversion | Incoming: screencapture, unitywebrequesttexture, unitywebrequestwww, vectorgraphics. Import/Android use unverified. |
| ui | Incoming: uielements, video. `HudOverlay.cs` uses IMGUI; actual UI module use and Android compilation unverified. |
| uielements | Incoming: inputsystem, vectorgraphics. Editor and Android resolved assembly use unverified. |
| jsonserialize | `Assets/Editor/BuiltInTraceScenario.cs` and foundation Editor checks use `JsonUtility`. Incoming: androidjni, subsystems, timelinefoundation, unityanalytics, xr, uielements, gltfast, render-pipelines.core, test-framework, test-framework.performance. |
| androidjni | `Assets/Scripts/Haptics.cs` uses AndroidJavaClass/Object under `UNITY_ANDROID && !UNITY_EDITOR`; Android player path requires verification. Incoming: none. |
| build support | `BuildShaLogger.ReadStamp` uses UnityWebRequest on Android; `tools/build/build.ps1` checks clean HEAD and Android build. Other implicit support modules remain retained pending actual build graph. |

Assembly pointers: `Assets/Scripts/Core/Sandspire.Core.asmdef` and
`Assets/Tests/EditMode/Sandspire.Tests.EditMode.asmdef`; the latter is Editor-only, constrained by
`UNITY_INCLUDE_TESTS`, and references Sandspire.Core and both test runners. Assembly-CSharp owns the
legacy scripts serialized in Ascent. Full actual Editor/player assembly edges, conditional branches,
Android plugins and imported object references require the authorized Unity route. No newly required
consumer-to-target test assembly edge was established; quota remains zero.

## Verification and pending evidence

The active source suite includes `Assets/Tests/EditMode/HeroFrameTests.cs`, `DashModelTests.cs`,
`FoundationGateTests.cs`, and the other active EditMode sources under their asmdefs. Discovery, full
suite count, duration, zero failures and zero skips require controller workflow 436444862 on the exact
candidate/base, plus the independent seat receipt for the same attempt. Archived fixture replay and
sealed-reference comparisons are outside acceptance. ADR-0006's Foundation phone check and the sealed
PR-026F Built-in versus URP comparison retain their independent acceptance.

The post-merge PR-007B Android trial is **outside Gate 0**; neither APK nor results are Gate 0 evidence.
No merged SHA, APK, install, log, screenshot, video or device verdict exists in this writer environment.
On the authorized build machine run `powershell -File tools/build/build.ps1 -Mode Android -UnityPath <editor>
-ProjectPath <clean-merged-checkout> -OutputDir <external-output> -Sha <merged-sha>`, then install and
launch Ascent and capture same-session `adb logcat -d -s Unity`. Compare APK `assets/sandspire-sha.txt`
with `SANDSPIRE BUILD_SHA` and the merged SHA. Confirm IL2CPP ARM64, portrait, min 26, target 36,
clean tracked files and error-free startup. Human visual verdict (including missing components and pink
materials) and feel verdict (swipe, dash, slide, collision, landing and recovery after hit-stop) are pending.
Attach the device verdict and screenshot/video to that same APK/session. No Android performance claim.

Local `python tools/ci/run_all.py`: exit 0, `ALL: PASS`, 35.59 s; 12 listed checks plus analyzer
runner and analyzer. The seven Python test groups passed 21, 18, 22, 26, 1, 5 and 4 tests (97 total);
the analyzer reported `PASS (0 violations)`. Restore warned NU1900: vulnerability service unavailable.
`git diff --check 5d530469603706bb9aa8baa1968430adb3bbb2f8 HEAD`, name-status and numstat returned
empty: HEAD is the base and both delivery files are untracked. The protected-path name-only diff was
empty. `git diff --no-index --check /dev/null docs/tasks/PR-007B-module-audit.md` returned clean;
no-index numstat reported audit +101/-0 and pinned spec +73/-0 at that check. The following evidence
lines add ten more audit lines; final sizes are audit +111/-0 and spec +73/-0, 184 total. Exact
candidate/head diff, hosted Unity results, Android artifacts and human acceptance remain controller work.
