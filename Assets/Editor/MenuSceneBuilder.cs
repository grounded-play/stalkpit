using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using TMPro;
using Unity.Cinemachine;

public static class MenuSceneBuilder
{
    const string ScenePath     = "Assets/Scenes/MainMenu.unity";
    const string ScanlinePath  = "Assets/Art/UI/ScanlinesTex.asset";
    const string FontAssetPath = "Assets/Fonts/Orbitron-Regular SDF.asset";

    static readonly Color NeonGreen    = new Color(0.00f, 1.00f, 0.53f, 1f);
    static readonly Color NeonGreenDim = new Color(0.00f, 0.35f, 0.18f, 1f);
    static readonly Color ScreenBg     = new Color(0.010f, 0.028f, 0.012f, 1f);
    static readonly Color DeskColor    = new Color(0.055f, 0.055f, 0.060f, 1f);

    // -------------------------------------------------------------------------

    [MenuItem("StalkPit/Build Menu Scene")]
    public static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupEnvironment();
        CreateCockpitShell();
        CreateSpaceVista();
        SpawnCockpitDetails();
        var (desktopCam, vrRigRoot, desktopRigRoot) = CreateRigs();
        var canvas = CreateMenuCanvas();
        PopulateCanvas(canvas);
        CreateCockpitScreens();
        CreateBootstrap(desktopCam, vrRigRoot, desktopRigRoot, canvas);
        SetupAudioSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[MenuSceneBuilder] Saved MainMenu scene to " + ScenePath);
    }

    // -------------------------------------------------------------------------
    //  Environment
    // -------------------------------------------------------------------------

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode  = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.02f, 0.04f, 0.03f);
        RenderSettings.fog          = true;
        RenderSettings.fogColor     = new Color(0.01f, 0.02f, 0.01f);
        RenderSettings.fogMode      = FogMode.Exponential;
        RenderSettings.fogDensity   = 0.06f;
        RenderSettings.skybox       = null;

        // Dim overhead directional
        var dirGO = new GameObject("CeilingLight");
        var dir   = dirGO.AddComponent<Light>();
        dir.type      = LightType.Directional;
        dir.color     = new Color(0.4f, 0.5f, 0.45f);
        dir.intensity = 0.12f;
        dirGO.transform.rotation = Quaternion.Euler(75f, 0f, 0f);

        // Neon underglow beneath monitor — kept low so light doesn't bleed onto canvas
        AddPointLight("NeonUnderglow",  new Vector3(0f, 0.78f, 1.16f),
                       new Color(0f, 1f, 0.5f), 1.8f, 0.9f);
        // Back rim behind monitor
        AddPointLight("MonitorRimLight", new Vector3(0f, 1.12f, 1.48f),
                       new Color(0f, 0.8f, 0.4f), 0.6f, 0.5f);

        // Room floor
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(4.2f, 1f, 4.2f);
        SetMeshColor(floor, new Color(0.04f, 0.04f, 0.04f));

        // Desk surface
        var desk = GameObject.CreatePrimitive(PrimitiveType.Cube);
        desk.name = "DeskSurface";
        desk.transform.position   = new Vector3(0f, 0.750f, 1.18f);
        desk.transform.localScale = new Vector3(1.62f, 0.05f, 0.72f);
        SetMeshColor(desk, DeskColor);

        CreateDeskLeg(new Vector3(-0.72f, 0.375f, 0.88f));
        CreateDeskLeg(new Vector3( 0.72f, 0.375f, 0.88f));
        CreateDeskLeg(new Vector3(-0.72f, 0.375f, 1.48f));
        CreateDeskLeg(new Vector3( 0.72f, 0.375f, 1.48f));

        // Monitor stand connects desk top (Y=0.775) to monitor bottom (Y=1.10-0.225=0.875)
        var stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stand.name = "MonitorStand";
        stand.transform.position   = new Vector3(0f, 0.825f, 1.46f);
        stand.transform.localScale = new Vector3(0.04f, 0.10f, 0.04f);
        SetMeshColor(stand, DeskColor);

        var standBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        standBase.name = "MonitorStandBase";
        standBase.transform.position   = new Vector3(0f, 0.775f, 1.46f);
        standBase.transform.localScale = new Vector3(0.22f, 0.025f, 0.15f);
        SetMeshColor(standBase, DeskColor);

        var monitor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        monitor.name = "MonitorHousing";
        monitor.transform.position   = new Vector3(0f, 1.10f, 1.49f);
        monitor.transform.localScale = new Vector3(0.740f, 0.450f, 0.025f);
        SetMeshEmissive(monitor, new Color(0.06f, 0.06f, 0.06f), NeonGreenDim * 0.4f);
    }

    static void AddPointLight(string name, Vector3 pos, Color color, float intensity, float range)
    {
        var go    = new GameObject(name);
        var light = go.AddComponent<Light>();
        light.type      = LightType.Point;
        light.color     = color;
        light.intensity = intensity;
        light.range     = range;
        go.transform.position = pos;
    }

    static void CreateDeskLeg(Vector3 pos)
    {
        var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leg.name = "DeskLeg";
        leg.transform.position   = pos;
        leg.transform.localScale = new Vector3(0.05f, 0.75f, 0.05f);
        SetMeshColor(leg, DeskColor);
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

    static Material CreateEmissiveMaterial(Color baseColor, Color emission)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = baseColor;
        mat.SetColor("_BaseColor", baseColor);
        mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");
        return mat;
    }

    static Material CreateGlassMaterial(Color tint, Color emission)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name = "CockpitGlass_Runtime";
        mat.color = tint;
        mat.SetColor("_BaseColor", tint);
        mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", (float)CullMode.Off);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        return mat;
    }

    static void RemoveCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider != null)
            Object.DestroyImmediate(collider);
    }

    static GameObject MakeGlassPane(string name, Transform parent, Vector3 pos, Vector3 scale, Color tint, Color emission)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        RemoveCollider(go);
        go.GetComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial(tint, emission);
        return go;
    }

    static GameObject MakeSphere(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        RemoveCollider(go);
        SetMeshColor(go, color);
        return go;
    }

    static GameObject MakeSphereEmissive(string name, Transform parent, Vector3 pos, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        RemoveCollider(go);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static GameObject MakeCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rotation, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        RemoveCollider(go);
        SetMeshColor(go, color);
        return go;
    }

    static GameObject MakeCylinderEmissive(string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rotation, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        RemoveCollider(go);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return go;
    }

    static void MakeCable(string name, Transform parent, Vector3 start, Vector3 end, Color emission)
    {
        Vector3 dir = end - start;
        if (dir.sqrMagnitude <= 0.0001f)
            return;

        var mat = CreateEmissiveMaterial(new Color(0.006f, 0.008f, 0.007f), emission);
        MakeCylinderEmissive(name, parent, start + dir * 0.5f,
            new Vector3(0.018f, dir.magnitude * 0.5f, 0.018f),
            Quaternion.FromToRotation(Vector3.up, dir), mat);
    }

    static void AddWindowBolts(Transform parent, string prefix, Vector3 start, Vector3 step, int count)
    {
        for (int i = 0; i < count; i++)
        {
            MakeSphere(prefix + "_" + i, parent, start + step * i,
                new Vector3(0.034f, 0.034f, 0.034f), CockpitMid);
        }
    }

    // -------------------------------------------------------------------------
    //  Cockpit shell (geometry around the player)
    // Camera is at (0, 1.08, 0). Monitor is at Z=0.726. +Z = forward, +Y = up.
    // -------------------------------------------------------------------------

    static readonly Color CockpitDark   = new Color(0.04f, 0.04f, 0.05f);
    static readonly Color CockpitMid    = new Color(0.07f, 0.08f, 0.08f);
    static readonly Color NeonTrim      = new Color(0.00f, 1.00f, 0.53f);
    static readonly Color NeonTrimDim   = new Color(0.00f, 0.25f, 0.13f);

    static void CreateCockpitShell()
    {
        var root = new GameObject("Cockpit");

        // ── Chair ─────────────────────────────────────────────────────────────
        var chair = new GameObject("Chair"); chair.transform.SetParent(root.transform);
        // Seat cushion
        MakeCube("Seat",     chair, new Vector3(0f,   0.34f, -0.12f), new Vector3(0.52f, 0.09f, 0.44f), CockpitDark);
        // Backrest
        MakeCube("Back",     chair, new Vector3(0f,   0.82f, -0.35f), new Vector3(0.52f, 0.96f, 0.07f), CockpitDark);
        // Headrest
        MakeCube("Headrest", chair, new Vector3(0f,   1.34f, -0.30f), new Vector3(0.26f, 0.22f, 0.09f), CockpitMid);
        // Armrests
        MakeCube("ArmL",     chair, new Vector3(-0.24f, 0.56f, 0.02f), new Vector3(0.06f, 0.07f, 0.38f), CockpitMid);
        MakeCube("ArmR",     chair, new Vector3( 0.24f, 0.56f, 0.02f), new Vector3(0.06f, 0.07f, 0.38f), CockpitMid);
        // Arm supports
        MakeCube("ArmSuppL", chair, new Vector3(-0.24f, 0.42f, 0.02f), new Vector3(0.04f, 0.28f, 0.04f), CockpitDark);
        MakeCube("ArmSuppR", chair, new Vector3( 0.24f, 0.42f, 0.02f), new Vector3(0.04f, 0.28f, 0.04f), CockpitDark);

        // ── Room hull ─────────────────────────────────────────────────────────
        CreateOctagonalRoom(root.transform);

        // ── Left side console (arm panel) ─────────────────────────────────────
        var leftC = new GameObject("ConsoleLeft"); leftC.transform.SetParent(root.transform);
        leftC.transform.position = new Vector3(-1.12f, 0f, 0.12f);
        leftC.transform.localRotation = Quaternion.Euler(0f, 9f, -6f);  // angled in & up
        MakeCube("Surface", leftC, new Vector3(0f, 0.58f, 0f), new Vector3(0.44f, 0.05f, 0.58f), CockpitMid);
        MakeCubeEmissive("Trim", leftC, new Vector3(0f, 0.605f, 0.29f), new Vector3(0.38f, 0.015f, 0.01f), CockpitDark, NeonTrimDim);
        // Small indicator buttons on left console
        for (int i = 0; i < 4; i++)
            MakeCubeEmissive($"Btn{i}", leftC,
                new Vector3(-0.09f + i * 0.06f, 0.61f, 0.08f),
                new Vector3(0.04f, 0.02f, 0.04f),
                CockpitDark, new Color(0f, 1f, 0.53f) * (0.4f + i * 0.1f));
        // Support strut
        MakeCube("Strut", leftC, new Vector3(0f, 0.29f, 0f), new Vector3(0.06f, 0.58f, 0.06f), CockpitDark);

        // ── Right side console ────────────────────────────────────────────────
        var rightC = new GameObject("ConsoleRight"); rightC.transform.SetParent(root.transform);
        rightC.transform.position = new Vector3(1.12f, 0f, 0.12f);
        rightC.transform.localRotation = Quaternion.Euler(0f, -9f, 6f);
        MakeCube("Surface", rightC, new Vector3(0f, 0.58f, 0f), new Vector3(0.44f, 0.05f, 0.58f), CockpitMid);
        MakeCubeEmissive("Trim", rightC, new Vector3(0f, 0.605f, 0.29f), new Vector3(0.38f, 0.015f, 0.01f), CockpitDark, NeonTrimDim);
        for (int i = 0; i < 4; i++)
            MakeCubeEmissive($"Btn{i}", rightC,
                new Vector3(-0.09f + i * 0.06f, 0.61f, 0.08f),
                new Vector3(0.04f, 0.02f, 0.04f),
                CockpitDark, new Color(0f, 0.6f, 1f) * (0.3f + i * 0.1f));
        MakeCube("Strut", rightC, new Vector3(0f, 0.29f, 0f), new Vector3(0.06f, 0.58f, 0.06f), CockpitDark);

        // ── Overhead panel ────────────────────────────────────────────────────
        var overhead = new GameObject("OverheadPanel"); overhead.transform.SetParent(root.transform);
        MakeCube("Panel", overhead, new Vector3(0f, 2.16f, 0.20f), new Vector3(1.9f, 0.05f, 1.05f), CockpitDark);
        MakeCubeEmissive("Strip", overhead, new Vector3(0f, 2.135f, 0.20f), new Vector3(1.55f, 0.01f, 0.01f), CockpitDark, NeonTrimDim);
        // Small overhead indicator lights
        for (int i = -2; i <= 2; i++)
            MakeCubeEmissive($"Ind{i}", overhead,
                new Vector3(i * 0.20f, 2.134f, 0.05f), new Vector3(0.06f, 0.01f, 0.06f),
                CockpitDark, new Color(0f, 1f, 0.53f) * 0.6f);

        AddCockpitDetailPass(root.transform);

        // ── Neon floor trim outline ────────────────────────────────────────────
        CreateOctagonalFloorTrace(root.transform);

        // ── Extra fill light inside cockpit ───────────────────────────────────
        AddPointLight("CockpitFill", new Vector3(0f, 1.55f, 0.1f), new Color(0.15f, 0.2f, 0.18f), 0.7f, 4.2f);
    }

    static void CreateOctagonalRoom(Transform root)
    {
        var room = new GameObject("OctagonalRoom");
        room.transform.SetParent(root, false);

        const float radius = 2.72f;
        const float wallWidth = 2.18f;
        const float wallThickness = 0.10f;
        const float windowWidth = 1.55f;
        const float windowHeight = 0.64f;
        const float lowerY = 0.38f;
        const float upperY = 2.24f;
        const float midY = 1.36f;
        const float lowerWindowCenterY = 1.20f;
        const float lowerWindowBottomY = 0.86f;
        const float lowerWindowTopY = 1.54f;

        var labels = new[]
        {
            "Forward",
            "ForwardStarboard",
            "Starboard",
            "AftStarboard",
            "Aft",
            "AftPort",
            "Port",
            "ForwardPort"
        };

        for (int i = 0; i < 8; i++)
        {
            float yaw = i * 45f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            var facet = new GameObject(labels[i] + "Facet");
            facet.transform.SetParent(room.transform, false);
            facet.transform.localPosition = rotation * Vector3.forward * radius;
            facet.transform.localRotation = rotation;

            MakeCube("LowerArmor", facet.transform, new Vector3(0f, lowerY, 0f),
                new Vector3(wallWidth, 0.72f, wallThickness), CockpitDark);
            MakeCube("UpperArmor", facet.transform, new Vector3(0f, upperY, 0f),
                new Vector3(wallWidth, 0.46f, wallThickness), CockpitDark);
            MakeCube("LeftVerticalPost", facet.transform, new Vector3(-wallWidth * 0.50f, midY, 0f),
                new Vector3(0.095f, 2.12f, 0.14f), CockpitDark);
            MakeCube("RightVerticalPost", facet.transform, new Vector3(wallWidth * 0.50f, midY, 0f),
                new Vector3(0.095f, 2.12f, 0.14f), CockpitDark);
            MakeCube("CenterVerticalRib", facet.transform, new Vector3(0f, lowerWindowCenterY, -0.015f),
                new Vector3(0.045f, 0.74f, 0.11f), CockpitMid);

            MakeGlassPane("WindowGlass", facet.transform,
                new Vector3(0f, lowerWindowCenterY, -0.052f),
                new Vector3(windowWidth, windowHeight, 0.018f),
                new Color(0.10f, 0.55f, 0.86f, 0.105f),
                new Color(0.015f, 0.12f, 0.18f));

            MakeCubeEmissive("LowerWindowTrace", facet.transform, new Vector3(0f, lowerWindowBottomY, -0.065f),
                new Vector3(windowWidth + 0.28f, 0.020f, 0.028f), CockpitDark, NeonTrimDim);
            MakeCubeEmissive("UpperWindowTrace", facet.transform, new Vector3(0f, lowerWindowTopY, -0.065f),
                new Vector3(windowWidth + 0.28f, 0.018f, 0.028f), CockpitDark, new Color(0f, 0.30f, 0.48f));

            float half = windowWidth * 0.50f;
            MakeLocalStrut("DiagonalBraceRise", facet.transform,
                new Vector3(-half, lowerWindowBottomY + 0.03f, -0.07f),
                new Vector3( half, lowerWindowTopY - 0.03f, -0.07f),
                0.016f, CockpitMid);
            MakeLocalStrut("DiagonalBraceFall", facet.transform,
                new Vector3( half, lowerWindowBottomY + 0.03f, -0.07f),
                new Vector3(-half, lowerWindowTopY - 0.03f, -0.07f),
                0.016f, CockpitMid);

            AddWindowBolts(facet.transform, "LowerBolts",
                new Vector3(-0.83f, lowerWindowBottomY - 0.045f, -0.075f), new Vector3(0.24f, 0f, 0f), 8);
            AddWindowBolts(facet.transform, "UpperBolts",
                new Vector3(-0.83f, lowerWindowTopY + 0.045f, -0.075f), new Vector3(0.24f, 0f, 0f), 8);
        }

        CreateAngledObservationRing(room.transform, labels, radius, wallWidth);

        float cornerRadius = radius / Mathf.Cos(Mathf.PI / 8f);
        for (int i = 0; i < 8; i++)
        {
            var cornerDir = Quaternion.Euler(0f, 22.5f + i * 45f, 0f) * Vector3.forward;
            var basePos = cornerDir * cornerRadius;
            MakeLocalStrut("OctagonalCornerVertical_" + i, room.transform,
                basePos + Vector3.up * 0.08f,
                basePos + Vector3.up * 2.55f,
                0.034f, CockpitMid);

            var leanDir = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            MakeLocalStrut("OctagonalCornerDiagonal_" + i, room.transform,
                basePos + Vector3.up * 0.22f,
                basePos * 0.86f + leanDir * 0.26f + Vector3.up * 1.95f,
                0.020f, CockpitDark);
        }
    }

    static void CreateAngledObservationRing(Transform room, string[] labels, float radius, float wallWidth)
    {
        const float tierRadiusInset = 0.12f;
        const float tierCenterY = 1.775f;
        const float tierPitch = -17f;
        const float tierHeight = 0.42f;
        const float tierWidth = 1.70f;
        const float railDepth = 0.075f;
        const float railZ = -0.035f;
        const float glassZ = -0.058f;

        float tierRadius = radius - tierRadiusInset;
        var brightTrace = new Color(0f, 0.42f, 0.60f);
        var softGlass = new Color(0.10f, 0.58f, 0.90f, 0.12f);
        var glassGlow = new Color(0.018f, 0.15f, 0.22f);

        for (int i = 0; i < 8; i++)
        {
            float yaw = i * 45f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            var tier = new GameObject(labels[i] + "AngledObservationTier");
            tier.transform.SetParent(room, false);
            tier.transform.localPosition = rotation * Vector3.forward * tierRadius + Vector3.up * tierCenterY;
            tier.transform.localRotation = rotation * Quaternion.Euler(tierPitch, 0f, 0f);

            MakeGlassPane("AngledWindowGlass", tier.transform,
                new Vector3(0f, 0f, glassZ),
                new Vector3(tierWidth, tierHeight, 0.016f),
                softGlass, glassGlow);

            MakeCube("AngledLowerArmorLip", tier.transform, new Vector3(0f, -tierHeight * 0.60f, 0f),
                new Vector3(wallWidth * 0.96f, 0.095f, railDepth), CockpitDark);
            MakeCube("AngledUpperArmorLip", tier.transform, new Vector3(0f, tierHeight * 0.60f, 0f),
                new Vector3(wallWidth * 0.90f, 0.085f, railDepth), CockpitDark);
            MakeCube("AngledLeftVerticalPost", tier.transform, new Vector3(-tierWidth * 0.52f, 0f, railZ),
                new Vector3(0.070f, tierHeight + 0.20f, railDepth), CockpitMid);
            MakeCube("AngledRightVerticalPost", tier.transform, new Vector3(tierWidth * 0.52f, 0f, railZ),
                new Vector3(0.070f, tierHeight + 0.20f, railDepth), CockpitMid);
            MakeCube("AngledCenterVerticalRib", tier.transform, new Vector3(0f, 0f, railZ),
                new Vector3(0.040f, tierHeight + 0.08f, railDepth), CockpitMid);

            MakeCubeEmissive("AngledLowerTrace", tier.transform, new Vector3(0f, -tierHeight * 0.50f, -0.075f),
                new Vector3(tierWidth + 0.24f, 0.018f, 0.026f), CockpitDark, NeonTrimDim);
            MakeCubeEmissive("AngledUpperTrace", tier.transform, new Vector3(0f, tierHeight * 0.50f, -0.075f),
                new Vector3(tierWidth + 0.18f, 0.016f, 0.026f), CockpitDark, brightTrace);

            float half = tierWidth * 0.50f;
            MakeLocalStrut("AngledDiagonalBraceRise", tier.transform,
                new Vector3(-half, -tierHeight * 0.43f, -0.088f),
                new Vector3( half,  tierHeight * 0.43f, -0.088f),
                0.012f, CockpitMid);
            MakeLocalStrut("AngledDiagonalBraceFall", tier.transform,
                new Vector3( half, -tierHeight * 0.43f, -0.088f),
                new Vector3(-half,  tierHeight * 0.43f, -0.088f),
                0.012f, CockpitMid);

            AddWindowBolts(tier.transform, "AngledLowerBolts",
                new Vector3(-0.80f, -tierHeight * 0.62f, -0.078f), new Vector3(0.23f, 0f, 0f), 8);
            AddWindowBolts(tier.transform, "AngledUpperBolts",
                new Vector3(-0.74f, tierHeight * 0.62f, -0.078f), new Vector3(0.21f, 0f, 0f), 8);
        }

        float cornerRadius = tierRadius / Mathf.Cos(Mathf.PI / 8f);
        for (int i = 0; i < 8; i++)
        {
            var cornerDir = Quaternion.Euler(0f, 22.5f + i * 45f, 0f) * Vector3.forward;
            var basePos = cornerDir * cornerRadius;
            MakeLocalStrut("AngledTierCornerVertical_" + i, room,
                basePos * 1.01f + Vector3.up * 1.50f,
                basePos * 0.96f + Vector3.up * 2.04f,
                0.022f, CockpitMid);
            MakeLocalStrut("AngledTierCornerDiagonal_" + i, room,
                basePos * 0.98f + Vector3.up * 1.54f,
                basePos * 0.88f + Vector3.up * 2.00f,
                0.015f, CockpitDark);
        }
    }

    static void CreateOctagonalFloorTrace(Transform root)
    {
        var trace = new GameObject("OctagonalFloorCeilingTrace");
        trace.transform.SetParent(root, false);

        const float radius = 2.02f;
        const float edgeWidth = 1.52f;

        for (int i = 0; i < 8; i++)
        {
            float yaw = i * 45f;
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            var edge = new GameObject("TraceEdge_" + i);
            edge.transform.SetParent(trace.transform, false);
            edge.transform.localPosition = rotation * Vector3.forward * radius;
            edge.transform.localRotation = rotation;

            MakeCubeEmissive("Floor", edge.transform, new Vector3(0f, 0.018f, 0f),
                new Vector3(edgeWidth, 0.010f, 0.018f), CockpitDark, NeonTrimDim);
            MakeCubeEmissive("Ceiling", edge.transform, new Vector3(0f, 2.47f, 0f),
                new Vector3(edgeWidth, 0.014f, 0.022f), CockpitDark, new Color(0f, 0.24f, 0.38f));
        }

        for (int i = 0; i < 4; i++)
        {
            var dir = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
            MakeLocalStrut("FloorDiagonalSpoke_" + i, trace.transform,
                Vector3.up * 0.026f,
                dir * 1.42f + Vector3.up * 0.026f,
                0.010f, NeonTrimDim);
        }
    }

    static GameObject MakeLocalStrut(string name, Transform parent, Vector3 start, Vector3 end, float radius, Color color)
    {
        Vector3 dir = end - start;
        if (dir.sqrMagnitude <= 0.0001f)
            return null;

        return MakeCylinder(name, parent, start + dir * 0.5f,
            new Vector3(radius, dir.magnitude * 0.5f, radius),
            Quaternion.FromToRotation(Vector3.up, dir), color);
    }

    static void CreateWraparoundCanopy(Transform root)
    {
        var canopy = new GameObject("WraparoundCanopy");
        canopy.transform.SetParent(root, false);

        CreateSideWindowBank(canopy.transform, -1f, "Port");
        CreateSideWindowBank(canopy.transform,  1f, "Starboard");

        MakeCube("ForwardLowerBulkhead", canopy.transform,
            new Vector3(0f, 0.70f, 1.08f), new Vector3(2.28f, 0.30f, 0.08f), CockpitDark);
        MakeCube("ForwardHeader", canopy.transform,
            new Vector3(0f, 1.89f, 1.08f), new Vector3(2.20f, 0.14f, 0.08f), CockpitDark);
        MakeCube("ForwardPillarL", canopy.transform,
            new Vector3(-1.08f, 1.31f, 1.08f), new Vector3(0.08f, 1.20f, 0.08f), CockpitDark);
        MakeCube("ForwardPillarR", canopy.transform,
            new Vector3( 1.08f, 1.31f, 1.08f), new Vector3(0.08f, 1.20f, 0.08f), CockpitDark);
        MakeCube("ForwardCenterRib", canopy.transform,
            new Vector3(0f, 1.34f, 1.075f), new Vector3(0.055f, 1.03f, 0.07f), CockpitMid);

        MakeGlassPane("ForwardViewportGlass", canopy.transform,
            new Vector3(0f, 1.36f, 1.115f), new Vector3(1.94f, 0.86f, 0.016f),
            new Color(0.10f, 0.55f, 0.90f, 0.12f), new Color(0.02f, 0.17f, 0.24f));

        MakeCubeEmissive("ForwardHorizonTrim", canopy.transform,
            new Vector3(0f, 0.90f, 1.045f), new Vector3(1.85f, 0.025f, 0.035f),
            CockpitDark, NeonTrimDim);
        MakeCubeEmissive("ForwardUpperTrace", canopy.transform,
            new Vector3(0f, 1.78f, 1.045f), new Vector3(1.75f, 0.018f, 0.035f),
            CockpitDark, new Color(0.0f, 0.35f, 0.55f));

        var cornerL = MakeGlassPane("ForwardPortCornerGlass", canopy.transform,
            new Vector3(-1.22f, 1.35f, 0.86f), new Vector3(0.016f, 0.82f, 0.52f),
            new Color(0.12f, 0.50f, 0.85f, 0.11f), new Color(0.01f, 0.13f, 0.22f));
        cornerL.transform.localRotation = Quaternion.Euler(0f, -34f, 0f);

        var cornerR = MakeGlassPane("ForwardStarboardCornerGlass", canopy.transform,
            new Vector3(1.22f, 1.35f, 0.86f), new Vector3(0.016f, 0.82f, 0.52f),
            new Color(0.12f, 0.50f, 0.85f, 0.11f), new Color(0.01f, 0.13f, 0.22f));
        cornerR.transform.localRotation = Quaternion.Euler(0f, 34f, 0f);

        MakeCube("OverheadForwardRib", canopy.transform,
            new Vector3(0f, 1.96f, 0.74f), new Vector3(1.70f, 0.06f, 0.08f), CockpitDark);
        MakeCube("OverheadRearRib", canopy.transform,
            new Vector3(0f, 1.96f, -0.25f), new Vector3(1.70f, 0.06f, 0.08f), CockpitDark);
        MakeCube("OverheadCenterSpine", canopy.transform,
            new Vector3(0f, 1.96f, 0.25f), new Vector3(0.06f, 0.06f, 1.10f), CockpitMid);
        MakeGlassPane("OverheadObservationGlass", canopy.transform,
            new Vector3(0f, 1.985f, 0.25f), new Vector3(1.48f, 0.014f, 0.90f),
            new Color(0.08f, 0.42f, 0.72f, 0.10f), new Color(0.01f, 0.10f, 0.18f));

        AddWindowBolts(canopy.transform, "ForwardLowerBolts",
            new Vector3(-0.86f, 0.875f, 1.028f), new Vector3(0.215f, 0f, 0f), 9);
        AddWindowBolts(canopy.transform, "OverheadLeftBolts",
            new Vector3(-0.72f, 1.952f, -0.20f), new Vector3(0.18f, 0f, 0f), 9);
    }

    static void CreateSideWindowBank(Transform parent, float side, string label)
    {
        float x = 1.50f * side;
        float glassX = x + 0.018f * side;

        MakeCube(label + "LowerHull", parent,
            new Vector3(x, 0.43f, 0.33f), new Vector3(0.075f, 0.82f, 1.48f), CockpitDark);
        MakeCube(label + "UpperHull", parent,
            new Vector3(x, 2.03f, 0.33f), new Vector3(0.075f, 0.32f, 1.48f), CockpitDark);
        MakeCube(label + "AftPost", parent,
            new Vector3(x, 1.28f, -0.45f), new Vector3(0.09f, 1.34f, 0.09f), CockpitDark);
        MakeCube(label + "ForwardPost", parent,
            new Vector3(x, 1.28f, 1.06f), new Vector3(0.09f, 1.34f, 0.09f), CockpitDark);
        MakeCube(label + "CenterRib", parent,
            new Vector3(x, 1.32f, 0.30f), new Vector3(0.085f, 1.18f, 0.055f), CockpitMid);

        MakeGlassPane(label + "ForwardSideGlass", parent,
            new Vector3(glassX, 1.34f, 0.70f), new Vector3(0.018f, 0.86f, 0.54f),
            new Color(0.10f, 0.55f, 0.85f, 0.12f), new Color(0.01f, 0.12f, 0.20f));
        MakeGlassPane(label + "AftSideGlass", parent,
            new Vector3(glassX, 1.34f, -0.09f), new Vector3(0.018f, 0.86f, 0.54f),
            new Color(0.10f, 0.55f, 0.85f, 0.12f), new Color(0.01f, 0.12f, 0.20f));

        MakeCubeEmissive(label + "LowerWindowTrace", parent,
            new Vector3(x - 0.01f * side, 0.89f, 0.30f), new Vector3(0.026f, 0.022f, 1.36f),
            CockpitDark, NeonTrimDim);
        MakeCubeEmissive(label + "UpperWindowTrace", parent,
            new Vector3(x - 0.01f * side, 1.80f, 0.30f), new Vector3(0.026f, 0.018f, 1.28f),
            CockpitDark, new Color(0f, 0.30f, 0.48f));

        AddWindowBolts(parent, label + "LowerBoltsA",
            new Vector3(x - 0.04f * side, 0.86f, -0.34f), new Vector3(0f, 0f, 0.22f), 7);
        AddWindowBolts(parent, label + "UpperBoltsA",
            new Vector3(x - 0.04f * side, 1.82f, -0.34f), new Vector3(0f, 0f, 0.22f), 7);
    }

    static void AddCockpitDetailPass(Transform root)
    {
        var detail = new GameObject("CockpitDetailPass");
        detail.transform.SetParent(root, false);

        // Flight controls
        MakeCylinder("CentralFlightStick", detail.transform,
            new Vector3(0f, 0.57f, 0.28f), new Vector3(0.035f, 0.24f, 0.035f),
            Quaternion.Euler(18f, 0f, 0f), CockpitDark);
        MakeSphere("StickGrip", detail.transform,
            new Vector3(0f, 0.81f, 0.36f), new Vector3(0.11f, 0.07f, 0.07f), CockpitMid);
        MakeCylinder("PortThrottleStem", detail.transform,
            new Vector3(-0.94f, 0.70f, 0.24f), new Vector3(0.024f, 0.18f, 0.024f),
            Quaternion.Euler(-22f, 0f, 13f), CockpitDark);
        MakeSphere("PortThrottleGrip", detail.transform,
            new Vector3(-1.00f, 0.88f, 0.30f), new Vector3(0.09f, 0.06f, 0.06f), CockpitMid);
        MakeCylinder("StarboardThrottleStem", detail.transform,
            new Vector3(0.94f, 0.70f, 0.24f), new Vector3(0.024f, 0.18f, 0.024f),
            Quaternion.Euler(-22f, 0f, -13f), CockpitDark);
        MakeSphere("StarboardThrottleGrip", detail.transform,
            new Vector3(1.00f, 0.88f, 0.30f), new Vector3(0.09f, 0.06f, 0.06f), CockpitMid);

        AddConsoleButtonGrid(detail.transform, "PortKeypad", -1f);
        AddConsoleButtonGrid(detail.transform, "StarboardKeypad", 1f);
        AddVentStack(detail.transform, "OverheadVentPort", new Vector3(-0.60f, 2.128f, 0.30f), 7);
        AddVentStack(detail.transform, "OverheadVentStarboard", new Vector3(0.18f, 2.128f, 0.30f), 7);

        MakeCubeEmissive("PortRadarGlass", detail.transform,
            new Vector3(-2.36f, 1.26f, 0.78f), new Vector3(0.024f, 0.30f, 0.38f),
            new Color(0.01f, 0.04f, 0.05f), new Color(0.02f, 0.35f, 0.55f));
        MakeCubeEmissive("StarboardDiagnosticGlass", detail.transform,
            new Vector3(2.36f, 1.26f, 0.78f), new Vector3(0.024f, 0.30f, 0.38f),
            new Color(0.04f, 0.03f, 0.01f), new Color(0.50f, 0.30f, 0.04f));

        MakeCable("PortCeilingCable", detail.transform,
            new Vector3(-2.00f, 2.35f, -1.15f), new Vector3(-0.85f, 2.12f, 0.68f),
            new Color(0.0f, 0.50f, 0.35f));
        MakeCable("StarboardCeilingCable", detail.transform,
            new Vector3(2.00f, 2.35f, -1.15f), new Vector3(0.85f, 2.12f, 0.68f),
            new Color(0.0f, 0.30f, 0.55f));
    }

    static void AddConsoleButtonGrid(Transform parent, string prefix, float side)
    {
        var group = new GameObject(prefix);
        group.transform.SetParent(parent, false);
        group.transform.localPosition = new Vector3(1.10f * side, 0.635f, 0.115f);
        group.transform.localRotation = Quaternion.Euler(0f, side < 0f ? 9f : -9f, side < 0f ? -6f : 6f);

        MakeCubeEmissive("StatusPlate", group.transform, new Vector3(0f, 0.025f, -0.095f),
            new Vector3(0.22f, 0.014f, 0.095f), new Color(0.01f, 0.03f, 0.035f),
            side < 0f ? new Color(0.0f, 0.22f, 0.30f) : new Color(0.28f, 0.16f, 0.02f));

        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                float x = -0.09f + col * 0.06f;
                float z = 0.005f + row * 0.055f;
                Color emit = side < 0f
                    ? new Color(0f, 0.8f, 1f) * (0.18f + row * 0.08f)
                    : new Color(1f, 0.55f, 0.05f) * (0.16f + row * 0.07f);
                MakeCubeEmissive("Key_" + row + "_" + col, group.transform,
                    new Vector3(x, 0.032f, z), new Vector3(0.037f, 0.014f, 0.035f),
                    CockpitDark, emit);
            }
        }
    }

    static void AddVentStack(Transform parent, string prefix, Vector3 start, int count)
    {
        for (int i = 0; i < count; i++)
        {
            MakeCube(prefix + "_" + i, parent,
                start + new Vector3(i * 0.065f, 0f, 0f),
                new Vector3(0.046f, 0.012f, 0.28f), CockpitMid);
        }
    }

    // Secondary emissive screens on the cockpit side walls (for atmosphere)
    static void CreateCockpitScreens()
    {
        var screens = new GameObject("CockpitScreens");

        // Keep the housing boxes for visual frame
        var scrL = MakeCubeEmissive("ScreenLeftHousing", screens.transform,
            new Vector3(-2.48f, 1.32f, 0.62f),
            new Vector3(0.02f, 0.32f, 0.46f),
            new Color(0.03f, 0.03f, 0.04f),
            new Color(0.00f, 0.12f, 0.06f));
        scrL.transform.localRotation = Quaternion.identity;

        var scrR = MakeCubeEmissive("ScreenRightHousing", screens.transform,
            new Vector3(2.48f, 1.32f, 0.62f),
            new Vector3(0.02f, 0.32f, 0.46f),
            new Color(0.03f, 0.03f, 0.04f),
            new Color(0.00f, 0.08f, 0.12f));
        scrR.transform.localRotation = Quaternion.identity;

        var font = GetOrCreateOrbitronFont();

        // ── Left Side Canvas: Crew Radar ──────────────────────────────────────
        // Width: 0.46 -> 460px, Height: 0.32 -> 320px
        var canvasLGO = new GameObject("CrewRadarCanvas", typeof(RectTransform));
        canvasLGO.transform.SetParent(screens.transform, false);
        canvasLGO.transform.position = new Vector3(-2.465f, 1.32f, 0.62f);
        canvasLGO.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        canvasLGO.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

        var canvasL = canvasLGO.AddComponent<Canvas>();
        canvasL.renderMode = RenderMode.WorldSpace;
        canvasLGO.AddComponent<GraphicRaycaster>();

        var rtL = canvasLGO.GetComponent<RectTransform>();
        rtL.sizeDelta = new Vector2(460f, 320f);

        // Screen Background
        var bgL = MakeImage("ScreenBgL", rtL, new Color(0.01f, 0.02f, 0.015f, 1f));
        FillParent(bgL.rectTransform);

        // Character Portrait
        var portraitL = MakeImage("ScoutPortrait", rtL, Color.white);
        portraitL.rectTransform.anchorMin = new Vector2(0.05f, 0.18f);
        portraitL.rectTransform.anchorMax = new Vector2(0.45f, 0.88f);
        portraitL.rectTransform.offsetMin = Vector2.zero;
        portraitL.rectTransform.offsetMax = Vector2.zero;
        var scoutSprite = GetOrConfigureSprite("Assets/Art/UI/Characters/Scout.full.jpeg");
        if (scoutSprite != null) portraitL.sprite = scoutSprite;

        // Header Text
        var headerLGO = new GameObject("HeaderL", typeof(RectTransform));
        headerLGO.transform.SetParent(rtL, false);
        var headLText = headerLGO.AddComponent<TextMeshProUGUI>();
        headLText.text = "// OPERATIVE MONITOR";
        headLText.font = font;
        headLText.fontSize = 20;
        headLText.color = NeonGreen;
        var headLRT = headLText.rectTransform;
        headLRT.anchorMin = new Vector2(0.50f, 0.72f);
        headLRT.anchorMax = new Vector2(0.95f, 0.90f);
        headLRT.offsetMin = Vector2.zero;
        headLRT.offsetMax = Vector2.zero;

        // Details Text
        var descLGO = new GameObject("DetailsL", typeof(RectTransform));
        descLGO.transform.SetParent(rtL, false);
        var descLText = descLGO.AddComponent<TextMeshProUGUI>();
        descLText.text = "NAME: S. RECON\nCLASS: Scout\nHP: 100% | ENG: OK\nSECTOR: ICECAVE-A\nSTALKPIT UNIT: 04";
        descLText.font = font;
        descLText.fontSize = 14;
        descLText.color = new Color(0.6f, 0.95f, 0.7f);
        var descLRT = descLText.rectTransform;
        descLRT.anchorMin = new Vector2(0.50f, 0.20f);
        descLRT.anchorMax = new Vector2(0.95f, 0.68f);
        descLRT.offsetMin = Vector2.zero;
        descLRT.offsetMax = Vector2.zero;

        // Decorative ship overlay
        var shipL = MakeImage("ShipIconL", rtL, new Color(0f, 1f, 0.5f, 0.3f));
        shipL.rectTransform.anchorMin = new Vector2(0.80f, 0.05f);
        shipL.rectTransform.anchorMax = new Vector2(0.98f, 0.25f);
        shipL.rectTransform.offsetMin = Vector2.zero;
        shipL.rectTransform.offsetMax = Vector2.zero;
        var shipSprite = GetOrConfigureSprite("Assets/Art/UI/Ships/scout_ship.png");
        if (shipSprite != null) shipL.sprite = shipSprite;

        // ── Right Side Canvas: Cargo Manifest ─────────────────────────────────
        var canvasRGO = new GameObject("CargoCanvas", typeof(RectTransform));
        canvasRGO.transform.SetParent(screens.transform, false);
        canvasRGO.transform.position = new Vector3(2.465f, 1.32f, 0.62f);
        canvasRGO.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        canvasRGO.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

        var canvasR = canvasRGO.AddComponent<Canvas>();
        canvasR.renderMode = RenderMode.WorldSpace;
        canvasRGO.AddComponent<GraphicRaycaster>();

        var rtR = canvasRGO.GetComponent<RectTransform>();
        rtR.sizeDelta = new Vector2(460f, 320f);

        // Screen Background
        var bgR = MakeImage("ScreenBgR", rtR, new Color(0.01f, 0.015f, 0.025f, 1f));
        FillParent(bgR.rectTransform);

        // Header Text
        var headerRGO = new GameObject("HeaderR", typeof(RectTransform));
        headerRGO.transform.SetParent(rtR, false);
        var headRText = headerRGO.AddComponent<TextMeshProUGUI>();
        headRText.text = "// CARGO & ITEMS";
        headRText.font = font;
        headRText.fontSize = 20;
        headRText.color = new Color(0f, 0.6f, 1f);
        var headRRT = headRText.rectTransform;
        headRRT.anchorMin = new Vector2(0.05f, 0.80f);
        headRRT.anchorMax = new Vector2(0.95f, 0.95f);
        headRRT.offsetMin = Vector2.zero;
        headRRT.offsetMax = Vector2.zero;

        // Grid of copied Mothership item icons
        string[] itemPaths = {
            "Assets/Art/UI/Items/item_01.png",
            "Assets/Art/UI/Items/item_02.png",
            "Assets/Art/UI/Items/item_03.png",
            "Assets/Art/UI/Items/item_04.png",
            "Assets/Art/UI/Items/item_05.png"
        };
        for (int i = 0; i < 5; i++)
        {
            var itemGO = MakeImage($"Item_{i}", rtR, Color.white);
            float xOffset = 0.05f + i * 0.18f;
            itemGO.rectTransform.anchorMin = new Vector2(xOffset, 0.40f);
            itemGO.rectTransform.anchorMax = new Vector2(xOffset + 0.14f, 0.70f);
            itemGO.rectTransform.offsetMin = Vector2.zero;
            itemGO.rectTransform.offsetMax = Vector2.zero;

            var itemSprite = GetOrConfigureSprite(itemPaths[i]);
            if (itemSprite != null) itemGO.sprite = itemSprite;

            // Border box for item
            AddEdge($"ItemBorder_{i}", rtR, new Color(0f, 0.6f, 1f, 0.5f), xOffset, 0.40f, xOffset + 0.14f, 0.70f);
        }

        // Diagnostic footer message
        var diagRGO = new GameObject("DiagnosticsR", typeof(RectTransform));
        diagRGO.transform.SetParent(rtR, false);
        var diagRText = diagRGO.AddComponent<TextMeshProUGUI>();
        diagRText.text = "BIOMETRIC SYNC: ACTIVE | DECRYPTING MOTHERSHIP TRANSLINK...";
        diagRText.font = font;
        diagRText.fontSize = 11;
        diagRText.color = new Color(0.4f, 0.7f, 1.0f, 0.7f);
        var diagRRT = diagRText.rectTransform;
        diagRRT.anchorMin = new Vector2(0.05f, 0.10f);
        diagRRT.anchorMax = new Vector2(0.95f, 0.28f);
        diagRRT.offsetMin = Vector2.zero;
        diagRRT.offsetMax = Vector2.zero;
    }

    static Sprite GetOrConfigureSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject MakeSpriteBillboard(string name, Transform parent, Vector3 pos, Vector3 scale, string spritePath)
    {
        var sprite = GetOrConfigureSprite(spritePath);
        if (sprite == null)
        {
            Debug.LogWarning("[MenuSceneBuilder] Sprite not found: " + spritePath);
            return null;
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.LookAt(Vector3.zero);
        go.transform.Rotate(0f, 180f, 0f); // Face camera

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.receiveShadows = false;

        return go;
    }

    static void CreateSpaceVista()
    {
        var root = new GameObject("SpaceVista");
        root.transform.position = Vector3.zero;

        var farLayer = new GameObject("FarStarLayer").transform;
        farLayer.SetParent(root.transform, false);
        var nearLayer = new GameObject("NearStarLayer").transform;
        nearLayer.SetParent(root.transform, false);
        var streakLayer = new GameObject("MotionStreakLayer").transform;
        streakLayer.SetParent(root.transform, false);
        var nebulaLayer = new GameObject("NebulaDepthLayer").transform;
        nebulaLayer.SetParent(root.transform, false);
        var planetLayer = new GameObject("PlanetLayer").transform;
        planetLayer.SetParent(root.transform, false);
        var galaxyLayer = new GameObject("GalaxyLayer").transform;
        galaxyLayer.SetParent(root.transform, false);

        MakeSpriteBillboard("BiopunkPlanet", planetLayer, new Vector3(-12f, 4f, 16f), new Vector3(14f, 14f, 14f), "Assets/Art/Background/biopunk_toxic_planet.png");
        MakeSpriteBillboard("NeonGalaxy", galaxyLayer, new Vector3(18f, -4f, -15f), new Vector3(28f, 28f, 28f), "Assets/Art/Background/neon_spiral_galaxy.png");

        var starMats = new[]
        {
            CreateEmissiveMaterial(new Color(0.80f, 0.90f, 1.00f), new Color(0.80f, 0.95f, 1.20f) * 1.8f),
            CreateEmissiveMaterial(new Color(1.00f, 0.94f, 0.78f), new Color(1.00f, 0.82f, 0.42f) * 1.2f),
            CreateEmissiveMaterial(new Color(0.72f, 0.82f, 1.00f), new Color(0.35f, 0.55f, 1.00f) * 1.6f),
            CreateEmissiveMaterial(new Color(1.00f, 1.00f, 1.00f), Color.white * 1.4f),
        };
        var dimStarMat = CreateEmissiveMaterial(new Color(0.42f, 0.50f, 0.60f), new Color(0.25f, 0.38f, 0.55f));
        var streakMat = CreateEmissiveMaterial(new Color(0.18f, 0.42f, 0.70f), new Color(0.20f, 0.70f, 1.20f) * 1.6f);
        var amberStreakMat = CreateEmissiveMaterial(new Color(0.40f, 0.24f, 0.08f), new Color(1.00f, 0.48f, 0.08f) * 1.1f);

        var previousState = Random.state;
        Random.InitState(736251);

        for (int i = 0; i < 360; i++)
        {
            var dir = Random.onUnitSphere;
            float radius = Random.Range(7.0f, 13.5f);
            float scale = Random.Range(0.014f, 0.038f);
            var material = Random.value < 0.72f ? dimStarMat : starMats[Random.Range(0, starMats.Length)];
            MakeSphereEmissive("FarStar_" + i.ToString("000"), farLayer,
                dir * radius, Vector3.one * scale, material);
        }

        for (int i = 0; i < 150; i++)
        {
            var dir = Random.onUnitSphere;
            float radius = Random.Range(4.2f, 8.5f);
            float scale = Random.Range(0.030f, 0.075f);
            MakeSphereEmissive("NearStar_" + i.ToString("000"), nearLayer,
                dir * radius, Vector3.one * scale, starMats[Random.Range(0, starMats.Length)]);
        }

        AddDirectionalStarCluster(farLayer, "ForwardWindowStar", Vector3.forward, 80, 6.2f, 11.5f, 0.55f, starMats);
        AddDirectionalStarCluster(farLayer, "PortWindowStar", Vector3.left, 75, 5.8f, 10.0f, 0.58f, starMats);
        AddDirectionalStarCluster(farLayer, "StarboardWindowStar", Vector3.right, 75, 5.8f, 10.0f, 0.58f, starMats);
        AddDirectionalStarCluster(farLayer, "AftWindowStar", Vector3.back, 70, 5.8f, 10.5f, 0.62f, starMats);
        AddDirectionalStarCluster(farLayer, "OverheadWindowStar", Vector3.up, 70, 5.2f, 9.0f, 0.65f, starMats);

        for (int i = 0; i < 60; i++)
        {
            var pos = Random.onUnitSphere * Random.Range(4.8f, 9.0f);
            var dir = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.10f, 0.10f), -1f).normalized;
            float radius = Random.Range(0.010f, 0.020f);
            float length = Random.Range(0.60f, 1.65f);
            MakeCylinderEmissive("VelocityStreak_" + i.ToString("00"), streakLayer, pos,
                new Vector3(radius, length, radius),
                Quaternion.FromToRotation(Vector3.up, dir),
                Random.value < 0.78f ? streakMat : amberStreakMat);
        }

        MakeNebulaPane("Nebula_PortBlue", nebulaLayer, new Vector3(-5.8f, 1.8f, 1.7f),
            new Vector2(4.6f, 2.5f), new Color(0.05f, 0.35f, 0.75f, 0.025f), new Color(0.04f, 0.18f, 0.38f));
        MakeNebulaPane("Nebula_StarboardViolet", nebulaLayer, new Vector3(5.6f, 1.7f, 0.1f),
            new Vector2(4.4f, 2.2f), new Color(0.38f, 0.12f, 0.52f, 0.022f), new Color(0.16f, 0.04f, 0.24f));
        MakeNebulaPane("Nebula_ForwardCyan", nebulaLayer, new Vector3(0.7f, 2.0f, 7.2f),
            new Vector2(5.0f, 2.8f), new Color(0.03f, 0.60f, 0.72f, 0.020f), new Color(0.02f, 0.20f, 0.24f));
        MakeNebulaPane("Nebula_AftAmber", nebulaLayer, new Vector3(-1.0f, 1.6f, -6.2f),
            new Vector2(3.8f, 2.1f), new Color(0.65f, 0.28f, 0.06f, 0.018f), new Color(0.24f, 0.08f, 0.02f));

        Random.state = previousState;

        var motion = root.AddComponent<CockpitStarfield>();
        var so = new SerializedObject(motion);
        so.FindProperty("farLayer").objectReferenceValue = farLayer;
        so.FindProperty("nearLayer").objectReferenceValue = nearLayer;
        so.FindProperty("streakLayer").objectReferenceValue = streakLayer;
        so.FindProperty("nebulaLayer").objectReferenceValue = nebulaLayer;
        so.FindProperty("planetLayer").objectReferenceValue = planetLayer;
        so.FindProperty("galaxyLayer").objectReferenceValue = galaxyLayer;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddPointLight("StarlightCoolFill", new Vector3(0f, 1.65f, 0.35f),
            new Color(0.16f, 0.28f, 0.42f), 0.38f, 3.2f);
    }

    static void MakeNebulaPane(string name, Transform parent, Vector3 pos, Vector2 size, Color tint, Color emission)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.transform.LookAt(Vector3.zero);
        RemoveCollider(go);
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = CreateGlassMaterial(tint, emission);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static void AddDirectionalStarCluster(
        Transform layer,
        string prefix,
        Vector3 direction,
        int count,
        float minRadius,
        float maxRadius,
        float spread,
        Material[] materials)
    {
        var normalized = direction.normalized;
        var up = Mathf.Abs(Vector3.Dot(normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
        var basis = Quaternion.LookRotation(normalized, up);

        for (int i = 0; i < count; i++)
        {
            var cone = new Vector3(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread),
                1f).normalized;
            var pos = basis * cone * Random.Range(minRadius, maxRadius);
            float scale = Random.Range(0.024f, 0.058f);
            MakeSphereEmissive(prefix + "_" + i.ToString("000"), layer,
                pos, Vector3.one * scale, materials[Random.Range(0, materials.Length)]);
        }
    }

    // Imported cockpit props are wildly different source scales, so mount them through
    // a small layout table instead of dropping a combined import at world origin.
    static void SpawnCockpitDetails()
    {
        var cockpit = GameObject.Find("Cockpit");
        var parent = cockpit != null ? cockpit.transform : null;

        var props = new GameObject("ImportedCockpitProps");
        props.transform.SetParent(parent, false);

        PlaceImportedProp(props.transform, "SystemLockPanel_ForwardStarboard",
            "Assets/Art/Imports/system_lock_panel.fbx",
            FacetMountPosition(45f, -0.42f, 0.72f, -0.105f),
            Quaternion.Euler(0f, 45f, 0f),
            Quaternion.identity,
            0.020f,
            new Vector3(0f, 0.02f, -0.018f));

        PlaceImportedProp(props.transform, "SystemLockPanel_ForwardPort",
            "Assets/Art/Imports/system_lock_panel.fbx",
            FacetMountPosition(-45f, 0.42f, 0.72f, -0.105f),
            Quaternion.Euler(0f, -45f, 0f),
            Quaternion.identity,
            0.020f,
            new Vector3(0f, 0.02f, -0.018f));

        PlaceImportedProp(props.transform, "ElectricalPanel_PortLower",
            "Assets/Art/Imports/electrical_panel.fbx",
            FacetMountPosition(-90f, 0.18f, 0.83f, -0.110f),
            Quaternion.Euler(0f, -90f, 0f),
            Quaternion.identity,
            0.235f,
            new Vector3(0f, 0f, -0.020f));

        PlaceImportedProp(props.transform, "ElectricalPanel_StarboardLower",
            "Assets/Art/Imports/electrical_panel.fbx",
            FacetMountPosition(90f, -0.18f, 0.83f, -0.110f),
            Quaternion.Euler(0f, 90f, 0f),
            Quaternion.identity,
            0.235f,
            new Vector3(0f, 0f, -0.020f));

        PlaceImportedProp(props.transform, "SecurityCamera_ForwardPort",
            "Assets/Art/Imports/security_cameras.fbx",
            FacetMountPosition(-45f, -0.78f, 2.02f, -0.125f),
            Quaternion.Euler(0f, -45f, 0f),
            Quaternion.Euler(0f, 180f, 0f),
            0.0054f,
            new Vector3(0f, -0.02f, -0.045f));

        PlaceImportedProp(props.transform, "SecurityCamera_ForwardStarboard",
            "Assets/Art/Imports/security_cameras.fbx",
            FacetMountPosition(45f, 0.78f, 2.02f, -0.125f),
            Quaternion.Euler(0f, 45f, 0f),
            Quaternion.Euler(0f, 180f, 0f),
            0.0054f,
            new Vector3(0f, -0.02f, -0.045f));

        PlaceImportedProp(props.transform, "WarningPanel_ForwardLower",
            "Assets/Art/Imports/warning_panel.fbx",
            FacetMountPosition(0f, 0.68f, 0.52f, -0.115f),
            Quaternion.identity,
            Quaternion.identity,
            1.80f,
            new Vector3(0f, 0f, -0.018f));

        PlaceImportedProp(props.transform, "WarningPanel_AftLower",
            "Assets/Art/Imports/warning_panel.fbx",
            FacetMountPosition(180f, -0.68f, 0.52f, -0.115f),
            Quaternion.Euler(0f, 180f, 0f),
            Quaternion.identity,
            1.80f,
            new Vector3(0f, 0f, -0.018f));
    }

    static Vector3 FacetMountPosition(float yaw, float x, float y, float depth)
    {
        const float wallRadius = 2.72f;
        var rotation = Quaternion.Euler(0f, yaw, 0f);
        return rotation * (Vector3.forward * wallRadius + Vector3.right * x + Vector3.forward * depth)
               + Vector3.up * y;
    }

    static void PlaceImportedProp(
        Transform parent,
        string name,
        string assetPath,
        Vector3 localPosition,
        Quaternion mountRotation,
        Quaternion assetRotation,
        float uniformScale,
        Vector3 centeredOffset)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("[MenuSceneBuilder] Imported cockpit prop not found at " + assetPath);
            return;
        }

        var mount = new GameObject(name);
        mount.transform.SetParent(parent, false);
        mount.transform.localPosition = localPosition;
        mount.transform.localRotation = mountRotation;

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mount.transform);
        inst.name = "Model";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = assetRotation;
        inst.transform.localScale = Vector3.one * uniformScale;

        if (TryGetRendererBounds(inst, out var bounds))
        {
            var centerLocal = mount.transform.InverseTransformPoint(bounds.center);
            inst.transform.localPosition -= centerLocal;
            inst.transform.localPosition += centeredOffset;

            foreach (var renderer in inst.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }

    static bool TryGetRendererBounds(GameObject go, out Bounds bounds)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    // ── Mesh helpers ──────────────────────────────────────────────────────────

    static GameObject MakeCube(string name, GameObject parent, Vector3 pos, Vector3 scale, Color color)
        => MakeCube(name, parent.transform, pos, scale, color);

    static GameObject MakeCube(string name, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale    = scale;
        SetMeshColor(go, color);
        return go;
    }

    static GameObject MakeCubeEmissive(string name, GameObject parent, Vector3 pos, Vector3 scale, Color col, Color emit)
        => MakeCubeEmissive(name, parent.transform, pos, scale, col, emit);

    static GameObject MakeCubeEmissive(string name, Transform parent, Vector3 pos, Vector3 scale, Color col, Color emit)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale    = scale;
        SetMeshEmissive(go, col, emit);
        return go;
    }

    // -------------------------------------------------------------------------
    //  Rigs
    // -------------------------------------------------------------------------

    static (Camera cam, GameObject vrRoot, GameObject desktopRoot) CreateRigs()
    {
        // Desktop rig
        var desktopRoot = new GameObject("Desktop Rig Root");

        var camGO = new GameObject("Desktop Camera");
        camGO.transform.SetParent(desktopRoot.transform);
        camGO.transform.localPosition = new Vector3(0f, 1.10f, -0.34f);
        // Initial rotation: looking at monitor. CockpitMouseLook will take over in play mode.
        camGO.transform.localRotation = Quaternion.Euler(-2f, 0f, 0f);

        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags      = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane   = 0.01f;
        cam.fieldOfView     = 78f;
        cam.tag             = "MainCamera";
        camGO.AddComponent<AudioListener>();
        camGO.AddComponent<MenuCameraFloat>();
        var urpCamData = camGO.AddComponent<UniversalAdditionalCameraData>();
        urpCamData.renderPostProcessing = false;

        var desktopMove = desktopRoot.AddComponent<CockpitDesktopMove>();
        var desktopMoveSO = new SerializedObject(desktopMove);
        desktopMoveSO.FindProperty("cam").objectReferenceValue = cam;
        desktopMoveSO.ApplyModifiedPropertiesWithoutUndo();

        // Cinemachine Brain Setup
        var brain = camGO.AddComponent<CinemachineBrain>();
        brain.ChannelMask = (OutputChannels)(-1);

        // Vcam Main
        var vcamMainGO = new GameObject("Vcam_Main");
        vcamMainGO.transform.SetParent(desktopRoot.transform, false);
        vcamMainGO.transform.localPosition = new Vector3(0f, 1.10f, -0.34f);
        vcamMainGO.transform.localRotation = Quaternion.Euler(-2f, 0f, 0f);
        var vcamMain = vcamMainGO.AddComponent<CinemachineCamera>();
        vcamMain.Priority = 20;

        // Vcam Left (frame the Crew Radar)
        var vcamLeftGO = new GameObject("Vcam_Left");
        vcamLeftGO.transform.SetParent(desktopRoot.transform, false);
        vcamLeftGO.transform.localPosition = new Vector3(-0.92f, 1.14f, 0.24f);
        vcamLeftGO.transform.localRotation = Quaternion.Euler(6f, -36f, 0f);
        var vcamLeft = vcamLeftGO.AddComponent<CinemachineCamera>();
        vcamLeft.Priority = 10;

        // Vcam Right (frame the Cargo manifest)
        var vcamRightGO = new GameObject("Vcam_Right");
        vcamRightGO.transform.SetParent(desktopRoot.transform, false);
        vcamRightGO.transform.localPosition = new Vector3(0.92f, 1.14f, 0.24f);
        vcamRightGO.transform.localRotation = Quaternion.Euler(6f, 36f, 0f);
        var vcamRight = vcamRightGO.AddComponent<CinemachineCamera>();
        vcamRight.Priority = 10;

        // Add Cinemachine Noise (cockpit vibrations)
        var noiseAsset = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset");
        if (noiseAsset != null)
        {
            var perlin = vcamMainGO.AddComponent<CinemachineBasicMultiChannelPerlin>();
            perlin.NoiseProfile = noiseAsset;
            perlin.AmplitudeGain = 0.12f;
            perlin.FrequencyGain = 0.18f;

            var perlinL = vcamLeftGO.AddComponent<CinemachineBasicMultiChannelPerlin>();
            perlinL.NoiseProfile = noiseAsset;
            perlinL.AmplitudeGain = 0.08f;
            perlinL.FrequencyGain = 0.15f;

            var perlinR = vcamRightGO.AddComponent<CinemachineBasicMultiChannelPerlin>();
            perlinR.NoiseProfile = noiseAsset;
            perlinR.AmplitudeGain = 0.08f;
            perlinR.FrequencyGain = 0.15f;
        }

        // Mouse-look for desktop cockpit exploration (right-mouse-hold to look around)
        var mouseLook = camGO.AddComponent<CockpitMouseLook>();
        var mlSO = new SerializedObject(mouseLook);
        mlSO.FindProperty("rigRoot").objectReferenceValue = desktopRoot.transform;
        mlSO.ApplyModifiedPropertiesWithoutUndo();

        // VR rig setup
        var vrRoot = new GameObject("VR Rig Root");
        vrRoot.SetActive(false);
        var xrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.4.1/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";
        var xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(xrOriginPrefabPath);
        if (xrOriginPrefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(xrOriginPrefab);
            inst.transform.SetParent(vrRoot.transform, false);
            inst.name = "XR Origin Hands (XR Rig)";
        }
        else
        {
            new GameObject("[ Add XR Origin prefab here ]").transform.SetParent(vrRoot.transform);
        }

        return (cam, vrRoot, desktopRoot);
    }

    // -------------------------------------------------------------------------
    //  World-space canvas (the monitor screen)
    // -------------------------------------------------------------------------

    static Canvas CreateMenuCanvas()
    {
        var canvasGO = new GameObject("MenuCanvas", typeof(RectTransform));
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rt       = canvasGO.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1280f, 820f);

        // Physical size ≈ 0.64 m × 0.41 m. No X-tilt: a tilted canvas pushes its bottom behind
        // the monitor housing front face, occluding lower buttons. Flat just in front of the housing
        // keeps every canvas pixel in front of the housing.
        canvasGO.transform.localScale    = new Vector3(0.0005f, 0.0005f, 0.001f);
        canvasGO.transform.position      = new Vector3(0f, 1.10f, 1.465f);
        canvasGO.transform.localRotation = Quaternion.identity;

        canvasGO.AddComponent<GraphicRaycaster>();
        canvasGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        return canvas;
    }

    // -------------------------------------------------------------------------
    //  Canvas content
    // -------------------------------------------------------------------------

    static void PopulateCanvas(Canvas canvas)
    {
        var root = canvas.GetComponent<RectTransform>();

        // Screen background — pure black; even tiny non-zero green values render noticeably green
        // in this project's linear color space. The neon green elements provide all green accent.
        var screenBg = MakeImage("ScreenBg", root, new Color(0f, 0f, 0f, 1f));
        FillParent(screenBg.rectTransform);

        // Scanline overlay
        var scanlineGO = new GameObject("Scanlines", typeof(RectTransform));
        scanlineGO.transform.SetParent(root, false);
        var rawImg   = scanlineGO.AddComponent<RawImage>();
        rawImg.texture = GetOrCreateScanlineTex();
        rawImg.color   = new Color(0f, 0f, 0f, 0.18f);
        rawImg.uvRect  = new Rect(0f, 0f, 1f, 40f);
        FillParent(scanlineGO.GetComponent<RectTransform>());
        scanlineGO.AddComponent<MenuScanlineScroll>();

        // Outer glow — very tight vignette at screen edges only, not a full-canvas fill
        // Full-canvas glow images bleed too much green; this stays near-invisible
        var outerGlow = MakeImage("OuterGlow", root, new Color(0f, 1f, 0.53f, 0.00f));
        outerGlow.rectTransform.anchorMin = new Vector2(0.0f, 0.0f);
        outerGlow.rectTransform.anchorMax = new Vector2(1.0f, 0.08f); // just the bottom strip
        outerGlow.rectTransform.offsetMin = Vector2.zero;
        outerGlow.rectTransform.offsetMax = Vector2.zero;
        var glowPulse = outerGlow.gameObject.AddComponent<MenuGlowPulse>();
        var glowSO    = new SerializedObject(glowPulse);
        glowSO.FindProperty("colorA").colorValue = new Color(0f, 1f, 0.53f, 0.00f);
        glowSO.FindProperty("colorB").colorValue = new Color(0f, 1f, 0.53f, 0.12f);
        glowSO.ApplyModifiedPropertiesWithoutUndo();

        // Thin neon border — 4 edge strips (avoids solid-fill glitch of Sliced without sprite)
        var bc = new Color(0.00f, 1.00f, 0.53f, 0.55f);
        const float BT = 0.004f;
        AddEdge("BorderTop",    root, bc, 0f,    1f-BT, 1f,    1f);
        AddEdge("BorderBottom", root, bc, 0f,    0f,    1f,    BT);
        AddEdge("BorderLeft",   root, bc, 0f,    BT,    BT,    1f-BT);
        AddEdge("BorderRight",  root, bc, 1f-BT, BT,    1f,    1f-BT);

        // Header
        var header = MakePanel("Header", root);
        SetAnchors(header, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.97f));
        BuildHeader(header);

        // Divider line
        var divider = MakeImage("Divider", root, new Color(0f, 1f, 0.53f, 0.5f));
        var divRT   = divider.rectTransform;
        divRT.anchorMin = new Vector2(0.04f, 0.665f);
        divRT.anchorMax = new Vector2(0.96f, 0.668f);
        divRT.offsetMin = Vector2.zero;
        divRT.offsetMax = Vector2.zero;

        // Main panel
        var mainPanel = MakePanel("MainPanel", root);
        SetAnchors(mainPanel, new Vector2(0.15f, 0.10f), new Vector2(0.85f, 0.66f));
        BuildMainPanel(mainPanel);

        // Settings panel (starts hidden)
        var settingsPanel = MakePanel("SettingsPanel", root);
        SetAnchors(settingsPanel, new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.66f));
        settingsPanel.gameObject.SetActive(false);
        BuildSettingsPanel(settingsPanel);

        // Footer
        BuildFooter(root);

        // EventSystem
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<InputSystemUIInputModule>();

        // MenuManager
        var mgrGO = new GameObject("MenuManager");
        var ctrl  = mgrGO.AddComponent<MainMenuController>();
        var ctrlSO = new SerializedObject(ctrl);
        ctrlSO.FindProperty("mainPanel").objectReferenceValue    = mainPanel.gameObject;
        ctrlSO.FindProperty("settingsPanel").objectReferenceValue = settingsPanel.gameObject;

        var vcamMainGO = GameObject.Find("Desktop Rig Root/Vcam_Main");
        var vcamLeftGO = GameObject.Find("Desktop Rig Root/Vcam_Left");
        var vcamRightGO = GameObject.Find("Desktop Rig Root/Vcam_Right");
        if (vcamMainGO != null) ctrlSO.FindProperty("vcamMain").objectReferenceValue = vcamMainGO.GetComponent<CinemachineCamera>();
        if (vcamLeftGO != null) ctrlSO.FindProperty("vcamLeft").objectReferenceValue = vcamLeftGO.GetComponent<CinemachineCamera>();
        if (vcamRightGO != null) ctrlSO.FindProperty("vcamRight").objectReferenceValue = vcamRightGO.GetComponent<CinemachineCamera>();

        ctrlSO.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    //  Header
    // -------------------------------------------------------------------------

    static void BuildHeader(RectTransform parent)
    {
        var font = GetOrCreateOrbitronFont();

        // Logo
        var logoGO = new GameObject("LogoText", typeof(RectTransform));
        logoGO.transform.SetParent(parent, false);
        var logo = logoGO.AddComponent<TextMeshProUGUI>();
        logo.text               = "STALKPIT";
        logo.font               = font;
        logo.fontSize           = 100;
        logo.fontStyle          = FontStyles.Bold;
        logo.color              = Color.white;
        logo.alignment          = TextAlignmentOptions.Center;
        logo.enableWordWrapping = false;
        var logoRT              = logo.rectTransform;
        logoRT.anchorMin        = new Vector2(0f, 0.42f);
        logoRT.anchorMax        = new Vector2(1f, 1.00f);
        logoRT.offsetMin        = Vector2.zero;
        logoRT.offsetMax        = Vector2.zero;

        // Tagline
        var tagGO = new GameObject("TaglineText", typeof(RectTransform));
        tagGO.transform.SetParent(parent, false);
        var tag = tagGO.AddComponent<TextMeshProUGUI>();
        tag.text               = "[ OPERATIVE CONSOLE  v1.0 ]";
        tag.font               = font;
        tag.fontSize           = 20;
        tag.color              = new Color(0.00f, 1.00f, 0.53f, 0.90f);
        tag.alignment          = TextAlignmentOptions.Center;
        tag.enableWordWrapping = false;
        var tagRT              = tag.rectTransform;
        tagRT.anchorMin        = new Vector2(0f, 0.00f);
        tagRT.anchorMax        = new Vector2(1f, 0.42f);
        tagRT.offsetMin        = Vector2.zero;
        tagRT.offsetMax        = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    //  Main panel buttons
    // -------------------------------------------------------------------------

    static void BuildMainPanel(RectTransform parent)
    {
        var font    = GetOrCreateOrbitronFont();
        var labels  = new[] { "NEW  MISSION", "SETTINGS", "TERMINATE" };
        var tops    = new[] { 1.00f, 0.64f, 0.28f };
        var bottoms = new[] { 0.72f, 0.36f, 0.00f };

        for (int i = 0; i < 3; i++)
        {
            var btnRT = BuildButton(parent, labels[i], font);
            SetAnchors(btnRT, new Vector2(0.00f, bottoms[i] + 0.03f),
                               new Vector2(1.00f, tops[i]   - 0.03f));
        }
    }

    // -------------------------------------------------------------------------
    //  Settings panel
    // -------------------------------------------------------------------------

    static void BuildSettingsPanel(RectTransform parent)
    {
        var font = GetOrCreateOrbitronFont();

        var titleGO = new GameObject("SettingsTitle", typeof(RectTransform));
        titleGO.transform.SetParent(parent, false);
        var title = titleGO.AddComponent<TextMeshProUGUI>();
        title.text      = "//  SYSTEM  CONFIG";
        title.font      = font;
        title.fontSize  = 38;
        title.color     = new Color(0f, 1f, 0.53f, 1f);
        title.alignment = TextAlignmentOptions.Center;
        var titleRT     = title.rectTransform;
        titleRT.anchorMin = new Vector2(0f, 0.80f);
        titleRT.anchorMax = new Vector2(1f, 1.00f);
        titleRT.offsetMin = Vector2.zero;
        titleRT.offsetMax = Vector2.zero;

        var entries = new[] { "AUDIO  LEVEL", "LOOK  SENSITIVITY", "GRAPHICS  QUALITY" };
        for (int i = 0; i < entries.Length; i++)
        {
            var eGO = new GameObject($"Setting_{i}", typeof(RectTransform));
            eGO.transform.SetParent(parent, false);
            var txt = eGO.AddComponent<TextMeshProUGUI>();
            txt.text      = $"{entries[i]}   :   [ DEFAULT ]";
            txt.font      = font;
            txt.fontSize  = 24;
            txt.color     = new Color(0.5f, 0.8f, 0.5f, 0.9f);
            txt.alignment = TextAlignmentOptions.Center;
            float yBot    = 0.55f - i * 0.18f;
            var eRT       = txt.rectTransform;
            eRT.anchorMin = new Vector2(0.05f, yBot);
            eRT.anchorMax = new Vector2(0.95f, yBot + 0.14f);
            eRT.offsetMin = Vector2.zero;
            eRT.offsetMax = Vector2.zero;
        }

        var backRT = BuildButton(parent, "<<  BACK", font);
        SetAnchors(backRT, new Vector2(0.20f, 0.00f), new Vector2(0.80f, 0.15f));
    }

    // -------------------------------------------------------------------------
    //  Footer
    // -------------------------------------------------------------------------

    static void BuildFooter(RectTransform parent)
    {
        var font  = GetOrCreateOrbitronFont();
        var fGO   = new GameObject("FooterText", typeof(RectTransform));
        fGO.transform.SetParent(parent, false);
        var f     = fGO.AddComponent<TextMeshProUGUI>();
        f.text    = "STALKPIT  //  BUILD 0001  //  EYES OPEN";
        f.font    = font;
        f.fontSize = 14;
        f.color   = new Color(0.00f, 1.00f, 0.53f, 0.35f);
        f.alignment = TextAlignmentOptions.Center;
        var fRT   = f.rectTransform;
        fRT.anchorMin = new Vector2(0.00f, 0.00f);
        fRT.anchorMax = new Vector2(1.00f, 0.07f);
        fRT.offsetMin = Vector2.zero;
        fRT.offsetMax = Vector2.zero;
    }

    // -------------------------------------------------------------------------
    //  Button factory
    // -------------------------------------------------------------------------

    static RectTransform BuildButton(RectTransform parent, string labelText, TMP_FontAsset font)
    {
        var safeName = labelText.Replace(" ", "").Replace("<", "").Replace(">", "");

        var root = new GameObject(safeName + "Button", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        root.AddComponent<Button>().transition = Selectable.Transition.None;
        var anim = root.AddComponent<MenuButtonAnimator>();
        var rt   = (RectTransform)root.transform;

        // BG — near-black so dark background reads correctly (not transparent — was causing green bleed)
        var bgImg  = MakeChildImage("BG", rt, new Color(0f, 0f, 0f, 0.85f));
        FillParent(bgImg.rectTransform);

        // Border fills button area; 35% alpha gives a visible neon outline in rest state
        var borderGO  = new GameObject("Border", typeof(RectTransform));
        borderGO.transform.SetParent(rt, false);
        var borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(0f, 1f, 0.53f, 0.35f);
        var bRT         = borderImg.rectTransform;
        bRT.anchorMin   = Vector2.zero;
        bRT.anchorMax   = Vector2.one;
        bRT.offsetMin   = new Vector2(2f,  2f);
        bRT.offsetMax   = new Vector2(-2f, -2f);

        // Glow (disabled by default)
        var glowGO  = new GameObject("Glow", typeof(RectTransform));
        glowGO.transform.SetParent(rt, false);
        var glowImg = glowGO.AddComponent<Image>();
        glowImg.color   = new Color(0f, 1f, 0.53f, 0.08f);
        glowImg.enabled = false;
        var gRT         = glowImg.rectTransform;
        gRT.anchorMin   = new Vector2(-0.04f, -0.12f);
        gRT.anchorMax   = new Vector2( 1.04f,  1.12f);
        gRT.offsetMin   = Vector2.zero;
        gRT.offsetMax   = Vector2.zero;

        // Label
        var lblGO = new GameObject("Label", typeof(RectTransform));
        lblGO.transform.SetParent(rt, false);
        var lbl   = lblGO.AddComponent<TextMeshProUGUI>();
        lbl.text              = labelText;
        lbl.font              = font;
        lbl.fontSize          = 32;
        lbl.color             = new Color(0.55f, 0.90f, 0.60f, 1f);
        lbl.alignment         = TextAlignmentOptions.Center;
        lbl.enableWordWrapping = false;
        FillParent(lbl.rectTransform);

        // Wire animator fields via SerializedObject
        var so = new SerializedObject(anim);
        so.FindProperty("bgImage").objectReferenceValue     = bgImg;
        so.FindProperty("borderImage").objectReferenceValue = borderImg;
        so.FindProperty("glowImage").objectReferenceValue   = glowImg;
        so.FindProperty("label").objectReferenceValue       = lbl;
        so.ApplyModifiedPropertiesWithoutUndo();

        return rt;
    }

    // -------------------------------------------------------------------------
    //  Bootstrap
    // -------------------------------------------------------------------------

    static void CreateBootstrap(Camera desktopCam, GameObject vrRoot, GameObject desktopRoot, Canvas canvas)
    {
        var mgrGO = GameObject.Find("MenuManager") ?? new GameObject("MenuManager");
        var boot  = mgrGO.AddComponent<MenuBoot>();
        var so    = new SerializedObject(boot);

        so.FindProperty("desktopRigRoot").objectReferenceValue = desktopRoot;
        so.FindProperty("vrRigRoot").objectReferenceValue      = vrRoot;
        so.FindProperty("desktopCamera").objectReferenceValue  = desktopCam;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 3D Door Transition Rig dynamic creation
        var doorRig = new GameObject("TransitionDoorRig");
        doorRig.transform.SetParent(mgrGO.transform);
        doorRig.transform.localPosition = new Vector3(0f, 1.10f, 0.4f); // Placed relative to bootstrap menu manager or camera

        var leftPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftPanel.name = "LeftPanel";
        leftPanel.transform.SetParent(doorRig.transform);
        leftPanel.transform.localPosition = new Vector3(-1.5f, 0f, 0f);
        leftPanel.transform.localScale = new Vector3(1.5f, 2.5f, 0.1f);
        SetMeshColor(leftPanel, new Color(0.04f, 0.04f, 0.05f));

        var rightPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightPanel.name = "RightPanel";
        rightPanel.transform.SetParent(doorRig.transform);
        rightPanel.transform.localPosition = new Vector3(1.5f, 0f, 0f);
        rightPanel.transform.localScale = new Vector3(1.5f, 2.5f, 0.1f);
        SetMeshColor(rightPanel, new Color(0.04f, 0.04f, 0.05f));

        var lightGO = new GameObject("WarningLight");
        lightGO.transform.SetParent(doorRig.transform);
        lightGO.transform.localPosition = new Vector3(0f, 0f, -0.2f);
        var warningLight = lightGO.AddComponent<Light>();
        warningLight.type = LightType.Point;
        warningLight.range = 5f;
        warningLight.intensity = 0f;

        var doorCtrl = doorRig.AddComponent<PneumaticDoorController>();
        var doorCtrlSO = new SerializedObject(doorCtrl);
        doorCtrlSO.FindProperty("leftDoorPanel").objectReferenceValue = leftPanel.transform;
        doorCtrlSO.FindProperty("rightDoorPanel").objectReferenceValue = rightPanel.transform;
        doorCtrlSO.FindProperty("warningLight").objectReferenceValue = warningLight;
        doorCtrlSO.FindProperty("slideDistance").floatValue = 1.4f;
        doorCtrlSO.FindProperty("actionSpeed").floatValue = 3.0f;
        doorCtrlSO.ApplyModifiedPropertiesWithoutUndo();

        var transMgr = mgrGO.AddComponent<TransitionManager>();
        var transMgrSO = new SerializedObject(transMgr);
        transMgrSO.FindProperty("doorController").objectReferenceValue = doorCtrl;
        transMgrSO.ApplyModifiedPropertiesWithoutUndo();
    }

    // -------------------------------------------------------------------------
    //  Asset helpers
    // -------------------------------------------------------------------------

    static TMP_FontAsset GetOrCreateOrbitronFont()
    {
        // Validate that any cached asset has a live atlas texture before reusing it.
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (existing != null &&
            existing.atlasTextures != null &&
            existing.atlasTextures.Length > 0 &&
            existing.atlasTextures[0] != null)
        {
            return existing;
        }

        // Clean up broken/missing asset
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null)
            AssetDatabase.DeleteAsset(FontAssetPath);

        var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Source/Orbitron-Regular.ttf");
        if (ttf == null)
        {
            Debug.LogWarning("[MenuSceneBuilder] Orbitron TTF not found — using TMP default.");
            return TMP_Settings.defaultFontAsset;
        }

        var fa = TMP_FontAsset.CreateFontAsset(ttf);
        fa.name = "Orbitron-Regular SDF";

        string missingChars;
        fa.TryAddCharacters(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz0123456789[]/:.<>()-!?,_|",
            out missingChars, includeFontFeatures: false);

        AssetDatabase.CreateAsset(fa, FontAssetPath);

        foreach (var tex in fa.atlasTextures)
        {
            if (tex == null) continue;
            tex.name = "Orbitron-Regular SDF Atlas";
            AssetDatabase.AddObjectToAsset(tex, fa);
        }
        if (fa.material != null)
        {
            fa.material.name = "Orbitron-Regular SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
    }

    static Texture2D GetOrCreateScanlineTex()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(ScanlinePath);
        if (existing != null) return existing;

        // 1×8: bottom 2 rows slightly dark, rest transparent → subtle CRT scanlines
        var tex = new Texture2D(1, 8, TextureFormat.RGBA32, false);
        tex.wrapMode   = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 8; y++)
            tex.SetPixel(0, y, y < 2 ? new Color(0f, 0f, 0f, 0.22f) : Color.clear);
        tex.Apply();

        // Save as PNG bytes so Unity imports it as a proper Texture2D
        var pngData = tex.EncodeToPNG();
        var absPath = Application.dataPath + "/Art/UI/ScanlinesTex.png";
        File.WriteAllBytes(absPath, pngData);
        AssetDatabase.Refresh();
        var loaded = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/ScanlinesTex.png");
        if (loaded != null)
        {
            // Set import settings: point filter, repeat wrap
            var importer = (UnityEditor.TextureImporter)
                AssetImporter.GetAtPath("Assets/Art/UI/ScanlinesTex.png");
            if (importer != null)
            {
                importer.filterMode = FilterMode.Point;
                importer.wrapMode   = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return loaded;
        }

        // Fallback: save as .asset
        AssetDatabase.CreateAsset(tex, ScanlinePath);
        AssetDatabase.SaveAssets();
        return tex;
    }

    // -------------------------------------------------------------------------
    //  Layout helpers
    // -------------------------------------------------------------------------

    static void AddEdge(string name, RectTransform parent, Color color,
                        float xMin, float yMin, float xMax, float yMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var rt    = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    // Creates a child Image on a canvas-hierarchy parent. Uses typeof(RectTransform) to
    // ensure the RT is established before parenting, avoiding the plain-Transform pitfall.
    static Image MakeImage(string name, RectTransform parent, Color color)
    {
        var go  = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    // Same as MakeImage but for use inside BuildButton where parent is also a RT.
    static Image MakeChildImage(string name, RectTransform parent, Color color)
        => MakeImage(name, parent, color);

    static RectTransform MakePanel(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void FillParent(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetupAudioSystem()
    {
        // 1. AudioManager setup
        var audioMgrGO = new GameObject("AudioManager");
        var audioMgr = audioMgrGO.AddComponent<AudioManager>();
        
        var hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_hover1.wav");
        var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_click_confirm1.wav");
        var errorClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_error1.wav");
        var typingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_typing1.wav");
        var bootClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/ui_boot.wav");

        var audioMgrSO = new SerializedObject(audioMgr);
        audioMgrSO.FindProperty("uiHoverClip").objectReferenceValue = hoverClip;
        audioMgrSO.FindProperty("uiClickClip").objectReferenceValue = clickClip;
        audioMgrSO.FindProperty("uiErrorClip").objectReferenceValue = errorClip;
        audioMgrSO.FindProperty("uiTypingClip").objectReferenceValue = typingClip;
        audioMgrSO.FindProperty("uiBootClip").objectReferenceValue = bootClip;
        audioMgrSO.ApplyModifiedPropertiesWithoutUndo();

        // 2. Global Bunker Hum (Room Ambient)
        var globalHumGO = new GameObject("BunkerAmbience_2D");
        var globalHum = globalHumGO.AddComponent<AudioSource>();
        globalHum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/amb_bunker_loop.wav");
        globalHum.loop = true;
        globalHum.volume = 0.35f;
        globalHum.spatialBlend = 0f; // 2D Background
        globalHum.playOnAwake = true;
        globalHum.Play();

        // 3. Terminal Screen Hum (3D Screen Hum directly at the monitor housing)
        var monitorHumGO = new GameObject("TerminalHum_3D");
        monitorHumGO.transform.position = new Vector3(0f, 1.10f, 1.46f);
        var monitorHum = monitorHumGO.AddComponent<AudioSource>();
        monitorHum.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/mothership/default.mp3");
        monitorHum.loop = true;
        monitorHum.volume = 0.45f;
        monitorHum.spatialBlend = 1f; // 3D Spatialized
        monitorHum.minDistance = 0.4f;
        monitorHum.maxDistance = 5.0f;
        monitorHum.rolloffMode = AudioRolloffMode.Linear;
        monitorHum.playOnAwake = true;
        monitorHum.Play();

        // 4. Left Water Drip Emitter
        var dripLGO = new GameObject("WaterDrip_L_3D");
        dripLGO.transform.position = new Vector3(-2.5f, 2.0f, -0.5f);
        var dripL = dripLGO.AddComponent<AudioSource>();
        dripL.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/amb_drip1.wav");
        dripL.loop = true;
        dripL.volume = 0.2f;
        dripL.spatialBlend = 1f;
        dripL.minDistance = 1.0f;
        dripL.maxDistance = 15.0f;
        dripL.rolloffMode = AudioRolloffMode.Linear;
        dripL.playOnAwake = true;
        dripL.Play();

        // 5. Right Water Drip Emitter
        var dripRGO = new GameObject("WaterDrip_R_3D");
        dripRGO.transform.position = new Vector3(2.0f, 1.8f, 2.5f);
        var dripR = dripRGO.AddComponent<AudioSource>();
        dripR.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/amb_drip3.wav");
        dripR.loop = true;
        dripR.volume = 0.2f;
        dripR.spatialBlend = 1f;
        dripR.minDistance = 1.0f;
        dripR.maxDistance = 15.0f;
        dripR.rolloffMode = AudioRolloffMode.Linear;
        dripR.playOnAwake = true;
        dripR.Play();

        // 6. Left Metal Creak Emitter
        var creakLGO = new GameObject("MetalCreak_L_3D");
        creakLGO.transform.position = new Vector3(-4.0f, 3.0f, 4.0f);
        var creakL = creakLGO.AddComponent<AudioSource>();
        creakL.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/amb_metal_stress1.wav");
        creakL.loop = true;
        creakL.volume = 0.25f;
        creakL.spatialBlend = 1f;
        creakL.minDistance = 2.0f;
        creakL.maxDistance = 25.0f;
        creakL.rolloffMode = AudioRolloffMode.Linear;
        creakL.playOnAwake = true;
        creakL.Play();

        // 7. Right Metal Creak Emitter
        var creakRGO = new GameObject("MetalCreak_R_3D");
        creakRGO.transform.position = new Vector3(4.0f, 3.0f, -4.0f);
        var creakR = creakRGO.AddComponent<AudioSource>();
        creakR.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/vg2/amb_metal_stress2.wav");
        creakR.loop = true;
        creakR.volume = 0.25f;
        creakR.spatialBlend = 1f;
        creakR.minDistance = 2.0f;
        creakR.maxDistance = 25.0f;
        creakR.rolloffMode = AudioRolloffMode.Linear;
        creakR.playOnAwake = true;
        creakR.Play();
    }

    static void AddBioluminescentCable(string name, Vector3 start, Vector3 end)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Vector3 dir = end - start;
        go.transform.position = start + dir * 0.5f;
        go.transform.localScale = new Vector3(0.025f, dir.magnitude * 0.5f, 0.025f);
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        SetMeshEmissive(go, new Color(0.01f, 0.01f, 0.01f), NeonGreen * 0.8f);
    }
}
