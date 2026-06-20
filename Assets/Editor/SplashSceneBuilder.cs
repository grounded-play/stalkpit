using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class SplashSceneBuilder
{
    const string SplashScenePath = "Assets/Scenes/Splash.unity";
    const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameScenePath = "Assets/Scenes/SampleScene.unity";

    static readonly Color NeonGreen = new Color(0f, 1f, 0.42f, 1f);
    static readonly Color NeonCyan  = new Color(0f, 0.86f, 1f, 1f);
    static readonly Color DarkMetal = new Color(0.035f, 0.038f, 0.045f, 1f);
    static readonly Color DoorMetal = new Color(0.075f, 0.080f, 0.090f, 1f);

    sealed class DoorRig
    {
        public HangarDoor door;
        public AtmosphericEffects atmosphere;
        public DoorController controller;
        public Light[] lights;
        public ParticleSystem[] dust;
        public ParticleSystem[] steam;
    }

    const string SplashPostProcessPath = "Assets/Settings/SplashPostProcess.asset";
    const string FontAssetPath         = "Assets/Fonts/Orbitron-Regular SDF.asset";
    const string FontAssetPathTMPRes   = "Assets/TextMesh Pro/Resources/Fonts & Materials/Orbitron-Regular SDF.asset";

    [MenuItem("StalkPit/Build Splash Scene")]
    public static void BuildSplashScene()
    {
        MaterialLibrary.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, SplashScenePath);

        SetupRenderSettings();
        CreateEnvironment();
        DoorRig doorRig = CreateHangarDoor("HangarDoor_Entry", new Vector3(0f, 3f, 4f), false, false);
        GameObject logoRoot = CreateLogoAssembly();
        Light[] ambientLights = CreateLighting();
        ParticleSystem ambientDust = CreateAmbientDust();
        CreateCamera();
        CreatePostProcessVolume();
        LoadingScreenController loading = CreateLoadingRig();
        CreateTransitionRuntime(loading);
        CreateAudioManager();
        CanvasGroup devSplash = CreateDevSplashOverlay();
        CreateSplashSequenceRoot(doorRig.door, logoRoot, ambientLights, ambientDust, devSplash);

        EditorSceneManager.SaveScene(scene, SplashScenePath);
        SetBuildSettingsOrder();
        AssetDatabase.SaveAssets();
        Debug.Log("[SplashSceneBuilder] Built VR-first Splash scene (dev splash + post-process).");
    }

    static void SetupRenderSettings()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.01f, 0.03f, 0.025f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.01f, 0.035f, 0.03f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.065f;
        RenderSettings.skybox = null;
    }

    static void CreateEnvironment()
    {
        var envRoot = new GameObject("VR_Industrial_Antechamber");
        Material trimMat = MakeEmissiveMaterial(new Color(0f, 0.08f, 0.04f, 1f), NeonGreen * 1.6f);
        Material blueTrimMat = MakeEmissiveMaterial(new Color(0f, 0.03f, 0.06f, 1f), new Color(0f, 0.55f, 0.9f) * 1.4f);

        var floor   = CreatePrim(PrimitiveType.Cube, "Floor",      envRoot.transform, new Vector3(0f, -0.02f, 0f), new Vector3(8f, 0.04f, 12f));
        var ceiling = CreatePrim(PrimitiveType.Cube, "Ceiling",    envRoot.transform, new Vector3(0f, 5.2f,  0f),  new Vector3(8f, 0.08f, 12f));
        var wallL   = CreatePrim(PrimitiveType.Cube, "Wall_Left",  envRoot.transform, new Vector3(-4f, 2.6f, 0f), new Vector3(0.12f, 5.2f, 12f));
        var wallR   = CreatePrim(PrimitiveType.Cube, "Wall_Right", envRoot.transform, new Vector3( 4f, 2.6f, 0f), new Vector3(0.12f, 5.2f, 12f));
        var wallB   = CreatePrim(PrimitiveType.Cube, "Wall_Back",  envRoot.transform, new Vector3(0f, 2.6f, -6f), new Vector3(8f, 5.2f, 0.12f));

        // PBR textures — tiling chosen so panels read at ~1 m² density
        SetSplashMeshPBR(floor,   "Mat_Floor",     new Vector2(8f, 12f));
        SetSplashMeshPBR(ceiling, "Mat_WallPanel", new Vector2(8f,  8f));
        SetSplashMeshPBR(wallL,   "Mat_WallPanel", new Vector2(8f,  3f));
        SetSplashMeshPBR(wallR,   "Mat_WallPanel", new Vector2(8f,  3f));
        SetSplashMeshPBR(wallB,   "Mat_WallPanel", new Vector2(5f,  3f));

        // Neon floor runways and wall trim (emissive geometry — source of the glow, not lights)
        for (int i = -1; i <= 1; i += 2)
        {
            ApplyMat(CreatePrim(PrimitiveType.Cube, "FloorRunway_" + i, envRoot.transform, new Vector3(i * 1.55f, 0.015f, -0.6f), new Vector3(0.035f, 0.018f, 9.4f)), trimMat);
            ApplyMat(CreatePrim(PrimitiveType.Cube, "WallTrim_" + i,    envRoot.transform, new Vector3(i * 3.92f, 2.1f, -0.4f),  new Vector3(0.018f, 0.045f, 9.0f)), trimMat);
        }

        // Mid-wall horizontal panel dividers — break up the 5 m flat wall faces
        for (int i = -1; i <= 1; i += 2)
        {
            // At 1.8 m height (lower third) on side walls
            ApplyMat(CreatePrim(PrimitiveType.Cube, "WallMidStrip_" + i, envRoot.transform,
                new Vector3(i * 3.94f, 1.8f, -0.4f), new Vector3(0.04f, 0.025f, 10.0f)), blueTrimMat);
            // At 4.0 m height (upper band) on side walls
            ApplyMat(CreatePrim(PrimitiveType.Cube, "WallUpperStrip_" + i, envRoot.transform,
                new Vector3(i * 3.94f, 4.0f, -0.4f), new Vector3(0.04f, 0.020f, 10.0f)), trimMat);
        }

        // Vertical structural posts at regular intervals along each side wall
        for (int p = -2; p <= 2; p++)
        {
            float postZ = p * 2.2f;
            for (int side = -1; side <= 1; side += 2)
            {
                var post = CreatePrim(PrimitiveType.Cube, "WallPost_" + side + "_" + p, envRoot.transform,
                    new Vector3(side * 3.86f, 2.6f, postZ), new Vector3(0.10f, 5.0f, 0.09f));
                SetSplashMeshPBR(post, "Mat_MetalDark", new Vector2(0.08f, 3.0f));
            }
        }

        // Ceiling edge strips
        ApplyMat(CreatePrim(PrimitiveType.Cube, "CeilEdge_L", envRoot.transform, new Vector3(-3.94f, 5.16f, -0.4f), new Vector3(0.04f, 0.018f, 10.0f)), blueTrimMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "CeilEdge_R", envRoot.transform, new Vector3( 3.94f, 5.16f, -0.4f), new Vector3(0.04f, 0.018f, 10.0f)), blueTrimMat);
    }

    static void SetSplashMeshPBR(GameObject go, string matName, Vector2 tiling)
    {
        if (go == null) return;
        var baseMat = MaterialLibrary.Get(matName);
        if (baseMat == null) return;
        var inst = new Material(baseMat);
        inst.SetTextureScale("_BaseMap", tiling);
        if (inst.HasProperty("_BumpMap"))          inst.SetTextureScale("_BumpMap",          tiling);
        if (inst.HasProperty("_MetallicGlossMap")) inst.SetTextureScale("_MetallicGlossMap", tiling);
        if (inst.IsKeywordEnabled("_EMISSION"))    inst.SetTextureScale("_EmissionMap",       tiling);
        go.GetComponent<MeshRenderer>().sharedMaterial = inst;
    }

    static DoorRig CreateHangarDoor(string name, Vector3 worldPosition, bool registerAsEntry, bool openOnStart)
    {
        var doorRoot = new GameObject(name);
        doorRoot.transform.position = worldPosition;

        Material panelMat = MakeEmissiveMaterial(DoorMetal, NeonGreen * 0.18f, 0.86f, 0.52f);
        Material glowMat = MakeEmissiveMaterial(new Color(0f, 0.08f, 0.04f, 1f), NeonGreen * 2.3f);
        Material frameMat = MakeLitMaterial(DarkMetal, 0.82f, 0.36f);

        var panelL = CreatePrim(PrimitiveType.Cube, "DoorPanel_Left", doorRoot.transform, new Vector3(-1.48f, 0f, 0f), new Vector3(2.94f, 5.7f, 0.34f));
        var panelR = CreatePrim(PrimitiveType.Cube, "DoorPanel_Right", doorRoot.transform, new Vector3(1.48f, 0f, 0f), new Vector3(2.94f, 5.7f, 0.34f));
        // Factory-wall PBR on panels instead of flat emissive — Blender FBX detail meshes parented below
        SetSplashMeshPBR(panelL, "Mat_WallPanel", new Vector2(2f, 3f));
        SetSplashMeshPBR(panelR, "Mat_WallPanel", new Vector2(2f, 3f));

        var glowL = CreatePrim(PrimitiveType.Cube, "GlowStrip_Left", doorRoot.transform, new Vector3(-2.92f, 0f, -0.19f), new Vector3(0.045f, 5.45f, 0.026f));
        var glowR = CreatePrim(PrimitiveType.Cube, "GlowStrip_Right", doorRoot.transform, new Vector3(2.92f, 0f, -0.19f), new Vector3(0.045f, 5.45f, 0.026f));
        var seam = CreatePrim(PrimitiveType.Cube, "CenterSeal", doorRoot.transform, new Vector3(0f, 0f, -0.205f), new Vector3(0.035f, 5.6f, 0.035f));
        ApplyMat(glowL, glowMat);
        ApplyMat(glowR, glowMat);
        ApplyMat(seam, glowMat);

        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Top", doorRoot.transform, new Vector3(0f, 2.98f, 0f), new Vector3(6.25f, 0.28f, 0.44f)), frameMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Left", doorRoot.transform, new Vector3(-3.08f, 0f, 0f), new Vector3(0.18f, 5.95f, 0.44f)), frameMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Right", doorRoot.transform, new Vector3(3.08f, 0f, 0f), new Vector3(0.18f, 5.95f, 0.44f)), frameMat);

        // Blender AirlockDoor FBX — detail meshes attached to panel transforms so they slide with the door
        AttachAirlockFBXToPanels(doorRoot.transform, panelL.transform, panelR.transform);

        Light lightL = CreatePointLight("DoorLight_Left",  doorRoot.transform, new Vector3(-2.2f, 0.8f, -0.55f), NeonGreen, 0.30f, 7.0f);
        Light lightR = CreatePointLight("DoorLight_Right", doorRoot.transform, new Vector3( 2.2f, 0.8f, -0.55f), NeonGreen, 0.30f, 7.0f);
        Light backlight = CreatePointLight("DoorBacklight", doorRoot.transform, new Vector3(0f, 1.2f, 0.75f),     NeonCyan,  0.25f, 8.0f);

        ParticleSystem dustL = CreateBurstParticles("DoorDust_Left", doorRoot.transform, new Vector3(-2.5f, -2.4f, -0.45f), 34, 0.9f, new Color(0f, 1f, 0.48f, 0.42f));
        ParticleSystem dustR = CreateBurstParticles("DoorDust_Right", doorRoot.transform, new Vector3(2.5f, -2.4f, -0.45f), 34, 0.9f, new Color(0f, 1f, 0.48f, 0.42f));
        ParticleSystem steamL = CreateSteamParticles("SteamVent_Left", doorRoot.transform, new Vector3(-2.85f, -1.9f, -0.4f));
        ParticleSystem steamR = CreateSteamParticles("SteamVent_Right", doorRoot.transform, new Vector3(2.85f, -1.9f, -0.4f));

        var audio = doorRoot.AddComponent<AudioSource>();
        audio.spatialBlend = 1f;
        audio.minDistance = 1.2f;
        audio.maxDistance = 12f;
        audio.playOnAwake = false;

        var door = doorRoot.AddComponent<HangarDoor>();
        var atmosphere = doorRoot.AddComponent<AtmosphericEffects>();
        var controller = doorRoot.AddComponent<DoorController>();

        SetObject(door, "panelLeft", panelL.transform);
        SetObject(door, "panelRight", panelR.transform);
        SetFloat(door, "slideDistance", 1.78f);
        SetFloat(door, "openDuration", 1.65f);
        SetFloat(door, "closeDuration", 1.15f);
        SetObjectArray(door, "glowRenderers", new Object[] { glowL.GetComponent<Renderer>(), glowR.GetComponent<Renderer>(), seam.GetComponent<Renderer>() });
        SetObjectArray(door, "doorLights", new Object[] { lightL, lightR, backlight });
        SetObject(door, "audioSource", audio);
        SetObject(door, "openClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/door_slide_horiz.wav"));
        SetObject(door, "closeClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/door_slam_vertical1.wav"));
        SetBool(door, "registerAsEntryDoor", registerAsEntry);

        SetObjectArray(atmosphere, "dustBursts", new Object[] { dustL, dustR });
        SetObjectArray(atmosphere, "steamVents", new Object[] { steamL, steamR });
        SetObjectArray(atmosphere, "ambientLights", new Object[] { lightL, lightR, backlight });
        SetBool(atmosphere, "enableFogDensityChange", true);
        SetFloat(atmosphere, "fogOpenDensity", 0.035f);
        SetFloat(atmosphere, "fogClosedDensity", 0.080f);

        SetObject(controller, "door", door);
        SetObject(controller, "atmosphere", atmosphere);
        SetBool(controller, "openOnStart", openOnStart);
        SetFloat(controller, "openDelay", 0.55f);

        door.SetInstant(false);
        atmosphere.SetAmbient(false);

        return new DoorRig
        {
            door = door,
            atmosphere = atmosphere,
            controller = controller,
            lights = new[] { lightL, lightR, backlight },
            dust = new[] { dustL, dustR },
            steam = new[] { steamL, steamR }
        };
    }

    // Loads AirlockDoor.fbx and parents its panel sub-meshes under the primitive panel transforms
    // so they animate when HangarDoor slides the panels open/closed.
    // Scale factors map the Blender door (frame 3.2m w × 3.6m h) to the existing 6.25m × 5.7m splash door.
    static void AttachAirlockFBXToPanels(Transform doorRoot, Transform panelL, Transform panelR)
    {
        const string Path = "Assets/Art/3D/AirlockDoor.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
        if (prefab == null) return;

        var fbxGO = (GameObject)Object.Instantiate(prefab);
        fbxGO.name = "AirlockDoor_FBX";
        fbxGO.transform.SetParent(doorRoot, false);
        // X: panelL center = 1.48m, FBX panel at ±0.725m → 1.48/0.725 = 2.041
        // Y: panel height = 5.7m, FBX panel height = 3.2m → 5.7/3.2 = 1.781
        // Z: panel depth = 0.34m, FBX panel depth = 0.12m → 0.34/0.12 = 2.833
        fbxGO.transform.localScale = new Vector3(2.041f, 1.781f, 2.833f);

        var metalMat   = MaterialLibrary.Get("Mat_MetalDark");
        var panelPBR   = MaterialLibrary.Get("Mat_WallPanel");
        var displayMat = MaterialLibrary.Get("Mat_Display");
        foreach (var r in fbxGO.GetComponentsInChildren<MeshRenderer>())
        {
            string n = r.name;
            if (n.StartsWith("DoorSeam") || n.StartsWith("WarningLight"))
                r.sharedMaterial = displayMat != null ? displayMat : metalMat;
            else if (n.StartsWith("DoorPanel") || n.StartsWith("PanelDetail") || n.StartsWith("Stripe"))
                r.sharedMaterial = panelPBR != null ? panelPBR : metalMat;
            else if (metalMat != null)
                r.sharedMaterial = metalMat;
        }

        // Reparent panel pieces so they animate with the primitive panel transforms
        var toLeft  = new List<Transform>();
        var toRight = new List<Transform>();
        foreach (Transform child in fbxGO.transform)
        {
            string n = child.name;
            if (n == "DoorPanel_Left" || n == "PanelDetail_L" ||
                n == "Stripe_L_0" || n == "Stripe_L_1" || n == "Stripe_L_2" || n == "Stripe_L_3")
                toLeft.Add(child);
            else if (n == "DoorPanel_Right")
                toRight.Add(child);
        }
        foreach (var t in toLeft)  t.SetParent(panelL, true);
        foreach (var t in toRight) t.SetParent(panelR, true);
        // Remaining children (frame, seam, warning lights) stay under fbxGO → doorRoot
    }

    static GameObject CreateLogoAssembly()
    {
        var logoRoot = new GameObject("LogoRoot");
        logoRoot.transform.position = new Vector3(0f, 3.0f, -2.0f);

        Material barMat = MakeEmissiveMaterial(new Color(0.02f, 0.18f, 0.08f, 1f), NeonGreen * 3.0f, 0.55f, 0.72f);
        Vector3[] barPositions =
        {
            new Vector3(0f, 0.9f, 0f),
            new Vector3(-0.28f, 0.3f, 0f),
            new Vector3(0.28f, -0.3f, 0f),
            new Vector3(0f, -0.9f, 0f)
        };

        for (int i = 0; i < barPositions.Length; i++)
        {
            var bar = CreatePrim(PrimitiveType.Cube, "LogoBar_" + i, logoRoot.transform, barPositions[i], new Vector3(1.35f, 0.16f, 0.08f));
            ApplyMat(bar, barMat);
        }

        // TMP 3D (world-space) — fontSize ~0.1 world-units per point; tune values when rebuilding
        CreateText("StalkPit_Text",    logoRoot.transform, "STALKPIT",                    new Vector3(0f, -1.46f, 0f), 16f, NeonGreen);
        CreateText("Subtitle_Text",    logoRoot.transform, "VR COMMAND SYSTEM",            new Vector3(0f, -2.0f,  0f),  7f, new Color(0.62f, 1f,    0.72f, 1f));
        CreateText("LoadingHint_Text", logoRoot.transform, "HUNKER BUNKER AIRLOCK ONLINE", new Vector3(0f, -2.38f, 0f),  5f, new Color(0.34f, 0.95f, 1f,    1f));
        return logoRoot;
    }

    static Light[] CreateLighting()
    {
        var dirGO = new GameObject("DirectionalLight");
        dirGO.transform.rotation = Quaternion.Euler(48f, -18f, 0f);
        var dir = dirGO.AddComponent<Light>();
        dir.type = LightType.Directional;
        dir.color = new Color(0.09f, 0.18f, 0.14f);
        dir.intensity = 0.16f;

        return new[]
        {
            CreatePointLight("FillLight_Port", null, new Vector3(-3.2f, 2.2f, -2.5f), new Color(0f, 0.52f, 0.24f), 0.45f, 7.5f),
            CreatePointLight("FillLight_Starboard", null, new Vector3(3.2f, 2.2f, -2.5f), new Color(0f, 0.38f, 0.45f), 0.38f, 7.5f),
            CreatePointLight("CeilingStatusLight", null, new Vector3(0f, 4.75f, -0.8f), NeonGreen, 0.55f, 8.5f),
        };
    }

    static ParticleSystem CreateAmbientDust()
    {
        var go = new GameObject("AmbientDust");
        go.transform.position = new Vector3(0f, 2.6f, -0.4f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 8f;
        main.startSpeed = 0.05f;
        main.startSize = 0.018f;
        main.maxParticles = 100;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 5f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(7f, 4.5f, 10f);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        color.color = BuildParticleGradient(new Color(0f, 1f, 0.35f, 0.32f), new Color(0f, 0.35f, 0.22f, 0f));
        return ps;
    }

    static void CreateCamera()
    {
        var camGO = new GameObject("SplashCamera");
        camGO.transform.position = new Vector3(0f, 1.8f, -4.5f);
        camGO.transform.rotation = Quaternion.identity;
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 72f;
        camGO.AddComponent<AudioListener>();

        // Enable URP post-processing so Bloom/Vignette can fire on this camera.
        var urpData = camGO.AddComponent<UniversalAdditionalCameraData>();
        urpData.renderPostProcessing = true;

        // SplashBoot detects VR early; result stored in SplashBoot.IsVR for downstream scenes.
        var bootstrapGO = new GameObject("SplashBootstrap");
        bootstrapGO.AddComponent<SplashBoot>();
    }

    static void CreatePostProcessVolume()
    {
        // Bloom makes neon emissive geometry actually glow. Without it emissives look flat.
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "SplashPostProcess";

        var bloom = profile.Add<Bloom>(false);
        bloom.active = true;
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 1.4f;
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 0.62f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.72f;
        bloom.highQualityFiltering.overrideState = true;
        bloom.highQualityFiltering.value = true;

        var vignette = profile.Add<Vignette>(false);
        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.intensity.value = 0.42f;
        vignette.smoothness.overrideState = true;
        vignette.smoothness.value = 0.60f;

        var tonemapping = profile.Add<Tonemapping>(false);
        tonemapping.active = true;
        tonemapping.mode.overrideState = true;
        tonemapping.mode.value = TonemappingMode.ACES;

        // Remove stale asset if present, then save fresh.
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(SplashPostProcessPath) != null)
            AssetDatabase.DeleteAsset(SplashPostProcessPath);
        AssetDatabase.CreateAsset(profile, SplashPostProcessPath);
        AssetDatabase.SaveAssets();

        var volGO = new GameObject("PostProcessVolume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SplashPostProcessPath);
    }

    static CanvasGroup CreateDevSplashOverlay()
    {
        // Screen Space - Overlay renders on top of VRFadeController's black quad,
        // so this shows during the initial black-screen period before the 3D world fades in.
        var canvasGO = new GameObject("DevSplashOverlay", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        var group = canvasGO.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var rt = canvasGO.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Solid black background behind the text
        var bgGO = new GameObject("DevSplashBg", typeof(RectTransform));
        bgGO.transform.SetParent(canvasGO.transform, false);
        var bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;
        var bgImg = bgGO.AddComponent<Image>();
        bgImg.color = Color.black;

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath)
                          ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPathTMPRes)
                          ?? TMP_Settings.defaultFontAsset;

        // Studio name — neon green Orbitron
        var titleGO = new GameObject("DevSplashTitle", typeof(RectTransform));
        titleGO.transform.SetParent(canvasGO.transform, false);
        var titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0.1f, 0.46f);
        titleRT.anchorMax = new Vector2(0.9f, 0.64f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;
        var titleTMP = titleGO.AddComponent<TextMeshProUGUI>();
        titleTMP.text = "ANTIGRAVITY INTERACTIVE";
        titleTMP.font = font;
        titleTMP.fontSize = 68;
        titleTMP.alignment = TextAlignmentOptions.Center;
        titleTMP.color = new Color(0f, 1f, 0.53f, 1f);
        titleTMP.enableAutoSizing = false;

        // "presents" subtitle — soft green-white
        var subGO = new GameObject("DevSplashSub", typeof(RectTransform));
        subGO.transform.SetParent(canvasGO.transform, false);
        var subRT = subGO.GetComponent<RectTransform>();
        subRT.anchorMin = new Vector2(0.3f, 0.36f);
        subRT.anchorMax = new Vector2(0.7f, 0.45f);
        subRT.offsetMin = Vector2.zero;
        subRT.offsetMax = Vector2.zero;
        var subTMP = subGO.AddComponent<TextMeshProUGUI>();
        subTMP.text = "presents";
        subTMP.font = font;
        subTMP.fontSize = 28;
        subTMP.alignment = TextAlignmentOptions.Center;
        subTMP.color = new Color(0.60f, 0.72f, 0.66f, 1f);
        subTMP.fontStyle = FontStyles.Italic;

        return group;
    }

    static LoadingScreenController CreateLoadingRig()
    {
        var root = new GameObject("WorldspaceLoadingRig");
        root.transform.position = new Vector3(0f, 1.12f, -2.75f);

        Material plateMat = MakeLitMaterial(new Color(0.015f, 0.025f, 0.022f, 1f), 0.65f, 0.45f);
        Material trackMat = MakeEmissiveMaterial(new Color(0f, 0.08f, 0.04f, 1f), NeonGreen * 0.35f);
        Material fillMat = MakeEmissiveMaterial(new Color(0f, 0.22f, 0.12f, 1f), NeonGreen * 2.4f);

        ApplyMat(CreatePrim(PrimitiveType.Cube, "LoadingBackplate", root.transform, new Vector3(0f, 0f, 0f), new Vector3(2.65f, 0.62f, 0.055f)), plateMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "LoadingTrack", root.transform, new Vector3(0f, -0.14f, -0.04f), new Vector3(2.10f, 0.075f, 0.045f)), trackMat);
        var fill = CreatePrim(PrimitiveType.Cube, "LoadingFill", root.transform, new Vector3(0f, -0.14f, -0.085f), new Vector3(2.02f, 0.052f, 0.055f));
        ApplyMat(fill, fillMat);

        TextMeshPro loadingText = CreateText("LoadingText", root.transform, "LOADING", new Vector3(0f, 0.12f, -0.08f), 7f, NeonGreen);
        var loadingLight = CreatePointLight("LoadingPulseLight", root.transform, new Vector3(0f, 0.08f, -0.45f), NeonGreen, 0.8f, 3.4f);
        ParticleSystem particles = CreateSteamParticles("LoadingScanParticles", root.transform, new Vector3(0f, -0.1f, -0.2f));

        var controller = root.AddComponent<LoadingScreenController>();
        SetObject(controller, "progressBarFill", fill.transform);
        SetObject(controller, "loadingText", loadingText);
        SetObject(controller, "loadingLight", loadingLight);
        SetObject(controller, "loadingParticles", particles);
        return controller;
    }

    static void CreateTransitionRuntime(LoadingScreenController loading)
    {
        var root = new GameObject("SceneTransitionRuntime");
        if (Application.isPlaying)
        {
            Object.DontDestroyOnLoad(root);
        }
        root.AddComponent<VRFadeController>();
        var manager = root.AddComponent<SceneTransitionManager>();
        SetObject(manager, "loadingScreen", loading);
        SetString(manager, "loadingLabel", "PRESSURIZING AIRLOCK");
    }

    static void CreateAudioManager()
    {
        var go = new GameObject("AudioManager");
        var audioMgr = go.AddComponent<AudioManager>();

        var audioMgrSO = new SerializedObject(audioMgr);
        audioMgrSO.FindProperty("uiHoverClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_hover1.wav");
        audioMgrSO.FindProperty("uiClickClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_click_confirm1.wav");
        audioMgrSO.FindProperty("uiErrorClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_error1.wav");
        audioMgrSO.FindProperty("uiTypingClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_typing1.wav");
        audioMgrSO.FindProperty("uiBootClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_boot.wav");
        audioMgrSO.FindProperty("menuThemeClip").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/NewTrack1.mp3");
        audioMgrSO.FindProperty("menuThemeVolume").floatValue = 0.62f;
        audioMgrSO.FindProperty("playMenuThemeOnMenuScene").boolValue = true;
        audioMgrSO.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateSplashSequenceRoot(HangarDoor exitDoor, GameObject logoRoot, Light[] splashLights, ParticleSystem ambientParticles, CanvasGroup devSplashGroup)
    {
        var go = new GameObject("SplashSequenceRoot");
        var sequence = go.AddComponent<SplashSequence>();
        var musicSource = go.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.7f;

        SetObject(sequence, "devSplashGroup", devSplashGroup);
        SetObject(sequence, "exitDoor", exitDoor);
        SetString(sequence, "nextScene", "MainMenu");
        SetBool(sequence, "skipInEditor", true);
        SetFloat(sequence, "titleHoldDuration", 1.7f);
        SetFloat(sequence, "logoDuration", 1.25f);
        SetObject(sequence, "logoRoot", logoRoot.transform);
        SetObjectArray(sequence, "splashLights", splashLights);
        SetObject(sequence, "ambientParticles", ambientParticles);
        SetObjectArray(sequence, "subtitleTexts", logoRoot.GetComponentsInChildren<TextMeshPro>());
        SetObject(sequence, "musicSource", musicSource);
        SetObject(sequence, "introMusic", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_boot.wav"));
    }

    static void SetBuildSettingsOrder()
    {
        string[] orderedPaths = { SplashScenePath, MainMenuScenePath, GameScenePath };
        var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        existing.RemoveAll(s => orderedPaths.Contains(s.path));

        var ordered = new List<EditorBuildSettingsScene>();
        foreach (string path in orderedPaths)
        {
            if (System.IO.File.Exists(path))
                ordered.Add(new EditorBuildSettingsScene(path, true));
        }

        ordered.AddRange(existing);
        EditorBuildSettings.scenes = ordered.ToArray();
    }

    static GameObject CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null)
            go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        return go;
    }

    // Returns TextMeshPro (3D world-space). fontSize is in TMP "points" where ~0.1 pt = 1 world-unit.
    // Typical values: 16 = large logo, 7 = subtitle, 5 = hint. Tune after scene rebuild.
    static TextMeshPro CreateText(string name, Transform parent, string text, Vector3 localPos, float fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.alpha     = 0f; // faded in by SplashSequence

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath)
                          ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPathTMPRes)
                          ?? TMP_Settings.defaultFontAsset;
        if (font != null) tmp.font = font;

        return tmp;
    }

    static ParticleSystem CreateBurstParticles(string name, Transform parent, Vector3 localPos, short count, float speed, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 1.4f;
        main.startSpeed = speed;
        main.startSize = 0.055f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 28f;
        shape.radius = 0.25f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = BuildParticleGradient(color, new Color(color.r, color.g, color.b, 0f));
        return ps;
    }

    static ParticleSystem CreateSteamParticles(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 1.2f;
        main.startSpeed = 0.55f;
        main.startSize = 0.035f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 18f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 0.08f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = BuildParticleGradient(new Color(0.46f, 1f, 0.76f, 0.28f), new Color(0.06f, 0.24f, 0.18f, 0f));
        return ps;
    }

    static ParticleSystem.MinMaxGradient BuildParticleGradient(Color start, Color end)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(start.a, 0f), new GradientAlphaKey(end.a, 1f) });
        return new ParticleSystem.MinMaxGradient(gradient);
    }

    static void ApplyMat(GameObject go, Material mat)
    {
        var renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.sharedMaterial = mat;
    }

    static Material MakeLitMaterial(Color albedo, float metallic = 0f, float smoothness = 0.5f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        var mat = new Material(shader);
        mat.color = albedo;
        mat.SetColor("_BaseColor", albedo);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    static Material MakeEmissiveMaterial(Color albedo, Color emission, float metallic = 0f, float smoothness = 0.5f)
    {
        var mat = MakeLitMaterial(albedo, metallic, smoothness);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        return mat;
    }

    static Light CreatePointLight(string name, Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        if (parent != null)
            go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        return light;
    }

    static void SetObject(Object target, string propertyName, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetObjectArray(Object target, string propertyName, Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetBool(Object target, string propertyName, bool value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string propertyName, float value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetString(Object target, string propertyName, string value)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
