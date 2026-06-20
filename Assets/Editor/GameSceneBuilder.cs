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

    // Command table world position — dungeon generates at far offset so it doesn't collide
    static readonly Vector3 TablePos   = new Vector3(0f,    0f, 0f);
    static readonly Vector3 DungeonOffset = new Vector3(40f, 0f, 0f);
    const string GamePostProcessPath = "Assets/Settings/GamePostProcess.asset";

    [MenuItem("StalkPit/Build Game Scene")]
    public static void BuildGameScene()
    {
        MaterialLibrary.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupEnvironment();

        var mapGen = CreateMapGenerator(DungeonOffset);
        CreateEnemySpawner(mapGen);
        var (commandTable, tacticalDisplay, orderCtrl) = CreateCommandTable(mapGen);
        var (playerRoot, desktopCam, vrRoot, desktopRoot) = CreateRigs(TablePos, commandTable, mapGen);

        // Pickup templates (stored off-screen, instantiated at runtime by GameSceneManager)
        var terminal = CreateTerminalPrefab();
        var o2Generator = CreateO2GeneratorPrefab();
        var o2    = CreatePickupPrefab("O2_Pickup",    new Color(0f, 1f,    0.42f), SurvivalPickup.PickupType.Oxygen, 30f);
        var hp    = CreatePickupPrefab("HP_Pickup",    new Color(1f, 0.1f,  0.2f),  SurvivalPickup.PickupType.Health, 25f);
        var scrap = CreatePickupPrefab("Scrap_Pickup", new Color(1f, 0.85f, 0f),    SurvivalPickup.PickupType.Scrap,  5f);

        var (statusText, hpBarFill, o2BarFill, countdownOverlay, countdownText, summaryOverlay, summaryTypewriterText, summaryRatingText, summaryRetryBtn, summaryQuitBtn) = CreateVitalsHUD(desktopCam.transform, vrRoot.transform, mapGen);

        // Wire OrderController to display + camera
        var ctrlSO = new SerializedObject(orderCtrl);
        ctrlSO.FindProperty("tacticalDisplay").objectReferenceValue = tacticalDisplay;
        ctrlSO.FindProperty("commandCamera").objectReferenceValue   = desktopCam;
        ctrlSO.FindProperty("statusText").objectReferenceValue      = statusText;
        ctrlSO.ApplyModifiedPropertiesWithoutUndo();

        // GameSceneManager
        var gameMgrGO = new GameObject("GameSceneManager");
        var gameMgr   = gameMgrGO.AddComponent<GameSceneManager>();
        var so = new SerializedObject(gameMgr);
        so.FindProperty("mapGenerator").objectReferenceValue   = mapGen;
        so.FindProperty("playerRigRoot").objectReferenceValue  = playerRoot.transform;
        so.FindProperty("terminalPrefab").objectReferenceValue = terminal;
        so.FindProperty("o2GeneratorPrefab").objectReferenceValue = o2Generator;
        so.FindProperty("o2PickupPrefab").objectReferenceValue = o2;
        so.FindProperty("healthPickupPrefab").objectReferenceValue = hp;
        so.FindProperty("scrapPickupPrefab").objectReferenceValue  = scrap;
        so.FindProperty("countdownOverlay").objectReferenceValue = countdownOverlay;
        so.FindProperty("countdownText").objectReferenceValue = countdownText;
        so.FindProperty("summaryOverlay").objectReferenceValue = summaryOverlay;
        so.FindProperty("summaryTypewriterText").objectReferenceValue = summaryTypewriterText;
        so.FindProperty("summaryRatingText").objectReferenceValue = summaryRatingText;
        so.FindProperty("summaryRetryBtn").objectReferenceValue = summaryRetryBtn;
        so.FindProperty("summaryQuitBtn").objectReferenceValue = summaryQuitBtn;
        so.ApplyModifiedPropertiesWithoutUndo();

        SpawnDungeonSetpieces(DungeonOffset);
        CreateGamePostProcessVolume();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSceneBuilder] Built SampleScene at " + ScenePath);
    }

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode  = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.02f, 0.03f, 0.025f);
        RenderSettings.fog          = true;
        RenderSettings.fogColor     = new Color(0.005f, 0.01f, 0.008f);
        RenderSettings.fogMode      = FogMode.Exponential;
        RenderSettings.fogDensity   = 0.06f;
        RenderSettings.skybox       = null;

        var dirGO = new GameObject("SceneDirectional");
        var dir   = dirGO.AddComponent<Light>();
        dir.type      = LightType.Directional;
        dir.color     = new Color(0.3f, 0.42f, 0.38f);
        dir.intensity = 0.22f;
        dirGO.transform.rotation = Quaternion.Euler(52f, -15f, 0f);

        // Command room floor & walls
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "CommandFloor";
        floor.transform.position = new Vector3(0f, 0f, 0f);
        floor.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
        SetMeshColor(floor, new Color(0.02f, 0.02f, 0.025f));

        // Back wall (north)
        BuildWallPlane("WallNorth", new Vector3(0f, 1.5f, 3f),  new Vector3(6f, 3f, 0.12f));
        BuildWallPlane("WallSouth", new Vector3(0f, 1.5f, -3f), new Vector3(6f, 3f, 0.12f));
        BuildWallPlane("WallEast",  new Vector3(3f, 1.5f,  0f), new Vector3(0.12f, 3f, 6f));
        BuildWallPlane("WallWest",  new Vector3(-3f, 1.5f, 0f), new Vector3(0.12f, 3f, 6f));

        // Perimeter fills — raised above floor so falloff is gradual, not a surface hotspot
        AddPointLight("FloorEdgeL",  new Vector3(-2.8f, 0.55f,  0f),    new Color(0f, 0.9f, 0.48f), 0.28f, 5.5f);
        AddPointLight("FloorEdgeR",  new Vector3( 2.8f, 0.55f,  0f),    new Color(0f, 0.9f, 0.48f), 0.28f, 5.5f);
        AddPointLight("FloorEdgeF",  new Vector3(0f,    0.55f,  2.8f),   new Color(0f, 0.55f, 0.88f), 0.22f, 5.5f);
        AddPointLight("FloorEdgeB",  new Vector3(0f,    0.55f, -2.8f),   new Color(0f, 0.55f, 0.88f), 0.22f, 5.5f);
        // Holographic table — raised, lower intensity, wider range
        AddPointLight("TableGlow",   new Vector3(0f,    1.25f,  0f),     new Color(0f, 0.9f, 0.48f), 0.70f, 3.2f);
        // Dark ambient fills — prevent pitch-black dead zones between emissive trim strips
        AddPointLight("RoomFill_NW", new Vector3(-1.5f, 1.5f, -1.5f), new Color(0.04f, 0.08f, 0.10f), 0.45f, 6.0f);
        AddPointLight("RoomFill_NE", new Vector3( 1.5f, 1.5f, -1.5f), new Color(0.04f, 0.08f, 0.10f), 0.45f, 6.0f);
        AddPointLight("RoomFill_SW", new Vector3(-1.5f, 1.5f,  1.5f), new Color(0.04f, 0.08f, 0.10f), 0.45f, 6.0f);
        AddPointLight("RoomFill_SE", new Vector3( 1.5f, 1.5f,  1.5f), new Color(0.04f, 0.08f, 0.10f), 0.45f, 6.0f);

        ApplyGamePBRMaterials();
        CreateCommandRoomDetails();
    }

    static void BuildWallPlane(string name, Vector3 pos, Vector3 scale)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name;
        w.transform.position   = pos;
        w.transform.localScale = scale;
        SetMeshColor(w, new Color(0.035f, 0.035f, 0.042f));
    }

    static void AddPointLight(string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go    = new GameObject(name);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type      = LightType.Point;
        l.color     = color;
        l.intensity = intensity;
        l.range     = range;
        l.shadows   = LightShadows.None;
    }

    static MapGenerator CreateMapGenerator(Vector3 offset)
    {
        var go  = new GameObject("MapGenerator");
        go.transform.position = offset;
        var gen = go.AddComponent<MapGenerator>();

        // Assign PBR materials from library — MapGenerator will tile-apply these to room geometry
        var genSO = new SerializedObject(gen);
        genSO.FindProperty("cellSize").floatValue    = 6f;
        genSO.FindProperty("wallHeight").floatValue  = 3.5f;
        genSO.FindProperty("wallMaterial").objectReferenceValue  = MaterialLibrary.Get("Mat_WallPanel");
        genSO.FindProperty("floorMaterial").objectReferenceValue = MaterialLibrary.Get("Mat_Floor");
        genSO.ApplyModifiedPropertiesWithoutUndo();

        return gen;
    }

    static EnemySpawner CreateEnemySpawner(MapGenerator mapGen)
    {
        var go = new GameObject("EnemySpawner");
        var spawner = go.AddComponent<EnemySpawner>();
        var so = new SerializedObject(spawner);
        so.FindProperty("mapGenerator").objectReferenceValue = mapGen;
        so.ApplyModifiedPropertiesWithoutUndo();
        return spawner;
    }

    static (GameObject table, TacticalMapDisplay display, OrderController ctrl) CreateCommandTable(MapGenerator mapGen)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        var root = new GameObject("CommandTable");
        root.transform.position = TablePos;

        // ── Physical table body ──
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "TableBody";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        body.transform.localScale    = new Vector3(1.10f, 0.055f, 1.10f);
        SetMeshEmissive(body, new Color(0.04f, 0.05f, 0.06f), new Color(0f, 0.15f, 0.08f));

        // Table legs (4 corners)
        float[] lx = { -0.5f,  0.5f, -0.5f,  0.5f };
        float[] lz = { -0.5f, -0.5f,  0.5f,  0.5f };
        for (int i = 0; i < 4; i++)
        {
            var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = $"TableLeg{i}";
            leg.transform.SetParent(root.transform, false);
            leg.transform.localPosition = new Vector3(lx[i], 0.345f, lz[i]);
            leg.transform.localScale    = new Vector3(0.05f, 0.69f, 0.05f);
            SetMeshColor(leg, new Color(0.06f, 0.07f, 0.08f));
        }

        // ── Holographic display surface above table top ──
        var holoSurfGO = new GameObject("HoloSurface");
        holoSurfGO.transform.SetParent(root.transform, false);
        holoSurfGO.transform.localPosition = new Vector3(0f, 0.755f, 0f);

        var display = holoSurfGO.AddComponent<TacticalMapDisplay>();
        var dispSO  = new SerializedObject(display);
        dispSO.FindProperty("mapGenerator").objectReferenceValue = mapGen;
        dispSO.ApplyModifiedPropertiesWithoutUndo();

        // Subtle holographic glow quad (backdrop behind tiles)
        var backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
        backdrop.name = "HoloBackdrop";
        Object.DestroyImmediate(backdrop.GetComponent<Collider>());
        backdrop.transform.SetParent(holoSurfGO.transform, false);
        backdrop.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        backdrop.transform.localScale    = new Vector3(0.80f, 0.80f, 1f);
        backdrop.transform.localPosition = new Vector3(0f, 0f, 0f);
        var backdropMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        backdropMat.color = new Color(0f, 0.08f, 0.05f, 1f);
        backdrop.GetComponent<MeshRenderer>().sharedMaterial = backdropMat;

        // ── Crew tokens on the table surface ──
        CreateCrewToken(root.transform, CrewToken.UnitType.Scout,
            new Vector3(-0.22f, 0.77f, -0.22f),
            "Assets/Art/UI/Characters/Scout.full.jpeg");
        CreateCrewToken(root.transform, CrewToken.UnitType.Engineer,
            new Vector3( 0f,    0.77f, -0.22f),
            "Assets/Art/UI/Characters/Eng.Full.jpeg");
        CreateCrewToken(root.transform, CrewToken.UnitType.Tank,
            new Vector3( 0.22f, 0.77f, -0.22f),
            "Assets/Art/UI/Characters/Tank.full.jpeg");

        // ── OrderController ──
        var ctrl = root.AddComponent<OrderController>();

        // ── Status display — small screen on table edge ──
        var statusGO = new GameObject("StatusPanel", typeof(RectTransform));
        statusGO.transform.SetParent(root.transform, false);
        statusGO.transform.localPosition = new Vector3(0f, 0.78f, -0.62f);
        statusGO.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        statusGO.transform.localScale    = new Vector3(0.0012f, 0.0012f, 0.001f);

        var statusCanvas = statusGO.AddComponent<Canvas>();
        statusCanvas.renderMode = RenderMode.WorldSpace;
        var statusRT    = statusGO.GetComponent<RectTransform>();
        statusRT.sizeDelta = new Vector2(500f, 130f);

        var statusBG = new GameObject("BG", typeof(RectTransform));
        statusBG.transform.SetParent(statusGO.transform, false);
        var bgImg = statusBG.AddComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.72f);
        FillParent(statusBG.GetComponent<RectTransform>());

        var statusTxtGO = new GameObject("StatusText", typeof(RectTransform));
        statusTxtGO.transform.SetParent(statusGO.transform, false);
        var statusTmp = statusTxtGO.AddComponent<TextMeshProUGUI>();
        statusTmp.text      = "SELECT OPERATIVE";
        statusTmp.font      = font;
        statusTmp.fontSize  = 26;
        statusTmp.color     = NeonGreen;
        statusTmp.alignment = TextAlignmentOptions.Center;
        FillParent(statusTmp.rectTransform);

        return (root, display, ctrl);
    }

    static void CreateCrewToken(Transform tableRoot, CrewToken.UnitType unitType, Vector3 localPos, string portraitPath)
    {
        var unitName = unitType.ToString();
        var root = new GameObject($"Token_{unitName}");
        root.transform.SetParent(tableRoot, false);
        root.transform.localPosition = localPos;

        // Cylinder base
        var baseMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseMesh.name = "Base";
        baseMesh.transform.SetParent(root.transform, false);
        baseMesh.transform.localScale = new Vector3(0.07f, 0.012f, 0.07f);
        var baseMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        baseMat.color = new Color(0.05f, 0.06f, 0.07f);
        baseMat.EnableKeyword("_EMISSION");
        baseMat.SetColor("_EmissionColor", Color.black);
        baseMesh.GetComponent<MeshRenderer>().sharedMaterial = baseMat;

        // Portrait quad above the base
        var portrait = GameObject.CreatePrimitive(PrimitiveType.Quad);
        portrait.name = "Portrait";
        portrait.transform.SetParent(root.transform, false);
        portrait.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        portrait.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        portrait.transform.localScale    = new Vector3(0.065f, 0.065f, 1f);

        var portraitTex = AssetDatabase.LoadAssetAtPath<Texture2D>(portraitPath);
        if (portraitTex != null)
        {
            var portraitMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            portraitMat.SetTexture("_BaseMap", portraitTex);
            portrait.GetComponent<MeshRenderer>().sharedMaterial = portraitMat;
        }
        else
        {
            Object.DestroyImmediate(portrait.GetComponent<Collider>());
        }

        // Selection glow light
        var glowGO = new GameObject("SelectGlow");
        glowGO.transform.SetParent(root.transform, false);
        glowGO.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        var glow = glowGO.AddComponent<Light>();
        glow.type      = LightType.Point;
        glow.color     = new Color(0f, 1f, 0.53f);
        glow.intensity = 0.5f;
        glow.range     = 0.3f;
        glow.shadows   = LightShadows.None;

        // Collider on root for raycasting
        var col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.055f;
        col.height = 0.03f;
        col.center = new Vector3(0f, 0.012f, 0f);

        // CrewToken component wired to children
        var token = root.AddComponent<CrewToken>();
        var tokenSO = new SerializedObject(token);
        tokenSO.FindProperty("unitType").intValue                    = (int)unitType;
        tokenSO.FindProperty("selectionGlow").objectReferenceValue   = glow;
        tokenSO.FindProperty("baseMesh").objectReferenceValue        = baseMesh.GetComponent<MeshRenderer>();
        tokenSO.ApplyModifiedPropertiesWithoutUndo();

        // Add VRGrabToken for VR hand interactions
        root.AddComponent<VRGrabToken>();
    }

    static void FillParent(RectTransform rt)
    {
        rt.anchorMin  = Vector2.zero;
        rt.anchorMax  = Vector2.one;
        rt.offsetMin  = Vector2.zero;
        rt.offsetMax  = Vector2.zero;
    }

    static (GameObject root, Camera desktopCam, GameObject vrRoot, GameObject desktopRoot) CreateRigs(Vector3 startPos, GameObject commandTable, MapGenerator mapGen)
    {
        var root = new GameObject("PlayerRigRoot");
        root.AddComponent<SurvivalSystem>();

        // ── Desktop Rig — FPS first-person, spawns in dungeon at runtime ──
        var desktopRoot = new GameObject("Desktop Rig Root");
        desktopRoot.transform.SetParent(root.transform, false);
        desktopRoot.transform.localPosition = Vector3.zero;

        // Camera at eye height, looking forward — FPSController drives yaw (desktopRoot)
        // and pitch (camGO local rotation) at runtime
        var camGO = new GameObject("Desktop Camera");
        camGO.transform.SetParent(desktopRoot.transform, false);
        camGO.transform.localPosition = new Vector3(0f, 1.75f, 0f);
        camGO.transform.localRotation = Quaternion.identity;

        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane   = 0.05f;
        cam.fieldOfView     = 75f;
        cam.tag             = "MainCamera";
        camGO.AddComponent<AudioListener>();

        var urpCamData = camGO.AddComponent<UniversalAdditionalCameraData>();
        urpCamData.renderPostProcessing = true;

        var controller = desktopRoot.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        var fps = desktopRoot.AddComponent<FPSController>();
        var fpsSO = new SerializedObject(fps);
        fpsSO.FindProperty("cameraAnchor").objectReferenceValue = camGO.transform;
        fpsSO.FindProperty("walkSpeed").floatValue              = 4.5f;
        fpsSO.FindProperty("sprintSpeed").floatValue            = 8.0f;
        fpsSO.FindProperty("sensitivity").floatValue            = 1.5f;
        fpsSO.ApplyModifiedPropertiesWithoutUndo();
        var desktopTracker = desktopRoot.AddComponent<PlayerRoomTracker>();
        var trackerSO = new SerializedObject(desktopTracker);
        trackerSO.FindProperty("mapGenerator").objectReferenceValue = mapGen;
        trackerSO.ApplyModifiedPropertiesWithoutUndo();


        // EventSystem for UI interactions
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // ── VR Rig ──
        var vrRoot = new GameObject("VR Rig Root");
        vrRoot.transform.SetParent(root.transform, false);
        vrRoot.SetActive(false);

        var xrPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.4.1/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";
        var xrPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(xrPrefabPath);
        GameObject inst = null;
        if (xrPrefab != null)
        {
            inst = (GameObject)PrefabUtility.InstantiatePrefab(xrPrefab, vrRoot.transform);
            inst.name = "XR Origin Hands (XR Rig)";
        }
        else
        {
            inst = new GameObject("[ XR Origin ]");
            inst.transform.SetParent(vrRoot.transform, false);
        }

        // Add VR Torso Body primitive mesh under VR Rig Root
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "VRPlayerBody";
        body.transform.SetParent(vrRoot.transform, false);
        body.transform.localScale = new Vector3(0.45f, 0.62f, 0.35f); // Torso-like flattened scale
        var col = body.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        var bodyMgr = body.AddComponent<VRBodyManager>();
        var bodySO = new SerializedObject(bodyMgr);
        if (inst != null)
        {
            var mainCam = inst.GetComponentInChildren<Camera>();
            if (mainCam != null)
            {
                bodySO.FindProperty("vrCamera").objectReferenceValue = mainCam.transform;
            }
        }
        bodySO.FindProperty("defaultSuitMat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_MetalDark.mat");
        bodySO.FindProperty("scoutSuitMat").objectReferenceValue    = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Suit_Scout.mat");
        bodySO.FindProperty("engineerSuitMat").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Suit_Engineer.mat");
        bodySO.FindProperty("tankSuitMat").objectReferenceValue     = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Suit_Tank.mat");
        bodySO.ApplyModifiedPropertiesWithoutUndo();

        // Add VRLocomotionManager for snap-turning and teleportation
        vrRoot.AddComponent<VRLocomotionManager>();

        var vrTracker = vrRoot.AddComponent<PlayerRoomTracker>();
        var vrTrackerSO = new SerializedObject(vrTracker);
        vrTrackerSO.FindProperty("mapGenerator").objectReferenceValue = mapGen;
        vrTrackerSO.ApplyModifiedPropertiesWithoutUndo();

        // GloveMaterialManager
        var gloveMgr = root.AddComponent<GloveMaterialManager>();
        var gloveSO  = new SerializedObject(gloveMgr);
        gloveSO.FindProperty("neutralMaterial").objectReferenceValue  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Neutral.mat");
        gloveSO.FindProperty("scoutMaterial").objectReferenceValue    = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Scout.mat");
        gloveSO.FindProperty("engineerMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Engineer.mat");
        gloveSO.FindProperty("tankMaterial").objectReferenceValue     = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Tank.mat");
        gloveSO.FindProperty("neutralInjuredMaterial").objectReferenceValue  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Neutral_Injured.mat");
        gloveSO.FindProperty("scoutInjuredMaterial").objectReferenceValue    = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Scout_Injured.mat");
        gloveSO.FindProperty("engineerInjuredMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Engineer_Injured.mat");
        gloveSO.FindProperty("tankInjuredMaterial").objectReferenceValue     = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Glove_Tank_Injured.mat");
        gloveSO.ApplyModifiedPropertiesWithoutUndo();

        // Hybrid init manager
        var hybrid   = root.AddComponent<HybridInitializationManager>();
        var hybridSO = new SerializedObject(hybrid);
        hybridSO.FindProperty("vrRigRoot").objectReferenceValue      = vrRoot;
        hybridSO.FindProperty("desktopRigRoot").objectReferenceValue = desktopRoot;
        hybridSO.FindProperty("desktopCamera").objectReferenceValue  = cam;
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

    static GameObject CreateO2GeneratorPrefab()
    {
        var root = new GameObject("O2_Generator_Template");
        root.transform.position = new Vector3(0f, -100f, 0f);

        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        basePlate.name = "BasePlate";
        basePlate.transform.SetParent(root.transform, false);
        basePlate.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        basePlate.transform.localScale = new Vector3(0.48f, 0.08f, 0.48f);
        SetMeshEmissive(basePlate, DarkMetal, new Color(0f, 0.12f, 0.06f));

        var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tank.name = "O2Tank";
        tank.transform.SetParent(root.transform, false);
        tank.transform.localPosition = new Vector3(0f, 0.58f, 0f);
        tank.transform.localScale = new Vector3(0.24f, 0.46f, 0.24f);
        SetMeshEmissive(tank, new Color(0.03f, 0.06f, 0.05f), new Color(0f, 0.25f, 0.12f));

        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "PressureCap";
        cap.transform.SetParent(root.transform, false);
        cap.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        cap.transform.localScale = new Vector3(0.32f, 0.18f, 0.32f);
        SetMeshEmissive(cap, new Color(0.04f, 0.07f, 0.06f), NeonGreen * 0.55f);

        var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.name = "StatusScreen";
        screen.transform.SetParent(root.transform, false);
        screen.transform.localPosition = new Vector3(0f, 0.56f, -0.255f);
        screen.transform.localScale = new Vector3(0.42f, 0.24f, 0.025f);
        SetMeshEmissive(screen, new Color(0f, 0.08f, 0.05f), NeonGreen * 0.45f);

        var barBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barBack.name = "RefillBarBack";
        barBack.transform.SetParent(root.transform, false);
        barBack.transform.localPosition = new Vector3(0f, 0.32f, -0.27f);
        barBack.transform.localScale = new Vector3(0.52f, 0.035f, 0.025f);
        SetMeshColor(barBack, new Color(0.01f, 0.015f, 0.012f));

        var barFill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barFill.name = "RefillBarFill";
        barFill.transform.SetParent(root.transform, false);
        barFill.transform.localPosition = new Vector3(0f, 0.32f, -0.292f);
        barFill.transform.localScale = new Vector3(0.48f, 0.025f, 0.03f);
        SetMeshEmissive(barFill, new Color(0f, 0.16f, 0.08f), NeonGreen * 1.4f);

        var labelCanvasGO = new GameObject("GeneratorLabelCanvas", typeof(RectTransform));
        labelCanvasGO.transform.SetParent(root.transform, false);
        labelCanvasGO.transform.localPosition = new Vector3(0f, 0.56f, -0.305f);
        labelCanvasGO.transform.localScale = Vector3.one * 0.00062f;
        var canvas = labelCanvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var canvasRT = labelCanvasGO.GetComponent<RectTransform>();
        canvasRT.sizeDelta = new Vector2(520f, 220f);

        var labelGO = new GameObject("GeneratorLabel", typeof(RectTransform));
        labelGO.transform.SetParent(labelCanvasGO.transform, false);
        var label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text = "O2 GENERATOR\nAUTO REFILL";
        label.fontSize = 34;
        label.color = NeonGreen;
        label.alignment = TextAlignmentOptions.Center;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font != null)
            label.font = font;
        FillParent(label.rectTransform);

        var lightGO = new GameObject("O2GeneratorGlow");
        lightGO.transform.SetParent(root.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        var glow = lightGO.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = NeonGreen;
        glow.range = 2.2f;
        glow.intensity = 0.85f;
        glow.shadows = LightShadows.None;

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.35f;
        trigger.center = new Vector3(0f, 0.55f, 0f);

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var station = root.AddComponent<O2RefillStation>();
        var stationSO = new SerializedObject(station);
        stationSO.FindProperty("refillDuration").floatValue = 2f;
        stationSO.FindProperty("statusLight").objectReferenceValue = glow;
        stationSO.FindProperty("refillBarFill").objectReferenceValue = barFill.transform;
        stationSO.ApplyModifiedPropertiesWithoutUndo();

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

    static (
        TextMeshProUGUI statusText,
        Image hpBarFill,
        Image o2BarFill,
        GameObject countdownOverlay,
        TextMeshProUGUI countdownText,
        GameObject summaryOverlay,
        TextMeshProUGUI summaryTypewriterText,
        TextMeshProUGUI summaryRatingText,
        Button summaryRetryBtn,
        Button summaryQuitBtn
    ) CreateVitalsHUD(
        Transform desktopCamera, Transform vrCamera, MapGenerator mapGenerator)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        var canvasGO = new GameObject("DesktopVitalsHUD", typeof(RectTransform));
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Info panel — bottom left ──
        var panel = new GameObject("VitalsPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasGO.transform, false);
        var panelRT   = (RectTransform)panel.transform;
        panelRT.anchorMin = new Vector2(0f, 0f);
        panelRT.anchorMax = new Vector2(0.32f, 0.36f);
        panelRT.offsetMin = new Vector2(18f, 18f);
        panelRT.offsetMax = new Vector2(-8f, -8f);
        var panelBG   = panel.AddComponent<Image>();
        panelBG.color = new Color(0f, 0f, 0f, 0.70f);

        // Heartbeat BG graph overlay
        var heartbeatGO = new GameObject("HeartbeatBG", typeof(RectTransform));
        heartbeatGO.transform.SetParent(panel.transform, false);
        var hbImg = heartbeatGO.AddComponent<Image>();
        var hbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/hud_heartbeat.png");
        if (hbSprite != null) hbImg.sprite = hbSprite;
        hbImg.color = new Color(0f, 1f, 0.53f, 0.08f); // Faint green glow
        FillParent(hbImg.rectTransform);
        heartbeatGO.transform.SetSiblingIndex(1);

        // ── Mission timer ──
        var missionTxt = MakeVitalsLabel(panel.transform, font, "MISSION 00:00", NeonGreen,
                                         new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.97f), 17);
        missionTxt.alignment = TextAlignmentOptions.Center;

        // ── HP row ──
        var hpTxt  = MakeVitalsLabel(panel.transform, font, "HP: 100%", new Color(1f, 0.22f, 0.28f),
                                     new Vector2(0.04f, 0.74f), new Vector2(0.34f, 0.84f), 16);
        var hpBar  = MakeBarBackground(panel.transform,  new Vector2(0.36f, 0.75f), new Vector2(0.96f, 0.83f));
        var hpFill = MakeBarFill(hpBar.rectTransform, new Color(1f, 0.18f, 0.22f));

        // ── O2 row ──
        var o2Txt  = MakeVitalsLabel(panel.transform, font, "O2: 100%", NeonGreen,
                                     new Vector2(0.04f, 0.62f), new Vector2(0.34f, 0.72f), 16);
        var o2Bar  = MakeBarBackground(panel.transform,  new Vector2(0.36f, 0.63f), new Vector2(0.96f, 0.71f));
        var o2Fill = MakeBarFill(o2Bar.rectTransform, new Color(0f, 1f, 0.53f));

        // ── Scrap row ──
        var scrapTxt = MakeVitalsLabel(panel.transform, font, "SCRAP: 0", new Color(1f, 0.85f, 0f),
                                       new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.60f), 16);

        // ── Crew rows ──
        var scoutTxt = MakeVitalsLabel(panel.transform, font, "SCOUT: 100%", new Color(0.55f, 0.90f, 1f),
                                       new Vector2(0.04f, 0.36f), new Vector2(0.34f, 0.46f), 14);
        var scoutBar = MakeBarBackground(panel.transform, new Vector2(0.36f, 0.37f), new Vector2(0.96f, 0.45f));
        var scoutFill = MakeBarFill(scoutBar.rectTransform, new Color(0.35f, 0.78f, 1f));

        var engineerTxt = MakeVitalsLabel(panel.transform, font, "ENGINEER: 100%", new Color(0.72f, 1f, 0.55f),
                                          new Vector2(0.04f, 0.23f), new Vector2(0.34f, 0.33f), 14);
        var engineerBar = MakeBarBackground(panel.transform, new Vector2(0.36f, 0.24f), new Vector2(0.96f, 0.32f));
        var engineerFill = MakeBarFill(engineerBar.rectTransform, new Color(0.52f, 1f, 0.38f));

        var tankTxt = MakeVitalsLabel(panel.transform, font, "TANK: 100%", new Color(1f, 0.72f, 0.40f),
                                      new Vector2(0.04f, 0.10f), new Vector2(0.34f, 0.20f), 14);
        var tankBar = MakeBarBackground(panel.transform, new Vector2(0.36f, 0.11f), new Vector2(0.96f, 0.19f));
        var tankFill = MakeBarFill(tankBar.rectTransform, new Color(1f, 0.55f, 0.18f));

        // ── Order status — top center ──
        var orderStatusGO = new GameObject("OrderStatusText", typeof(RectTransform));
        orderStatusGO.transform.SetParent(canvasGO.transform, false);
        var osTxt = orderStatusGO.AddComponent<TextMeshProUGUI>();
        osTxt.text      = "SELECT OPERATIVE";
        osTxt.font      = font;
        osTxt.fontSize  = 22;
        osTxt.color     = new Color(0f, 1f, 0.53f, 0.9f);
        osTxt.alignment = TextAlignmentOptions.Center;
        var osRT = osTxt.rectTransform;
        osRT.anchorMin = new Vector2(0.25f, 0.90f);
        osRT.anchorMax = new Vector2(0.75f, 0.98f);
        osRT.offsetMin = Vector2.zero;
        osRT.offsetMax = Vector2.zero;

        var desktopMinimap = CreateMinimapPanel(
            canvasGO.transform,
            font,
            mapGenerator,
            "DesktopMinimapPanel",
            new Vector2(0.765f, 0.70f),
            new Vector2(0.985f, 0.97f),
            14,
            12,
            new Vector2(150f, 150f));

        // ── Countdown Overlay (Disabled by default) ──
        var countdownOverlay = new GameObject("CountdownOverlay", typeof(RectTransform));
        countdownOverlay.transform.SetParent(canvasGO.transform, false);
        var coRT = (RectTransform)countdownOverlay.transform;
        coRT.anchorMin = new Vector2(0.32f, 0.74f);
        coRT.anchorMax = new Vector2(0.68f, 0.86f);
        coRT.offsetMin = Vector2.zero;
        coRT.offsetMax = Vector2.zero;

        var coBG = countdownOverlay.AddComponent<Image>();
        var dangerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/hud_danger_panel.png");
        if (dangerSprite != null) coBG.sprite = dangerSprite;
        coBG.color = Color.white;

        var coBand = new GameObject("Band", typeof(RectTransform));
        coBand.transform.SetParent(countdownOverlay.transform, false);
        var bandRT = (RectTransform)coBand.transform;
        bandRT.anchorMin = new Vector2(0f, 0f);
        bandRT.anchorMax = new Vector2(1f, 0.08f);
        bandRT.offsetMin = Vector2.zero;
        bandRT.offsetMax = Vector2.zero;
        coBand.AddComponent<Image>().color = NeonGreen;

        var coTextGO = new GameObject("CountdownText", typeof(RectTransform));
        coTextGO.transform.SetParent(countdownOverlay.transform, false);
        var coText = coTextGO.AddComponent<TextMeshProUGUI>();
        coText.text = "// EXTRACTION INITIATED\nEXTRACTING IN :10";
        coText.font = font;
        coText.fontSize = 20;
        coText.color = NeonGreen;
        coText.alignment = TextAlignmentOptions.Center;
        var coTextRT = coText.rectTransform;
        coTextRT.anchorMin = Vector2.zero;
        coTextRT.anchorMax = Vector2.one;
        coTextRT.offsetMin = new Vector2(8f, 8f);
        coTextRT.offsetMax = new Vector2(-8f, -8f);
        countdownOverlay.SetActive(false);

        // ── Summary Overlay (Disabled by default) ──
        var summaryOverlay = new GameObject("SummaryOverlay", typeof(RectTransform));
        summaryOverlay.transform.SetParent(canvasGO.transform, false);
        var soRT = (RectTransform)summaryOverlay.transform;
        FillParent(soRT);
        var soBG = summaryOverlay.AddComponent<Image>();
        soBG.color = new Color(0.01f, 0.01f, 0.015f, 0.94f);

        var summaryBox = new GameObject("SummaryBox", typeof(RectTransform));
        summaryBox.transform.SetParent(summaryOverlay.transform, false);
        var sbRT = (RectTransform)summaryBox.transform;
        sbRT.anchorMin = new Vector2(0.16f, 0.10f);
        sbRT.anchorMax = new Vector2(0.84f, 0.90f);
        sbRT.offsetMin = Vector2.zero;
        sbRT.offsetMax = Vector2.zero;
        var sbBG = summaryBox.AddComponent<Image>();
        sbBG.color = new Color(0.04f, 0.04f, 0.05f, 0.98f);

        var sbBand = new GameObject("Band", typeof(RectTransform));
        sbBand.transform.SetParent(summaryBox.transform, false);
        var sbBandRT = (RectTransform)sbBand.transform;
        sbBandRT.anchorMin = new Vector2(0f, 0.96f);
        sbBandRT.anchorMax = new Vector2(1f, 1f);
        sbBandRT.offsetMin = Vector2.zero;
        sbBandRT.offsetMax = Vector2.zero;
        sbBand.AddComponent<Image>().color = NeonGreen;

        var titleGO = new GameObject("TitleText", typeof(RectTransform));
        titleGO.transform.SetParent(summaryBox.transform, false);
        var titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
        titleTxt.text = "// AFTER ACTION RUN SUMMARY //";
        titleTxt.font = font;
        titleTxt.fontSize = 28;
        titleTxt.color = NeonGreen;
        titleTxt.alignment = TextAlignmentOptions.Center;
        var titleRT = titleTxt.rectTransform;
        titleRT.anchorMin = new Vector2(0.05f, 0.85f);
        titleRT.anchorMax = new Vector2(0.95f, 0.94f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;

        var reportGO = new GameObject("ReportText", typeof(RectTransform));
        reportGO.transform.SetParent(summaryBox.transform, false);
        var reportTxt = reportGO.AddComponent<TextMeshProUGUI>();
        reportTxt.text = "// STALKPIT COMMAND SYSTEM\nRUNNING...";
        reportTxt.font = font;
        reportTxt.fontSize = 18;
        reportTxt.color = NeonGreen;
        reportTxt.alignment = TextAlignmentOptions.TopLeft;
        var reportRT = reportTxt.rectTransform;
        reportRT.anchorMin = new Vector2(0.06f, 0.22f);
        reportRT.anchorMax = new Vector2(0.64f, 0.82f);
        reportRT.offsetMin = Vector2.zero;
        reportRT.offsetMax = Vector2.zero;

        var ratingLabelGO = new GameObject("RatingLabel", typeof(RectTransform));
        ratingLabelGO.transform.SetParent(summaryBox.transform, false);
        var rLabel = ratingLabelGO.AddComponent<TextMeshProUGUI>();
        rLabel.text = "MISSION RATING";
        rLabel.font = font;
        rLabel.fontSize = 15;
        rLabel.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        rLabel.alignment = TextAlignmentOptions.Center;
        var rlRT = rLabel.rectTransform;
        rlRT.anchorMin = new Vector2(0.68f, 0.65f);
        rlRT.anchorMax = new Vector2(0.92f, 0.72f);
        rlRT.offsetMin = Vector2.zero;
        rlRT.offsetMax = Vector2.zero;

        var ratingGO = new GameObject("RatingText", typeof(RectTransform));
        ratingGO.transform.SetParent(summaryBox.transform, false);
        var rTxt = ratingGO.AddComponent<TextMeshProUGUI>();
        rTxt.text = "";
        rTxt.font = font;
        rTxt.fontSize = 90;
        rTxt.color = NeonGreen;
        rTxt.alignment = TextAlignmentOptions.Center;
        var rRT = rTxt.rectTransform;
        rRT.anchorMin = new Vector2(0.68f, 0.32f);
        rRT.anchorMax = new Vector2(0.92f, 0.64f);
        rRT.offsetMin = Vector2.zero;
        rRT.offsetMax = Vector2.zero;

        var retryGO = new GameObject("RetryButton", typeof(RectTransform));
        retryGO.transform.SetParent(summaryBox.transform, false);
        var retryBtn = retryGO.AddComponent<Button>();
        var retryRT = (RectTransform)retryGO.transform;
        retryRT.anchorMin = new Vector2(0.12f, 0.05f);
        retryRT.anchorMax = new Vector2(0.44f, 0.16f);
        retryRT.offsetMin = Vector2.zero;
        retryRT.offsetMax = Vector2.zero;
        var retryImg = retryGO.AddComponent<Image>();
        retryImg.color = new Color(0.12f, 0.13f, 0.15f);
        var retryTextGO = new GameObject("Text", typeof(RectTransform));
        retryTextGO.transform.SetParent(retryGO.transform, false);
        var retryText = retryTextGO.AddComponent<TextMeshProUGUI>();
        retryText.text = "RETRY MISSION";
        retryText.font = font;
        retryText.fontSize = 18;
        retryText.color = Color.white;
        retryText.alignment = TextAlignmentOptions.Center;
        FillParent(retryText.rectTransform);
        retryBtn.targetGraphic = retryImg;

        var quitGO = new GameObject("QuitButton", typeof(RectTransform));
        quitGO.transform.SetParent(summaryBox.transform, false);
        var quitBtn = quitGO.AddComponent<Button>();
        var quitRT = (RectTransform)quitGO.transform;
        quitRT.anchorMin = new Vector2(0.48f, 0.05f);
        quitRT.anchorMax = new Vector2(0.88f, 0.16f);
        quitRT.offsetMin = Vector2.zero;
        quitRT.offsetMax = Vector2.zero;
        var quitImg = quitGO.AddComponent<Image>();
        quitImg.color = new Color(0.12f, 0.13f, 0.15f);
        var quitTextGO = new GameObject("Text", typeof(RectTransform));
        quitTextGO.transform.SetParent(quitGO.transform, false);
        var quitText = quitTextGO.AddComponent<TextMeshProUGUI>();
        quitText.text = "RETURN TO MOTHERSHIP";
        quitText.font = font;
        quitText.fontSize = 18;
        quitText.color = NeonGreen;
        quitText.alignment = TextAlignmentOptions.Center;
        FillParent(quitText.rectTransform);
        quitBtn.targetGraphic = quitImg;

        summaryOverlay.SetActive(false);

        // ── WristDisplay component ──
        var wd   = canvasGO.AddComponent<WristDisplay>();
        var wdSO = new SerializedObject(wd);
        wdSO.FindProperty("missionTimerText").objectReferenceValue = missionTxt;
        wdSO.FindProperty("healthText").objectReferenceValue   = hpTxt;
        wdSO.FindProperty("o2Text").objectReferenceValue       = o2Txt;
        wdSO.FindProperty("scrapText").objectReferenceValue    = scrapTxt;
        wdSO.FindProperty("healthBarFill").objectReferenceValue = hpFill;
        wdSO.FindProperty("o2BarFill").objectReferenceValue    = o2Fill;
        wdSO.FindProperty("scoutHealthText").objectReferenceValue = scoutTxt;
        wdSO.FindProperty("scoutHealthBarFill").objectReferenceValue = scoutFill;
        wdSO.FindProperty("engineerHealthText").objectReferenceValue = engineerTxt;
        wdSO.FindProperty("engineerHealthBarFill").objectReferenceValue = engineerFill;
        wdSO.FindProperty("tankHealthText").objectReferenceValue = tankTxt;
        wdSO.FindProperty("tankHealthBarFill").objectReferenceValue = tankFill;
        wdSO.FindProperty("minimapController").objectReferenceValue = desktopMinimap;
        wdSO.FindProperty("isDesktopHud").boolValue            = true;
        wdSO.ApplyModifiedPropertiesWithoutUndo();

        CreateVRWristHUD(vrCamera, font, mapGenerator);

        return (
            osTxt,
            hpFill,
            o2Fill,
            countdownOverlay,
            coText,
            summaryOverlay,
            reportTxt,
            rTxt,
            retryBtn,
            quitBtn
        );
    }

    static void CreateVRWristHUD(Transform vrRoot, TMP_FontAsset font, MapGenerator mapGenerator)
    {
        if (vrRoot == null)
            return;

        Transform leftHand = FindDeepChild(vrRoot, "Left Hand");
        if (leftHand == null)
        {
            var anchorGO = new GameObject("Fallback_LeftHand_WristAnchor");
            anchorGO.transform.SetParent(vrRoot, false);
            anchorGO.transform.localPosition = new Vector3(-0.22f, 1.10f, 0.36f);
            anchorGO.transform.localRotation = Quaternion.Euler(0f, 10f, 0f);
            leftHand = anchorGO.transform;
        }

        var canvasGO = new GameObject("VRWristDisplay", typeof(RectTransform));
        canvasGO.transform.SetParent(leftHand, false);
        canvasGO.transform.localPosition = new Vector3(0.035f, 0.018f, 0.075f);
        canvasGO.transform.localRotation = Quaternion.Euler(58f, 90f, 0f);
        canvasGO.transform.localScale = Vector3.one * 0.00072f;

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasGO.AddComponent<GraphicRaycaster>();

        var rootRT = canvasGO.GetComponent<RectTransform>();
        rootRT.sizeDelta = new Vector2(420f, 520f);

        var bg = new GameObject("WristPanelBG", typeof(RectTransform));
        bg.transform.SetParent(canvasGO.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0.018f, 0.012f, 0.86f);
        FillParent(bg.GetComponent<RectTransform>());

        // VR Wrist Heartbeat BG graph overlay
        var vrHeartbeatGO = new GameObject("HeartbeatBG", typeof(RectTransform));
        vrHeartbeatGO.transform.SetParent(canvasGO.transform, false);
        var vrHbImg = vrHeartbeatGO.AddComponent<Image>();
        var vrHbSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/hud_heartbeat.png");
        if (vrHbSprite != null) vrHbImg.sprite = vrHbSprite;
        vrHbImg.color = new Color(0f, 1f, 0.53f, 0.06f); // Faint green glow
        var vrHbRT = vrHbImg.rectTransform;
        FillParent(vrHbRT);
        vrHeartbeatGO.transform.SetSiblingIndex(1);

        var border = new GameObject("WristPanelBorder", typeof(RectTransform));
        border.transform.SetParent(canvasGO.transform, false);
        var borderImg = border.AddComponent<Image>();
        borderImg.color = new Color(0f, 1f, 0.53f, 0.28f);
        var borderRT = border.GetComponent<RectTransform>();
        borderRT.anchorMin = Vector2.zero;
        borderRT.anchorMax = Vector2.one;
        borderRT.offsetMin = new Vector2(4f, 4f);
        borderRT.offsetMax = new Vector2(-4f, -4f);

        var missionTxt = MakeVitalsLabel(canvasGO.transform, font, "MISSION 00:00", NeonGreen,
                                         new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f), 24);
        missionTxt.alignment = TextAlignmentOptions.Center;

        var hpTxt = MakeVitalsLabel(canvasGO.transform, font, "HP: 100%", new Color(1f, 0.22f, 0.28f),
                                    new Vector2(0.07f, 0.76f), new Vector2(0.38f, 0.84f), 20);
        var hpBar = MakeBarBackground(canvasGO.transform, new Vector2(0.40f, 0.765f), new Vector2(0.93f, 0.835f));
        var hpFill = MakeBarFill(hpBar.rectTransform, new Color(1f, 0.18f, 0.22f));

        var o2Txt = MakeVitalsLabel(canvasGO.transform, font, "O2: 100%", NeonGreen,
                                    new Vector2(0.07f, 0.66f), new Vector2(0.38f, 0.74f), 20);
        var o2Bar = MakeBarBackground(canvasGO.transform, new Vector2(0.40f, 0.665f), new Vector2(0.93f, 0.735f));
        var o2Fill = MakeBarFill(o2Bar.rectTransform, new Color(0f, 1f, 0.53f));

        var scrapTxt = MakeVitalsLabel(canvasGO.transform, font, "SCRAP: 0", new Color(1f, 0.85f, 0f),
                                       new Vector2(0.07f, 0.56f), new Vector2(0.93f, 0.64f), 20);

        var scoutTxt = MakeVitalsLabel(canvasGO.transform, font, "SCOUT: 100%", new Color(0.55f, 0.90f, 1f),
                                       new Vector2(0.07f, 0.42f), new Vector2(0.38f, 0.50f), 18);
        var scoutBar = MakeBarBackground(canvasGO.transform, new Vector2(0.40f, 0.425f), new Vector2(0.93f, 0.495f));
        var scoutFill = MakeBarFill(scoutBar.rectTransform, new Color(0.35f, 0.78f, 1f));

        var engineerTxt = MakeVitalsLabel(canvasGO.transform, font, "ENGINEER: 100%", new Color(0.72f, 1f, 0.55f),
                                          new Vector2(0.07f, 0.30f), new Vector2(0.38f, 0.38f), 18);
        var engineerBar = MakeBarBackground(canvasGO.transform, new Vector2(0.40f, 0.305f), new Vector2(0.93f, 0.375f));
        var engineerFill = MakeBarFill(engineerBar.rectTransform, new Color(0.52f, 1f, 0.38f));

        var tankTxt = MakeVitalsLabel(canvasGO.transform, font, "TANK: 100%", new Color(1f, 0.72f, 0.40f),
                                      new Vector2(0.07f, 0.18f), new Vector2(0.38f, 0.26f), 18);
        var tankBar = MakeBarBackground(canvasGO.transform, new Vector2(0.40f, 0.185f), new Vector2(0.93f, 0.255f));
        var tankFill = MakeBarFill(tankBar.rectTransform, new Color(1f, 0.55f, 0.18f));

        var wristMinimap = CreateMinimapPanel(
            canvasGO.transform,
            font,
            mapGenerator,
            "WristMinimapPanel",
            new Vector2(0.07f, 0.035f),
            new Vector2(0.93f, 0.165f),
            16,
            15,
            new Vector2(72f, 72f));

        var wd = canvasGO.AddComponent<WristDisplay>();
        var wdSO = new SerializedObject(wd);
        wdSO.FindProperty("missionTimerText").objectReferenceValue = missionTxt;
        wdSO.FindProperty("healthText").objectReferenceValue = hpTxt;
        wdSO.FindProperty("o2Text").objectReferenceValue = o2Txt;
        wdSO.FindProperty("scrapText").objectReferenceValue = scrapTxt;
        wdSO.FindProperty("healthBarFill").objectReferenceValue = hpFill;
        wdSO.FindProperty("o2BarFill").objectReferenceValue = o2Fill;
        wdSO.FindProperty("scoutHealthText").objectReferenceValue = scoutTxt;
        wdSO.FindProperty("scoutHealthBarFill").objectReferenceValue = scoutFill;
        wdSO.FindProperty("engineerHealthText").objectReferenceValue = engineerTxt;
        wdSO.FindProperty("engineerHealthBarFill").objectReferenceValue = engineerFill;
        wdSO.FindProperty("tankHealthText").objectReferenceValue = tankTxt;
        wdSO.FindProperty("tankHealthBarFill").objectReferenceValue = tankFill;
        wdSO.FindProperty("minimapController").objectReferenceValue = wristMinimap;
        wdSO.FindProperty("leftHandAnchor").objectReferenceValue = leftHand;
        wdSO.FindProperty("isDesktopHud").boolValue = false;
        wdSO.ApplyModifiedPropertiesWithoutUndo();
    }

    static MinimapController CreateMinimapPanel(
        Transform parent,
        TMP_FontAsset font,
        MapGenerator mapGenerator,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        int titleFontSize,
        int readoutFontSize,
        Vector2 mapPixels)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        var rootRT = (RectTransform)root.transform;
        rootRT.anchorMin = anchorMin;
        rootRT.anchorMax = anchorMax;
        rootRT.offsetMin = Vector2.zero;
        rootRT.offsetMax = Vector2.zero;

        var bg = root.AddComponent<Image>();
        bg.color = new Color(0f, 0.012f, 0.008f, 0.78f);

        var band = new GameObject("NavBand", typeof(RectTransform));
        band.transform.SetParent(root.transform, false);
        var bandRT = (RectTransform)band.transform;
        bandRT.anchorMin = new Vector2(0f, 0f);
        bandRT.anchorMax = new Vector2(0.025f, 1f);
        bandRT.offsetMin = Vector2.zero;
        bandRT.offsetMax = Vector2.zero;
        band.AddComponent<Image>().color = new Color(0f, 1f, 0.53f, 0.45f);

        var titleGO = new GameObject("Title", typeof(RectTransform));
        titleGO.transform.SetParent(root.transform, false);
        var title = titleGO.AddComponent<TextMeshProUGUI>();
        title.text = "NAV";
        title.font = font;
        title.fontSize = titleFontSize;
        title.color = NeonGreen;
        title.alignment = TextAlignmentOptions.Center;
        var titleRT = title.rectTransform;
        titleRT.anchorMin = new Vector2(0.05f, 0.78f);
        titleRT.anchorMax = new Vector2(0.30f, 0.96f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;

        var mapRootGO = new GameObject("MapTiles", typeof(RectTransform));
        mapRootGO.transform.SetParent(root.transform, false);
        var mapRT = (RectTransform)mapRootGO.transform;
        mapRT.anchorMin = new Vector2(0.06f, 0.10f);
        mapRT.anchorMax = new Vector2(0.58f, 0.74f);
        mapRT.offsetMin = Vector2.zero;
        mapRT.offsetMax = Vector2.zero;
        mapRT.sizeDelta = mapPixels;

        var readoutGO = new GameObject("BaseReadout", typeof(RectTransform));
        readoutGO.transform.SetParent(root.transform, false);
        var readout = readoutGO.AddComponent<TextMeshProUGUI>();
        readout.text = "BASE: HOME";
        readout.font = font;
        readout.fontSize = readoutFontSize;
        readout.color = NeonGreen;
        readout.alignment = TextAlignmentOptions.MidlineLeft;
        readout.enableWordWrapping = true;
        var readoutRT = readout.rectTransform;
        readoutRT.anchorMin = new Vector2(0.62f, 0.12f);
        readoutRT.anchorMax = new Vector2(0.96f, 0.76f);
        readoutRT.offsetMin = Vector2.zero;
        readoutRT.offsetMax = Vector2.zero;

        var minimap = root.AddComponent<MinimapController>();
        var minimapSO = new SerializedObject(minimap);
        minimapSO.FindProperty("mapGenerator").objectReferenceValue = mapGenerator;
        minimapSO.FindProperty("tileRoot").objectReferenceValue = mapRT;
        minimapSO.FindProperty("markerRoot").objectReferenceValue = mapRT;
        minimapSO.FindProperty("baseDirectionText").objectReferenceValue = readout;
        minimapSO.FindProperty("mapSize").vector2Value = mapPixels;
        minimapSO.ApplyModifiedPropertiesWithoutUndo();

        return minimap;
    }

    static Transform FindDeepChild(Transform root, string childName)
    {
        if (root == null)
            return null;

        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeepChild(root.GetChild(i), childName);
            if (found != null)
                return found;
        }

        return null;
    }

    static TextMeshProUGUI MakeVitalsLabel(Transform parent, TMP_FontAsset font,
        string text, Color color, Vector2 anchorMin, Vector2 anchorMax, int fontSize = 18)
    {
        var go  = new GameObject("Label_" + text.Split(':')[0], typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.font      = font;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        var rt = tmp.rectTransform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return tmp;
    }

    static Image MakeBarBackground(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject("BarBG", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.1f, 0.1f, 0.12f, 1f);
        var rt = img.rectTransform;
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return img;
    }

    static Image MakeBarFill(RectTransform parent, Color color)
    {
        var go = new GameObject("Fill", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color    = color;
        img.type     = Image.Type.Filled;
        img.fillMethod   = Image.FillMethod.Horizontal;
        img.fillAmount   = 1f;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return img;
    }

    // Places SciWallPanel.fbx setpieces around the hub room and an adjacent room.
    // The dungeon hub is at dungeonOrigin; cellSize=6m so adjacent rooms are ±6 on X/Z.
    static void SpawnDungeonSetpieces(Vector3 dungeonOrigin)
    {
        const string WallPanelPath = "Assets/Art/3D/SciWallPanel.fbx";
        var panelFBX = AssetDatabase.LoadAssetAtPath<GameObject>(WallPanelPath);
        if (panelFBX == null) return;

        var metalMat   = MaterialLibrary.Get("Mat_MetalDark");
        var wallMat    = MaterialLibrary.Get("Mat_WallPanel");
        var displayMat = MaterialLibrary.Get("Mat_Display");

        // Hub room 4 walls + one adjacent room (+Z corridor), offset 0.1m off wall surface
        var placements = new (Vector3 localPos, float rotY)[]
        {
            (new Vector3( 2.55f, 1.75f,  0.00f),  90f),  // hub east wall
            (new Vector3(-2.55f, 1.75f,  0.00f), 270f),  // hub west wall
            (new Vector3( 0.00f, 1.75f,  2.55f),   0f),  // hub north wall
            (new Vector3( 0.00f, 1.75f, -2.55f), 180f),  // hub south wall
            (new Vector3( 2.55f, 1.75f,  6.00f),  90f),  // corridor east
            (new Vector3(-2.55f, 1.75f,  6.00f), 270f),  // corridor west
        };

        int idx = 0;
        foreach (var (localPos, rotY) in placements)
        {
            var go = (GameObject)Object.Instantiate(panelFBX);
            go.name = $"DungeonWallPanel_{idx++}";
            go.transform.position         = dungeonOrigin + localPos;
            go.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
            go.transform.localScale       = Vector3.one * 0.75f;

            int stripIdx = 0;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                string n = r.name;
                if (n.StartsWith("EmissiveStrip"))
                {
                    r.sharedMaterial = displayMat != null ? displayMat : metalMat;
                    var pulse   = r.gameObject.AddComponent<NeonPulse>();
                    var pulseSO = new SerializedObject(pulse);
                    pulseSO.FindProperty("speed").floatValue        = 0.9f;
                    pulseSO.FindProperty("minIntensity").floatValue = 0.4f;
                    pulseSO.FindProperty("maxIntensity").floatValue = 2.6f;
                    pulseSO.FindProperty("phaseOffset").floatValue  = idx * 0.7f + stripIdx * 1.1f;
                    pulseSO.ApplyModifiedPropertiesWithoutUndo();
                    stripIdx++;
                }
                else if (n.StartsWith("WallPanel_Base"))
                    r.sharedMaterial = wallMat != null ? wallMat : metalMat;
                else if (metalMat != null)
                    r.sharedMaterial = metalMat;
            }
        }
    }

    static void CreateGamePostProcessVolume()
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "GamePostProcess";

        var bloom = profile.Add<Bloom>(false);
        bloom.active = true;
        bloom.intensity.overrideState = true; bloom.intensity.value = 1.8f;
        bloom.threshold.overrideState = true; bloom.threshold.value = 0.45f;
        bloom.scatter.overrideState   = true; bloom.scatter.value   = 0.70f;

        var vignette = profile.Add<Vignette>(false);
        vignette.active = true;
        vignette.intensity.overrideState  = true; vignette.intensity.value  = 0.42f;
        vignette.smoothness.overrideState = true; vignette.smoothness.value = 0.60f;

        var tonemapping = profile.Add<Tonemapping>(false);
        tonemapping.active = true;
        tonemapping.mode.overrideState = true;
        tonemapping.mode.value = TonemappingMode.ACES;

        var colorAdj = profile.Add<ColorAdjustments>(false);
        colorAdj.active = true;
        colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.15f;
        colorAdj.contrast.overrideState     = true; colorAdj.contrast.value     = 18f;

        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(GamePostProcessPath) != null)
            AssetDatabase.DeleteAsset(GamePostProcessPath);
        AssetDatabase.CreateAsset(profile, GamePostProcessPath);
        AssetDatabase.SaveAssets();

        var volGO = new GameObject("PostProcessVolume");
        var vol   = volGO.AddComponent<Volume>();
        vol.isGlobal      = true;
        vol.priority      = 10f;
        vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GamePostProcessPath);
    }

    static void SetMeshPBR(GameObject go, string matName, Vector2 tiling)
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

    static void ApplyGamePBRMaterials()
    {
        SetMeshPBR(GameObject.Find("CommandFloor"), "Mat_Floor",     new Vector2(8f, 8f));
        SetMeshPBR(GameObject.Find("WallNorth"),    "Mat_WallPanel", new Vector2(4f, 2f));
        SetMeshPBR(GameObject.Find("WallSouth"),    "Mat_WallPanel", new Vector2(4f, 2f));
        SetMeshPBR(GameObject.Find("WallEast"),     "Mat_WallPanel", new Vector2(2f, 2f));
        SetMeshPBR(GameObject.Find("WallWest"),     "Mat_WallPanel", new Vector2(2f, 2f));
    }

    static void CreateCommandRoomDetails()
    {
        var detail = new GameObject("CommandRoomDetail");
        var greenMat = MakeRoomEmissive(new Color(0f, 0.04f, 0.02f), new Color(0f, 0.9f, 0.48f));
        var blueMat  = MakeRoomEmissive(new Color(0f, 0.02f, 0.04f), new Color(0f, 0.55f, 0.85f));

        // Closed ceiling slab
        var ceil = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ceil.name = "CommandCeiling";
        ceil.transform.SetParent(detail.transform, false);
        ceil.transform.localPosition = new Vector3(0f, 3.0f, 0f);
        ceil.transform.localScale    = new Vector3(6.2f, 0.12f, 6.2f);
        SetMeshPBR(ceil, "Mat_WallPanel", new Vector2(4f, 4f));

        // Emissive floor-edge trim strips
        MakeRoomCube("FloorEdge_N", detail.transform, new Vector3(0f, 0.01f,  2.94f), new Vector3(5.8f, 0.016f, 0.022f), greenMat);
        MakeRoomCube("FloorEdge_S", detail.transform, new Vector3(0f, 0.01f, -2.94f), new Vector3(5.8f, 0.016f, 0.022f), blueMat);
        MakeRoomCube("FloorEdge_E", detail.transform, new Vector3( 2.94f, 0.01f, 0f),  new Vector3(0.022f, 0.016f, 5.8f), greenMat);
        MakeRoomCube("FloorEdge_W", detail.transform, new Vector3(-2.94f, 0.01f, 0f),  new Vector3(0.022f, 0.016f, 5.8f), blueMat);

        // Mid-wall horizontal panel dividers at 1 m — breaks up the flat 3 m wall faces
        MakeRoomCube("WallStrip_N", detail.transform, new Vector3(0f,  1.0f,  2.95f),  new Vector3(5.85f, 0.022f, 0.04f), greenMat);
        MakeRoomCube("WallStrip_S", detail.transform, new Vector3(0f,  1.0f, -2.95f),  new Vector3(5.85f, 0.022f, 0.04f), blueMat);
        MakeRoomCube("WallStrip_E", detail.transform, new Vector3( 2.95f, 1.0f, 0f),   new Vector3(0.04f, 0.022f, 5.85f), blueMat);
        MakeRoomCube("WallStrip_W", detail.transform, new Vector3(-2.95f, 1.0f, 0f),   new Vector3(0.04f, 0.022f, 5.85f), greenMat);

        // Ceiling perimeter trim
        MakeRoomCube("CeilEdge_N", detail.transform, new Vector3(0f,  2.94f,  2.94f),  new Vector3(5.8f, 0.016f, 0.022f), blueMat);
        MakeRoomCube("CeilEdge_S", detail.transform, new Vector3(0f,  2.94f, -2.94f),  new Vector3(5.8f, 0.016f, 0.022f), greenMat);
        MakeRoomCube("CeilEdge_E", detail.transform, new Vector3( 2.94f, 2.94f, 0f),   new Vector3(0.022f, 0.016f, 5.8f), blueMat);
        MakeRoomCube("CeilEdge_W", detail.transform, new Vector3(-2.94f, 2.94f, 0f),   new Vector3(0.022f, 0.016f, 5.8f), greenMat);

        // Vertical corner posts (4 corners — anchor the wall joints visually)
        float[] cx = { -2.88f,  2.88f, -2.88f,  2.88f };
        float[] cz = { -2.88f, -2.88f,  2.88f,  2.88f };
        for (int i = 0; i < 4; i++)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "CornerPost_" + i;
            post.transform.SetParent(detail.transform, false);
            post.transform.localPosition = new Vector3(cx[i], 1.5f, cz[i]);
            post.transform.localScale    = new Vector3(0.10f, 3.0f, 0.10f);
            SetMeshPBR(post, "Mat_MetalDark", new Vector2(0.08f, 2.0f));
        }
    }

    static void MakeRoomCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale    = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static Material MakeRoomEmissive(Color baseColor, Color emission)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = baseColor;
        mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");
        return mat;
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
