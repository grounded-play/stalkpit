using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit.UI;
using XRInputDevice = UnityEngine.XR.InputDevice;

// Lightweight boot manager for the menu scene.
// Unlike HybridInitializationManager, it never deactivates the desktop rig
// during XR probing, so the camera is always live.
[DefaultExecutionOrder(-9000)]
public sealed class MenuBoot : MonoBehaviour
{
    [Header("Rigs")]
    public GameObject desktopRigRoot;
    public GameObject vrRigRoot;

    [Header("Camera")]
    public Camera desktopCamera;

    [Header("VR UI")]
    public XRUIInputModule          xrInputModule;
    public InputSystemUIInputModule desktopInputModule;
    public CinemachineBrain         cinemachineBrain;

    [Header("Reticle")]
    public Sprite reticleSprite;

    IEnumerator Start()
    {
        // Desktop rig is on by default — cursor immediately visible for menu.
        if (desktopRigRoot) desktopRigRoot.SetActive(true);
        if (vrRigRoot)      vrRigRoot.SetActive(false);

        if (desktopCamera != null)
        {
            // Only add mouse-look if the scene builder didn't already wire CockpitMouseLook
            var camGO = desktopCamera.gameObject;
            if (camGO.GetComponent<CockpitMouseLook>() == null && camGO.GetComponent<MenuDesktopMouseLook>() == null)
                camGO.AddComponent<MenuDesktopMouseLook>();
            if (camGO.GetComponent<DesktopReticleInteraction>() == null)
            {
                var reticle = camGO.AddComponent<DesktopReticleInteraction>();
                reticle.reticleSprite = reticleSprite;
            }
        }

        // Attempt XR loader init in the background (doesn't block rendering).
        var manager = XRGeneralSettings.Instance != null
            ? XRGeneralSettings.Instance.Manager : null;

#if UNITY_EDITOR && !UNITY_EDITOR_WIN
        // Bypass XR loader initialization in Linux editor to avoid DllNotFoundException
#else
        if (manager != null && manager.activeLoader == null)
            manager.InitializeLoaderSync();
#endif

        if (manager != null && manager.activeLoader != null)
        {
            manager.StartSubsystems();
            yield return null; // one frame for XR to report head device

            var heads = new System.Collections.Generic.List<XRInputDevice>(4);
            InputDevices.GetDevicesAtXRNode(XRNode.Head, heads);
            bool vrDetected = false;
            for (int i = 0; i < heads.Count; i++)
            {
                var d = heads[i];
                if (!d.isValid) continue;
                var ch = d.characteristics;
                if ((ch & InputDeviceCharacteristics.HeadMounted) != 0 &&
                    (ch & InputDeviceCharacteristics.TrackedDevice) != 0)
                {
                    vrDetected = true;
                    break;
                }
            }

            if (vrDetected)
            {
                if (vrRigRoot)      vrRigRoot.SetActive(true);
                if (desktopRigRoot) desktopRigRoot.SetActive(false);
                Cursor.visible = false;

                // Disable Cinemachine so it doesn't compete with XR camera pose
                if (cinemachineBrain != null) cinemachineBrain.enabled = false;

                // Switch UI input modules: XR on, desktop off
                if (xrInputModule     != null) xrInputModule.enabled     = true;
                if (desktopInputModule != null) desktopInputModule.enabled = false;

                Debug.Log("[MenuBoot] VR detected — switched to VR rig.");
                yield break;
            }

            // No VR found — stop XR to avoid overhead.
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        Debug.Log("[MenuBoot] Desktop mode.");
    }
}
