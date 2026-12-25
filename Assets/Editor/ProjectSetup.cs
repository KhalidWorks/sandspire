using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
/// <summary>Builds the "Ascent" prototype room from code so the whole project is reproducible.</summary>
public static class ProjectSetup
{
    const string HeroGlb = "Assets/Models/Hero.glb";
    const string ScenePath = "Assets/Scenes/Ascent.unity";
    const string SettingsPath = "Assets/Settings/DashSettings.asset";

    [MenuItem("Sandspire/Setup Hero Import")]
    public static void SetupHeroImport()
    {
        ConfigureRendering();
        var imp = AssetImporter.GetAtPath(HeroGlb);
        if (imp == null) { Debug.LogError("SANDSPIRE: hero glb missing"); return; }
        var so = new SerializedObject(imp);
        var it = so.GetIterator();
        bool changed = false;
        while (it.Next(true))
        {
            if (it.name == "animationMethod" && it.propertyType == SerializedPropertyType.Enum)
            {
                Debug.Log($"SANDSPIRE: animationMethod was {it.enumValueIndex} options={string.Join(",", it.enumNames)}");
                int legacy = System.Array.IndexOf(it.enumNames, "Legacy");
                if (legacy >= 0 && it.enumValueIndex != legacy) { it.enumValueIndex = legacy; changed = true; }
            }
        }
        if (changed)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            imp.SaveAndReimport();
            Debug.Log("SANDSPIRE: hero import set to Legacy animation");
        }
    }

    [MenuItem("Sandspire/Build Ascent Room")]
    public static void BuildAll()
    {
        SetupHeroImport();
        foreach (var d in new[] { "Assets/Settings", "Assets/Materials", "Assets/Scenes" })
            if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder("Assets", Path.GetFileName(d));
        var settings = AssetDatabase.LoadAssetAtPath<DashSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<DashSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        // the generator owns the defaults for now; feel tests are switched in-game (Settings panel)
        settings.tuning = new Sandspire.Core.DashTuning();
        EditorUtility.SetDirty(settings);
        var stone = Mat("Stone", new Color(0.23f, 0.2f, 0.27f));
        var stoneLight = Mat("StoneLight", new Color(0.36f, 0.31f, 0.38f));
        var back = Mat("BackWall", new Color(0.13f, 0.12f, 0.2f));
        var shard = Mat("Shard", new Color(0.35f, 0.95f, 1f), new Color(0.2f, 0.9f, 1.2f) * 1.6f);
        var gold = Mat("Gold", new Color(1f, 0.78f, 0.35f), new Color(1f, 0.6f, 0.2f) * 0.8f);
        var fx = FxMat("FxUnlit");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // lighting
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.5f, 0.7f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.32f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.15f, 0.15f);
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.88f, 0.72f);
        sun.intensity = 1.3f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
        var rim = new GameObject("Rim").AddComponent<Light>();
        rim.type = LightType.Directional;
        rim.color = new Color(0.45f, 0.75f, 1f);
        rim.intensity = 0.7f;
        rim.shadows = LightShadows.None;
        rim.transform.rotation = Quaternion.Euler(20f, 150f, 0f);
        // room
        var room = new GameObject("Room").transform;
        Box(room, "Floor", new Vector3(0, -6f, 0), new Vector3(12, 12, 4), stoneLight);
        Box(room, "WallL", new Vector3(-4.5f, 18, 0), new Vector3(1, 50, 4), stone);
        Box(room, "WallR", new Vector3(4.5f, 18, 0), new Vector3(1, 50, 4), stone);
        Box(room, "LedgeTop", new Vector3(-2.2f, 10.5f, 0), new Vector3(3.6f, 0.6f, 4), stoneLight);
        Box(room, "Ceiling", new Vector3(0, 38.5f, 0), new Vector3(12, 1, 4), stone);
        var bw = Box(room, "Back", new Vector3(0, 18, 2.6f), new Vector3(12, 52, 0.2f), back);
        Object.DestroyImmediate(bw.GetComponent<Collider>());
        for (int i = 0; i < 8; i++)
        {
            var col = Box(room, "Column" + i, new Vector3(i % 2 == 0 ? -3.4f : 3.4f, 2.5f + i * 4.5f, 2.1f), new Vector3(0.7f, 3.2f, 0.6f), stone);
            Object.DestroyImmediate(col.GetComponent<Collider>());
        }
        // hero
        var heroGo = new GameObject("Hero");
        heroGo.transform.position = Vector3.zero;
        var hc = heroGo.AddComponent<HeroController>();
        hc.settings = settings;
        hc.spawnPoint = Vector3.zero;
        var visGo = new GameObject("Visual");
        visGo.transform.SetParent(heroGo.transform, false);
        var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroGlb);
        if (heroAsset != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.SetParent(visGo.transform, false);
            FitHeight(model.transform, settings.heroHeight);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var anim = model.GetComponentInChildren<Animation>();
            Debug.Log($"SANDSPIRE: hero animation component={(anim != null)} clips={(anim ? anim.GetClipCount() : 0)} animator={(model.GetComponentInChildren<Animator>() != null)}");
            var hv = visGo.AddComponent<HeroVisual>();
            hv.model = model.transform;
            hv.anim = anim;
            if (anim) anim.cullingType = AnimationCullingType.AlwaysAnimate;
            hc.visual = hv;
            AddSwordTrail(model.transform, fx);
        }
        else Debug.LogError("SANDSPIRE: hero asset failed to load");
        // targets: two on an up-right line, third above the ledge (reverse in the air)
        MakeTarget("Target1", new Vector3(1.5f, 4.0f, 0), shard, gold, fx);
        MakeTarget("Target2", new Vector3(3.1f, 7.0f, 0), shard, gold, fx);
        MakeTarget("Target3", new Vector3(-2.3f, 11.9f, 0), shard, gold, fx);
        // camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = settings.cameraOrthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.07f, 0.13f);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
        camGo.transform.position = new Vector3(0, 4, -20);
        camGo.AddComponent<CinemachineBrain>();
        var vGo = new GameObject("CM Hero");
        vGo.transform.position = new Vector3(0, 4, -20);
        var vcam = vGo.AddComponent<CinemachineCamera>();
        var lens = LensSettings.Default;
        lens.OrthographicSize = settings.cameraOrthoSize;
        lens.NearClipPlane = 0.1f; lens.FarClipPlane = 100f;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        vcam.Lens = lens;
        var camTarget = new GameObject("CamTarget").AddComponent<CameraTarget>();
        camTarget.hero = visGo.transform;
        camTarget.transform.position = new Vector3(0, 0.9f, 0);
        vcam.Follow = camTarget.transform;
        var pc = vGo.AddComponent<CinemachinePositionComposer>();
        pc.CameraDistance = 20f;
        pc.Damping = new Vector3(settings.cameraDamping, settings.cameraDamping, 0f);
        var comp = pc.Composition;
        comp.ScreenPosition = settings.heroScreenPos;
        pc.Composition = comp;
        var hud = new GameObject("HUD");
        hud.AddComponent<Metrics>();
        hud.AddComponent<HudOverlay>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        ConfigurePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("SANDSPIRE: Ascent room built");
    }

    public static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Khalid";
        PlayerSettings.productName = "Sandspire";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.khalid.sandspire");
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.Android.bundleVersionCode = 2;
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.Android.optimizedFramePacing = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.androidTargetDevices = AndroidTargetDevices.AllDevices;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        Debug.Log("SANDSPIRE: archs=" + PlayerSettings.Android.targetArchitectures);
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SplashScreen.show = false;
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
    }

    static void AddSwordTrail(Transform model, Material fx)
    {
        Renderer sword = null;
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            if (r.name.ToLowerInvariant().Contains("sword")) { sword = r; break; }
        if (sword == null) { Debug.LogWarning("SANDSPIRE: sword renderer not found, no trail"); return; }
        Mesh mesh = sword is SkinnedMeshRenderer smr ? smr.sharedMesh : sword.GetComponent<MeshFilter>()?.sharedMesh;
        if (mesh == null) return;
        Bounds b = mesh.bounds;
        int axis = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : (b.size.y >= b.size.z ? 1 : 2);
        Vector3 ext = Vector3.zero; ext[axis] = b.extents[axis];
        Vector3 endA = b.center + ext, endB = b.center - ext;
        Vector3 tipLocal = endA.sqrMagnitude > endB.sqrMagnitude ? endA : endB; // the end farther from the grip
        var tip = new GameObject("SwordTip").transform;
        tip.SetParent(sword.transform, false);
        tip.localPosition = Vector3.Lerp(b.center, tipLocal, 0.9f);
        var tr = tip.gameObject.AddComponent<TrailRenderer>();
        tr.sharedMaterial = fx;
        tr.time = 0.14f;
        tr.minVertexDistance = 0.04f;
        tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.28f), new Keyframe(1, 0f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.55f, 0.95f, 1f), 1) },
                  new[] { new GradientAlphaKey(0.95f, 0), new GradientAlphaKey(0f, 1) });
        tr.colorGradient = g;
        tr.emitting = false;
        tr.shadowCastingMode = ShadowCastingMode.Off;
        var st = model.gameObject.AddComponent<SwordTrail>();
        st.trail = tr;
        Debug.Log($"SANDSPIRE: sword trail on {sword.name} axis {axis} tip {tip.localPosition}");
    }
    internal static void ConfigureRendering()
    {
        const string path = "Assets/Settings/AscentURP.asset";
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (!pipeline) throw new System.InvalidOperationException("Missing Ascent URP pipeline: " + path);
        GraphicsSettings.defaultRenderPipeline = pipeline;
        var quality = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
        using var settings = new SerializedObject(quality);
        var levels = settings.FindProperty("m_QualitySettings");
        for (int i = 0; i < levels.arraySize; i++)
            levels.GetArrayElementAtIndex(i)
                .FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static Material Mat(string name, Color c, Color? emission = null)
    {
        string path = $"Assets/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), path);
        if (m.shader != shader) m.shader = shader;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.25f);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    internal static Material FxMat(string name)
    {
        string path = $"Assets/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var color = m ? m.color : Color.white;
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), path);
        if (m.shader != shader) m.shader = shader;
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Cull", (float)CullMode.Off);
        BaseShaderGUI.SetupMaterialBlendMode(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void FitHeight(Transform model, float height)
    {
        var rs = model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        if (b.size.y < 1e-3f) return;
        float k = height / b.size.y;
        model.localScale *= k;
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        model.position += new Vector3(-b.center.x, -b.min.y, -b.center.z);
        Debug.Log($"SANDSPIRE: hero scaled x{k:0.###}, bounds {b.size}");
    }

    static void MakeTarget(string name, Vector3 pos, Material shard, Material gold, Material fx)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var t = go.AddComponent<Target>();
        t.radius = 0.6f;
        t.shardMat = shard;
        t.streakMat = fx;
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.SetParent(go.transform, false);
        body.transform.localRotation = Quaternion.Euler(45, 0, 45);
        body.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
        body.GetComponent<Renderer>().sharedMaterial = shard;
        t.body = body.GetComponent<Renderer>();
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Base";
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.transform.SetParent(body.transform, false);
        ring.transform.localScale = new Vector3(1.25f, 0.08f, 1.25f);
        ring.GetComponent<Renderer>().sharedMaterial = gold;
        var psGo = new GameObject("Burst");
        psGo.transform.SetParent(go.transform, false);
        var ps = psGo.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 13f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 1f, 1f), Color.white);
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.25f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(0.3f, 0.9f, 1f), 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = g;
        var pr = psGo.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = fx;
        pr.renderMode = ParticleSystemRenderMode.Stretch;
        pr.velocityScale = 0.06f;
        pr.lengthScale = 1f;
        t.burst = ps;
    }
}
