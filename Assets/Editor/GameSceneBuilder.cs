using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

public static class GameSceneBuilder
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string FontAssetPath = "Assets/Fonts/Orbitron-Regular SDF.asset";

    static readonly Color NeonGreen = new Color(0.00f, 1.00f, 0.53f, 1f);
    static readonly Color DarkMetal = new Color(0.04f, 0.04f, 0.05f, 1f);

    [MenuItem("StalkPit/Build Game Scene")]
    public static void BuildGameScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupEnvironment();
        var mapGen = CreateMapGenerator();
        var (playerRoot, desktopCam, vrRoot, desktopRoot) = CreateRigs();
        
        // Setup prefabs/pickups templates
        var terminal = CreateTerminalPrefab();
        var o2 = CreatePickupPrefab("O2_Pickup", new Color(0f, 1f, 0.42f), SurvivalPickup.PickupType.Oxygen, 30f);
        var hp = CreatePickupPrefab("HP_Pickup", new Color(1f, 0.1f, 0.2f), SurvivalPickup.PickupType.Health, 25f);
        var scrap = CreatePickupPrefab("Scrap_Pickup", new Color(1f, 0.85f, 0f), SurvivalPickup.PickupType.Scrap, 5f);

        CreateVitalsHUD(desktopCam.transform, vrRoot.transform);

        // Setup GameSceneManager
        var gameMgrGO = new GameObject("GameSceneManager");
        var gameMgr = gameMgrGO.AddComponent<GameSceneManager>();
        var so = new SerializedObject(gameMgr);
        so.FindProperty("mapGenerator").objectReferenceValue = mapGen;
        so.FindProperty("playerRigRoot").objectReferenceValue = playerRoot.transform;
        so.FindProperty("terminalPrefab").objectReferenceValue = terminal;
        so.FindProperty("o2PickupPrefab").objectReferenceValue = o2;
        so.FindProperty("healthPickupPrefab").objectReferenceValue = hp;
        so.FindProperty("scrapPickupPrefab").objectReferenceValue = scrap;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[GameSceneBuilder] Built SampleScene at " + ScenePath);
    }

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.01f, 0.015f, 0.012f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.005f, 0.01f, 0.008f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.09f;
        RenderSettings.skybox = null;

        var dirGO = new GameObject("CeilingLight");
        var dir = dirGO.AddComponent<Light>();
        dir.type = LightType.Directional;
        dir.color = new Color(0.12f, 0.16f, 0.14f);
        dir.intensity = 0.15f;
        dirGO.transform.rotation = Quaternion.Euler(65f, 0f, 0f);
    }

    static MapGenerator CreateMapGenerator()
    {
        var go = new GameObject("MapGenerator");
        var gen = go.AddComponent<MapGenerator>();
        return gen;
    }

    static (GameObject root, Camera desktopCam, GameObject vrRoot, GameObject desktopRoot) CreateRigs()
    {
        var root = new GameObject("PlayerRigRoot");

        // Survival System on the root
        root.AddComponent<SurvivalSystem>();

        // Desktop Rig
        var desktopRoot = new GameObject("Desktop Rig Root");
        desktopRoot.transform.SetParent(root.transform, false);

        var camGO = new GameObject("Desktop Camera");
        camGO.transform.SetParent(desktopRoot.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.01f;
        cam.fieldOfView = 78f;
        cam.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();

        // Mouse look and movement
        camGO.AddComponent<MenuDesktopMouseLook>();
        
        var controller = desktopRoot.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.4f;

        var move = desktopRoot.AddComponent<CockpitDesktopMove>();
        var moveSO = new SerializedObject(move);
        moveSO.FindProperty("cam").objectReferenceValue = cam;
        moveSO.ApplyModifiedPropertiesWithoutUndo();

        // VR Rig
        var vrRoot = new GameObject("VR Rig Root");
        vrRoot.transform.SetParent(root.transform, false);
        vrRoot.SetActive(false);

        var xrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.4.1/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";
        var xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(xrOriginPrefabPath);
        if (xrOriginPrefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(xrOriginPrefab, vrRoot.transform);
            inst.name = "XR Origin Hands (XR Rig)";
        }
        else
        {
            new GameObject("[ XR Origin ]").transform.SetParent(vrRoot.transform);
        }

        // Hybrid manager
        var hybrid = root.AddComponent<HybridInitializationManager>();
        var hybridSO = new SerializedObject(hybrid);
        hybridSO.FindProperty("vrRigRoot").objectReferenceValue = vrRoot;
        hybridSO.FindProperty("desktopRigRoot").objectReferenceValue = desktopRoot;
        hybridSO.FindProperty("desktopCamera").objectReferenceValue = cam;
        hybridSO.ApplyModifiedPropertiesWithoutUndo();

        return (root, cam, vrRoot, desktopRoot);
    }

    static GameObject CreateTerminalPrefab()
    {
        var root = new GameObject("Terminal_Template");
        root.transform.position = new Vector3(0f, -100f, 0f); // Hidden offscreen

        // Base console geometry
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.8f, 1.2f, 0.4f);
        SetMeshColor(body, new Color(0.08f, 0.08f, 0.09f));

        var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.SetParent(root.transform, false);
        screen.transform.localPosition = new Vector3(0f, 0.4f, -0.21f);
        screen.transform.localScale = new Vector3(0.6f, 0.4f, 0.02f);
        SetMeshEmissive(screen, new Color(0f, 0.1f, 0.05f), NeonGreen * 0.4f);

        // Terminal script
        var terminal = root.AddComponent<EnvironmentTerminal>();

        // Worldspace canvas on screen
        var canvasGO = new GameObject("ScreenCanvas", typeof(RectTransform));
        canvasGO.transform.SetParent(root.transform, false);
        canvasGO.transform.localPosition = new Vector3(0f, 0.4f, -0.23f);
        canvasGO.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
        
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 400f);

        var txtGO = new GameObject("StatusText", typeof(RectTransform));
        txtGO.transform.SetParent(canvasGO.transform, false);
        var txt = txtGO.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 24;
        txt.color = NeonGreen;
        txt.alignment = TextAlignmentOptions.Center;
        txt.text = "// AIRLOCK CONTROL TERMINAL\nSTATUS: ONLINE";
        var txtRT = txt.rectTransform;
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font != null) txt.font = font;

        var termSO = new SerializedObject(terminal);
        termSO.FindProperty("statusText").objectReferenceValue = txt;
        termSO.ApplyModifiedPropertiesWithoutUndo();

        return root;
    }

    static GameObject CreatePickupPrefab(string name, Color emitColor, SurvivalPickup.PickupType type, float value)
    {
        var root = new GameObject(name + "_Template");
        root.transform.position = new Vector3(0f, -100f, 0f);

        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.transform.SetParent(root.transform, false);
        sphere.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
        SetMeshEmissive(sphere, new Color(0.05f, 0.05f, 0.05f), emitColor * 1.5f);

        var lightGO = new GameObject("GlowLight");
        lightGO.transform.SetParent(root.transform, false);
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = emitColor;
        light.range = 1.5f;
        light.intensity = 0.8f;

        var pickup = root.AddComponent<SurvivalPickup>();
        var so = new SerializedObject(pickup);
        so.FindProperty("type").intValue = (int)type;
        so.FindProperty("value").floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;

        return root;
    }

    static void CreateVitalsHUD(Transform desktopCamera, Transform vrCamera)
    {
        // Desktop Screen HUD (overlay)
        var canvasGO = new GameObject("DesktopVitalsHUD", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        var rt = canvasGO.GetComponent<RectTransform>();

        // Text & bar indicators
        var infoPanel = new GameObject("InfoPanel", typeof(RectTransform));
        infoPanel.transform.SetParent(canvasGO.transform, false);
        var ipRT = (RectTransform)infoPanel.transform;
        ipRT.anchorMin = new Vector2(0f, 0f);
        ipRT.anchorMax = new Vector2(0.3f, 0.15f);
        ipRT.offsetMin = new Vector2(20f, 20f);
        ipRT.offsetMax = Vector2.zero;

        var bg = infoPanel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.65f);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        var hpGO = new GameObject("HP_Text", typeof(RectTransform));
        hpGO.transform.SetParent(infoPanel.transform, false);
        var hpTxt = hpGO.AddComponent<TextMeshProUGUI>();
        hpTxt.fontSize = 20;
        hpTxt.color = new Color(1f, 0.1f, 0.2f);
        hpTxt.text = "HP: 100%";
        if (font != null) hpTxt.font = font;
        var hpRT = hpTxt.rectTransform;
        hpRT.anchorMin = new Vector2(0.05f, 0.6f);
        hpRT.anchorMax = new Vector2(0.95f, 0.9f);
        hpRT.offsetMin = Vector2.zero;
        hpRT.offsetMax = Vector2.zero;

        var o2GO = new GameObject("O2_Text", typeof(RectTransform));
        o2GO.transform.SetParent(infoPanel.transform, false);
        var o2Txt = o2GO.AddComponent<TextMeshProUGUI>();
        o2Txt.fontSize = 20;
        o2Txt.color = NeonGreen;
        o2Txt.text = "O2: 100%";
        if (font != null) o2Txt.font = font;
        var o2RT = o2Txt.rectTransform;
        o2RT.anchorMin = new Vector2(0.05f, 0.35f);
        o2RT.anchorMax = new Vector2(0.95f, 0.6f);
        o2RT.offsetMin = Vector2.zero;
        o2RT.offsetMax = Vector2.zero;

        var scrapGO = new GameObject("Scrap_Text", typeof(RectTransform));
        scrapGO.transform.SetParent(infoPanel.transform, false);
        var scrapTxt = scrapGO.AddComponent<TextMeshProUGUI>();
        scrapTxt.fontSize = 20;
        scrapTxt.color = new Color(1f, 0.85f, 0f);
        scrapTxt.text = "SCRAP: 0";
        if (font != null) scrapTxt.font = font;
        var scrapRT = scrapTxt.rectTransform;
        scrapRT.anchorMin = new Vector2(0.05f, 0.1f);
        scrapRT.anchorMax = new Vector2(0.95f, 0.35f);
        scrapRT.offsetMin = Vector2.zero;
        scrapRT.offsetMax = Vector2.zero;

        var wristDisplay = canvasGO.AddComponent<WristDisplay>();
        var wdSO = new SerializedObject(wristDisplay);
        wdSO.FindProperty("healthText").objectReferenceValue = hpTxt;
        wdSO.FindProperty("o2Text").objectReferenceValue = o2Txt;
        wdSO.FindProperty("scrapText").objectReferenceValue = scrapTxt;
        wdSO.FindProperty("isDesktopHud").boolValue = true;
        wdSO.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetMeshColor(GameObject go, Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void SetMeshEmissive(GameObject go, Color baseColor, Color emission)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = baseColor;
        mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }
}
