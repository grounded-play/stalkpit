using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupMainMenuTransition
{
    [MenuItem("StalkPit/Setup Main Menu Transition Door")]
    public static void Run()
    {
        // ── 1. Open scene ────────────────────────────────────────────────────
        var scene = EditorSceneManager.OpenScene(
            "Assets/Scenes/MainMenu.unity",
            OpenSceneMode.Single);
        Debug.Log($"[Transition Setup] Scene: {scene.name}  roots={scene.rootCount}");

        // ── 2. Locate camera ─────────────────────────────────────────────────
        Camera desktopCam = null;
        foreach (var go in scene.GetRootGameObjects())
        {
            var c = go.GetComponentInChildren<Camera>(true);
            if (c != null) { desktopCam = c; break; }
        }
        if (desktopCam == null)
        {
            Debug.LogError("[Transition Setup] No camera found — aborting.");
            return;
        }
        Debug.Log($"[Transition Setup] Camera: {desktopCam.name}");

        // ── 3. PneumaticDoor rig (camera-space overlay) ──────────────────────
        //   Find or create the rig parented to the camera.
        Transform rigT = desktopCam.transform.Find("TransitionDoorRig");
        GameObject rigGO;
        if (rigT != null)
        {
            rigGO = rigT.gameObject;
            Debug.Log("[Transition Setup] Found existing TransitionDoorRig");
        }
        else
        {
            rigGO = new GameObject("TransitionDoorRig");
            rigGO.transform.SetParent(desktopCam.transform, false);
            Debug.Log("[Transition Setup] Created TransitionDoorRig");
        }
        // Sit just past the near-clip plane so it occludes everything
        rigGO.transform.localPosition = new Vector3(0f, 0f, 0.35f);
        rigGO.transform.localRotation = Quaternion.identity;
        rigGO.transform.localScale    = Vector3.one;

        // Metal panel material
        var metalMat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
        {
            name = "DoorPanelMetal"
        };
        metalMat.SetColor("_BaseColor", new Color(0.06f, 0.08f, 0.07f));
        metalMat.SetFloat("_Metallic",   0.9f);
        metalMat.SetFloat("_Smoothness", 0.5f);

        // Emissive seam material
        var seamMat = new Material(Shader.Find("Universal Render Pipeline/Lit"))
        {
            name = "DoorSeamGlow"
        };
        seamMat.SetColor("_BaseColor", new Color(0.04f, 0.04f, 0.04f));
        seamMat.SetFloat("_Metallic",   0.3f);
        seamMat.SetFloat("_Smoothness", 0.2f);
        seamMat.EnableKeyword("_EMISSION");
        seamMat.SetColor("_EmissionColor", new Color(0f, 1f, 0.4f) * 2.5f);

        // Left panel — open position: x = -0.115; closed position: x = 0
        var leftGO  = GetOrCreatePanel(rigGO.transform, "DoorPanel_L");
        leftGO.transform.localPosition = new Vector3(-0.115f, 0f, 0f);
        leftGO.transform.localScale    = new Vector3(0.23f, 0.18f, 0.008f);
        leftGO.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Right panel
        var rightGO = GetOrCreatePanel(rigGO.transform, "DoorPanel_R");
        rightGO.transform.localPosition = new Vector3(0.115f, 0f, 0f);
        rightGO.transform.localScale    = new Vector3(0.23f, 0.18f, 0.008f);
        rightGO.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Center seam glow strip
        var seamGO = GetOrCreatePanel(rigGO.transform, "DoorSeam");
        seamGO.transform.localPosition = new Vector3(0f, 0f, -0.001f);
        seamGO.transform.localScale    = new Vector3(0.003f, 0.18f, 0.002f);
        seamGO.GetComponent<Renderer>().sharedMaterial = seamMat;

        // Warning point light
        var existingLightT = rigGO.transform.Find("DoorWarningLight");
        if (existingLightT != null)
        {
            Object.DestroyImmediate(existingLightT.gameObject);
        }
        var lightGO = new GameObject("DoorWarningLight");
        lightGO.transform.SetParent(rigGO.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0f, -0.08f);
        var wLight = lightGO.AddComponent<Light>();
        wLight.type      = LightType.Point;
        wLight.color     = new Color(0f, 1f, 0.4f);
        wLight.intensity = 0f;
        wLight.range     = 0.6f;
        wLight.shadows   = LightShadows.None;

        // ── 4. PneumaticDoorController ───────────────────────────────────────
        var pdc = rigGO.GetComponent<PneumaticDoorController>()
                  ?? rigGO.AddComponent<PneumaticDoorController>();
        SetPrivate(pdc, "leftDoorPanel",  leftGO.transform);
        SetPrivate(pdc, "rightDoorPanel", rightGO.transform);
        SetPrivate(pdc, "slideDistance",  0.115f);
        SetPrivate(pdc, "actionSpeed",    3.5f);
        SetPrivate(pdc, "warningLight",   wLight);
        SetPrivate(pdc, "closedColor",    new Color(0f, 1f, 0.4f));
        SetPrivate(pdc, "loadingColor",   new Color(1f, 0.55f, 0.05f));
        SetPrivate(pdc, "pulseSpeed",     4.5f);
        Debug.Log("[Transition Setup] PneumaticDoorController wired");

        // ── 5. TransitionManager (persistent singleton) ──────────────────────
        GameObject tmGO = null;
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "TransitionManager") { tmGO = go; break; }
        if (tmGO == null)
        {
            tmGO = new GameObject("TransitionManager");
            Debug.Log("[Transition Setup] Created TransitionManager GO");
        }
        var tm = tmGO.GetComponent<TransitionManager>()
                 ?? tmGO.AddComponent<TransitionManager>();
        SetPrivate(tm, "doorController", pdc);
        Debug.Log("[Transition Setup] TransitionManager wired");

        // ── 6. MainMenuController ────────────────────────────────────────────
        GameObject mmcGO = null;
        foreach (var go in scene.GetRootGameObjects())
            if (go.name == "MenuManager" || go.name == "MainMenuController")
            { mmcGO = go; break; }
        if (mmcGO == null)
        {
            mmcGO = new GameObject("MenuManager");
            Debug.Log("[Transition Setup] Created MenuManager GO");
        }
        var mmc = mmcGO.GetComponent<MainMenuController>()
                  ?? mmcGO.AddComponent<MainMenuController>();
        SetPrivate(mmc, "gameSceneName", "SampleScene");
        Debug.Log("[Transition Setup] MainMenuController wired");

        // ── 7. Save ──────────────────────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log(saved
            ? "[Transition Setup] ✓ Scene saved successfully."
            : "[Transition Setup] ✗ Scene save FAILED.");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static GameObject GetOrCreatePanel(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        return go;
    }

    static void SetPrivate(object obj, string fieldName, object value)
    {
        var fi = obj.GetType().GetField(fieldName,
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        if (fi != null)
            fi.SetValue(obj, value);
        else
            Debug.LogWarning($"[Transition Setup] Field not found: {fieldName} on {obj.GetType().Name}");
    }
}
