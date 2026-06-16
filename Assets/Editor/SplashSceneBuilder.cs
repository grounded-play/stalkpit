using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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

    [MenuItem("StalkPit/Build Splash Scene")]
    public static void BuildSplashScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, SplashScenePath);

        SetupRenderSettings();
        CreateEnvironment();
        DoorRig doorRig = CreateHangarDoor("HangarDoor_Entry", new Vector3(0f, 3f, 4f), false, false);
        GameObject logoRoot = CreateLogoAssembly();
        Light[] ambientLights = CreateLighting();
        ParticleSystem ambientDust = CreateAmbientDust();
        CreateCamera();
        LoadingScreenController loading = CreateLoadingRig();
        CreateTransitionRuntime(loading);
        CreateSplashSequenceRoot(doorRig.door, logoRoot, ambientLights, ambientDust);

        EditorSceneManager.SaveScene(scene, SplashScenePath);
        SetBuildSettingsOrder();
        AssetDatabase.Refresh();
        Debug.Log("[SplashSceneBuilder] Built VR-first Splash scene and build-settings order.");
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
        Material wallMat = MakeLitMaterial(DarkMetal, 0.55f, 0.42f);
        Material floorMat = MakeLitMaterial(new Color(0.025f, 0.028f, 0.032f, 1f), 0.72f, 0.32f);
        Material trimMat = MakeEmissiveMaterial(new Color(0f, 0.08f, 0.04f, 1f), NeonGreen * 1.6f);

        ApplyMat(CreatePrim(PrimitiveType.Cube, "Floor", envRoot.transform, new Vector3(0f, -0.02f, 0f), new Vector3(8f, 0.04f, 12f)), floorMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "Ceiling", envRoot.transform, new Vector3(0f, 5.2f, 0f), new Vector3(8f, 0.08f, 12f)), wallMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "Wall_Left", envRoot.transform, new Vector3(-4f, 2.6f, 0f), new Vector3(0.12f, 5.2f, 12f)), wallMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "Wall_Right", envRoot.transform, new Vector3(4f, 2.6f, 0f), new Vector3(0.12f, 5.2f, 12f)), wallMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "Wall_Back", envRoot.transform, new Vector3(0f, 2.6f, -6f), new Vector3(8f, 5.2f, 0.12f)), wallMat);

        for (int i = -1; i <= 1; i += 2)
        {
            ApplyMat(CreatePrim(PrimitiveType.Cube, "FloorRunway_" + i, envRoot.transform, new Vector3(i * 1.55f, 0.015f, -0.6f), new Vector3(0.035f, 0.018f, 9.4f)), trimMat);
            ApplyMat(CreatePrim(PrimitiveType.Cube, "WallTrim_" + i, envRoot.transform, new Vector3(i * 3.92f, 2.1f, -0.4f), new Vector3(0.018f, 0.045f, 9.0f)), trimMat);
        }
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
        ApplyMat(panelL, panelMat);
        ApplyMat(panelR, panelMat);

        var glowL = CreatePrim(PrimitiveType.Cube, "GlowStrip_Left", doorRoot.transform, new Vector3(-2.92f, 0f, -0.19f), new Vector3(0.045f, 5.45f, 0.026f));
        var glowR = CreatePrim(PrimitiveType.Cube, "GlowStrip_Right", doorRoot.transform, new Vector3(2.92f, 0f, -0.19f), new Vector3(0.045f, 5.45f, 0.026f));
        var seam = CreatePrim(PrimitiveType.Cube, "CenterSeal", doorRoot.transform, new Vector3(0f, 0f, -0.205f), new Vector3(0.035f, 5.6f, 0.035f));
        ApplyMat(glowL, glowMat);
        ApplyMat(glowR, glowMat);
        ApplyMat(seam, glowMat);

        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Top", doorRoot.transform, new Vector3(0f, 2.98f, 0f), new Vector3(6.25f, 0.28f, 0.44f)), frameMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Left", doorRoot.transform, new Vector3(-3.08f, 0f, 0f), new Vector3(0.18f, 5.95f, 0.44f)), frameMat);
        ApplyMat(CreatePrim(PrimitiveType.Cube, "DoorFrame_Right", doorRoot.transform, new Vector3(3.08f, 0f, 0f), new Vector3(0.18f, 5.95f, 0.44f)), frameMat);

        Light lightL = CreatePointLight("DoorLight_Left", doorRoot.transform, new Vector3(-2.2f, 0.8f, -0.55f), NeonGreen, 0.65f, 4.2f);
        Light lightR = CreatePointLight("DoorLight_Right", doorRoot.transform, new Vector3(2.2f, 0.8f, -0.55f), NeonGreen, 0.65f, 4.2f);
        Light backlight = CreatePointLight("DoorBacklight", doorRoot.transform, new Vector3(0f, 1.2f, 0.75f), NeonCyan, 0.55f, 5.5f);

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

        CreateText("StalkPit_Text", logoRoot.transform, "STALKPIT", new Vector3(0f, -1.46f, 0f), 48, NeonGreen);
        CreateText("Subtitle_Text", logoRoot.transform, "VR COMMAND SYSTEM", new Vector3(0f, -2.0f, 0f), 22, new Color(0.62f, 1f, 0.72f, 1f));
        CreateText("LoadingHint_Text", logoRoot.transform, "HUNKER BUNKER AIRLOCK ONLINE", new Vector3(0f, -2.38f, 0f), 16, new Color(0.34f, 0.95f, 1f, 1f));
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

        TextMesh loadingText = CreateText("LoadingText", root.transform, "LOADING", new Vector3(0f, 0.12f, -0.08f), 22, NeonGreen);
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

    static void CreateSplashSequenceRoot(HangarDoor exitDoor, GameObject logoRoot, Light[] splashLights, ParticleSystem ambientParticles)
    {
        var go = new GameObject("SplashSequenceRoot");
        var sequence = go.AddComponent<SplashSequence>();
        var musicSource = go.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.7f;

        SetObject(sequence, "exitDoor", exitDoor);
        SetString(sequence, "nextScene", "MainMenu");
        SetFloat(sequence, "titleHoldDuration", 1.7f);
        SetFloat(sequence, "logoDuration", 1.25f);
        SetObject(sequence, "logoRoot", logoRoot.transform);
        SetObjectArray(sequence, "splashLights", splashLights);
        SetObject(sequence, "ambientParticles", ambientParticles);
        SetObjectArray(sequence, "subtitleTexts", logoRoot.GetComponentsInChildren<TextMesh>());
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

    static TextMesh CreateText(string name, Transform parent, string text, Vector3 localPos, int fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = fontSize;
        tm.color = color;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        return tm;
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
