using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using XRCommonUsages = UnityEngine.XR.CommonUsages;
using XRInputDevice = UnityEngine.XR.InputDevice;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-10000)]
public sealed class HybridInitializationManager : MonoBehaviour
{
    public enum HybridMode
    {
        Unknown,
        Desktop,
        VR
    }

    [Header("Rig Roots")]
    public GameObject vrRigRoot;
    public GameObject desktopRigRoot;

    [Header("Presentation")]
    [SerializeField] Vector2 referenceCanvasResolution = new Vector2(1920f, 1080f);
    [SerializeField] CanvasScaler[] managedCanvasScalers = Array.Empty<CanvasScaler>();
    [SerializeField] Camera[] vrStereoCameras = Array.Empty<Camera>();
    [SerializeField] Camera desktopCamera;

    [Header("Desktop Input")]
    [Tooltip("Optional project action asset. If omitted or missing actions, runtime-only WASD and MouseLook actions are created.")]
    public InputActionAsset desktopInputActions;
    public string desktopActionMapName = "Player";
    public string desktopMoveActionName = "Move";
    public string desktopLookActionName = "Look";

    [Header("XR UI")]
    public XRUIInputModule xrUiInputModule;
    public BaseInputModule desktopUiInputModule;
    public XRRayInteractor[] trackedXrPointers = Array.Empty<XRRayInteractor>();
    public TrackedDeviceGraphicRaycaster[] xrCanvasRaycasters = Array.Empty<TrackedDeviceGraphicRaycaster>();
    public GraphicRaycaster[] desktopCanvasRaycasters = Array.Empty<GraphicRaycaster>();

    [Header("Boot")]
    [Min(0)] public int hmdDevicePollFrames = 3;
    public bool initializeXRLoaderIfNeeded = true;
    public bool startXRSubsystemsIfNeeded = true;
    public bool requireTrackedHeadPose = true;
    public bool allowSimulatedHmdInEditor;
    public bool logModeSelection = true;

    public HybridMode CurrentMode { get; private set; } = HybridMode.Unknown;
    public InputAction DesktopMoveAction => desktopMoveAction;
    public InputAction DesktopLookAction => desktopLookAction;

    readonly List<XRInputDevice> headDevices = new List<XRInputDevice>(4);
    readonly List<IUIInteractor> registeredUiInteractors = new List<IUIInteractor>(2);

    InputActionMap desktopActionMap;
    InputActionMap runtimeDesktopActionMap;
    InputAction desktopMoveAction;
    InputAction desktopLookAction;
    InputBinding? previousDesktopBindingMask;
    bool desktopActionMapWasEnabled;
    bool desktopInputBoundFromAsset;

    IEnumerator Start()
    {
        Application.runInBackground = true;
        ConfigureCanvasScalers();

        // Keep only one rig alive during boot. This prevents a mono desktop camera and XR stereo cameras
        // from submitting duplicate view/projection matrices or performing overlapping culling work.
        SetRootActiveSafely(vrRigRoot, false);
        SetRootActiveSafely(desktopRigRoot, false);

        // XRManagerSettings.InitializeLoaderSync must run after Start has yielded once in manual setups,
        // because Unity's graphics device must be ready before the OpenXR loader can be validated.
        yield return null;

        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null)
        {
            ActivateDesktopMode("XRGeneralSettings or XRManagerSettings is missing.");
            yield break;
        }

#if UNITY_EDITOR && !UNITY_EDITOR_WIN
        // Bypass XR loader initialization in Linux editor to avoid DllNotFoundException
#else
        if (manager.activeLoader == null && initializeXRLoaderIfNeeded)
        {
            manager.InitializeLoaderSync();
        }
#endif

        // XR Management 4.6 exposes InitializeLoaderSync as void. The supported success check is whether
        // an active loader exists immediately after initialization completes.
        if (manager.activeLoader == null)
        {
            ActivateDesktopMode("No XR loader initialized.");
            yield break;
        }

        if (startXRSubsystemsIfNeeded)
        {
            manager.StartSubsystems();
        }

        var maxPollFrames = Mathf.Max(0, hmdDevicePollFrames);
        for (var frame = 0; frame <= maxPollFrames; frame++)
        {
            if (IsTrackedPhysicalHmdAvailable(manager))
            {
                ActivateVRMode();
                yield break;
            }

            yield return null;
        }

        ActivateDesktopMode("XR loader initialized, but no actively tracked physical HMD head device was found.");
    }

    void OnDisable()
    {
        UnregisterTrackedPointers();
        DisableDesktopInput();
    }

    void ActivateVRMode()
    {
        CurrentMode = HybridMode.VR;
        DisableDesktopInput();
        ConfigureCameraTargets(true);
        ConfigureUIForVR(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        SetRootActiveSafely(desktopRigRoot, false);
        SetRootActiveSafely(vrRigRoot, true);

        if (logModeSelection)
        {
            Debug.Log("HybridInitializationManager selected VR Mode: XR loader and tracked HMD are active.", this);
        }
    }

    void ActivateDesktopMode(string reason)
    {
        CurrentMode = HybridMode.Desktop;
        ConfigureUIForVR(false);
        ConfigureCameraTargets(false);

        SetRootActiveSafely(vrRigRoot, false);
        ShutdownXRRuntime();
        SetRootActiveSafely(desktopRigRoot, true);

        ApplyDesktopPresentationDefaults();
        BindDesktopInput();

        // Locked is intentional for desktop MouseLook. XR is fully stopped first, so no hidden HMD pose
        // polling or eye texture submission keeps running behind the flat camera.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (logModeSelection)
        {
            Debug.Log($"HybridInitializationManager selected Desktop Mode: {reason}", this);
        }
    }

    bool IsTrackedPhysicalHmdAvailable(XRManagerSettings manager)
    {
        var loader = manager.activeLoader;
        if (loader == null)
        {
            return false;
        }

        var displaySubsystem = loader.GetLoadedSubsystem<XRDisplaySubsystem>();
        var inputSubsystem = loader.GetLoadedSubsystem<XRInputSubsystem>();
        if (displaySubsystem == null || inputSubsystem == null || !displaySubsystem.running || !inputSubsystem.running)
        {
            return false;
        }

        // Reuse the same List<InputDevice> every poll. The bounded boot poll avoids per-frame GC while still
        // giving OpenXR a few frames to surface the head node after subsystems start.
        InputDevices.GetDevicesAtXRNode(XRNode.Head, headDevices);
        for (var i = 0; i < headDevices.Count; i++)
        {
            var device = headDevices[i];
            if (!device.isValid || IsRejectedSimulationDevice(device))
            {
                continue;
            }

            var characteristics = device.characteristics;
            var isHeadMounted = (characteristics & InputDeviceCharacteristics.HeadMounted) != 0;
            var isTrackedDevice = (characteristics & InputDeviceCharacteristics.TrackedDevice) != 0;
            if (!isHeadMounted || !isTrackedDevice)
            {
                continue;
            }

            if (!requireTrackedHeadPose)
            {
                return true;
            }

            if (device.TryGetFeatureValue(XRCommonUsages.isTracked, out var isTracked) && !isTracked)
            {
                continue;
            }

            if (device.TryGetFeatureValue(XRCommonUsages.trackingState, out var trackingState) &&
                (trackingState & (InputTrackingState.Position | InputTrackingState.Rotation)) != 0)
            {
                return true;
            }

            if (device.TryGetFeatureValue(XRCommonUsages.devicePosition, out _) ||
                device.TryGetFeatureValue(XRCommonUsages.deviceRotation, out _))
            {
                return true;
            }
        }

        return false;
    }

    bool IsRejectedSimulationDevice(XRInputDevice device)
    {
        if (allowSimulatedHmdInEditor)
        {
            return false;
        }

        var deviceName = device.name ?? string.Empty;
        return ContainsOrdinalIgnoreCase(deviceName, "simulated") ||
            ContainsOrdinalIgnoreCase(deviceName, "simulator") ||
            ContainsOrdinalIgnoreCase(deviceName, "mock");
    }

    void ShutdownXRRuntime()
    {
        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null || manager.activeLoader == null)
        {
            return;
        }

        manager.StopSubsystems();
        manager.DeinitializeLoader();
    }

    void ConfigureUIForVR(bool useVr)
    {
        if (xrUiInputModule != null)
        {
            xrUiInputModule.enabled = useVr;
            xrUiInputModule.enableXRInput = useVr;
            xrUiInputModule.enableMouseInput = !useVr;
            xrUiInputModule.enableTouchInput = !useVr;

            if (useVr)
            {
                RegisterTrackedPointers();
            }
            else
            {
                UnregisterTrackedPointers();
            }
        }

        if (desktopUiInputModule != null)
        {
            desktopUiInputModule.enabled = !useVr;
        }

        SetBehaviourArrayEnabled(xrCanvasRaycasters, useVr);
        SetBehaviourArrayEnabled(desktopCanvasRaycasters, !useVr);
    }

    void RegisterTrackedPointers()
    {
        UnregisterTrackedPointers();
        if (xrUiInputModule == null || trackedXrPointers == null)
        {
            return;
        }

        for (var i = 0; i < trackedXrPointers.Length; i++)
        {
            var pointer = trackedXrPointers[i];
            if (pointer == null || pointer is not IUIInteractor uiInteractor)
            {
                continue;
            }

            pointer.enabled = true;
            xrUiInputModule.RegisterInteractor(uiInteractor);
            registeredUiInteractors.Add(uiInteractor);
        }
    }

    void UnregisterTrackedPointers()
    {
        if (xrUiInputModule != null)
        {
            for (var i = 0; i < registeredUiInteractors.Count; i++)
            {
                xrUiInputModule.UnregisterInteractor(registeredUiInteractors[i]);
            }
        }

        registeredUiInteractors.Clear();
    }

    void BindDesktopInput()
    {
        DisableDesktopInput();

        desktopActionMap = desktopInputActions != null ? desktopInputActions.FindActionMap(desktopActionMapName, false) : null;
        desktopMoveAction = desktopActionMap != null ? desktopActionMap.FindAction(desktopMoveActionName, false) : null;
        desktopLookAction = desktopActionMap != null ? desktopActionMap.FindAction(desktopLookActionName, false) : null;

        if (desktopActionMap != null && desktopMoveAction != null && desktopLookAction != null)
        {
            desktopInputBoundFromAsset = true;
            desktopActionMapWasEnabled = desktopActionMap.enabled;
            previousDesktopBindingMask = desktopActionMap.bindingMask;
            desktopActionMap.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            desktopActionMap.Enable();
            return;
        }

        runtimeDesktopActionMap = new InputActionMap("Hybrid Desktop Runtime");
        desktopMoveAction = runtimeDesktopActionMap.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        desktopMoveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/a")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/d")
            .With("Right", "<Keyboard>/rightArrow");

        desktopLookAction = runtimeDesktopActionMap.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
        runtimeDesktopActionMap.Enable();
    }

    void DisableDesktopInput()
    {
        if (desktopInputBoundFromAsset && desktopActionMap != null)
        {
            desktopActionMap.bindingMask = previousDesktopBindingMask;
            if (!desktopActionMapWasEnabled)
            {
                desktopActionMap.Disable();
            }
        }

        if (runtimeDesktopActionMap != null)
        {
            runtimeDesktopActionMap.Disable();
            runtimeDesktopActionMap.Dispose();
            runtimeDesktopActionMap = null;
        }

        desktopInputBoundFromAsset = false;
        desktopActionMap = null;
        desktopMoveAction = null;
        desktopLookAction = null;
        previousDesktopBindingMask = null;
    }

    void ConfigureCameraTargets(bool useVr)
    {
        var fullViewport = new Rect(0f, 0f, 1f, 1f);

        if (vrStereoCameras != null)
        {
            for (var i = 0; i < vrStereoCameras.Length; i++)
            {
                var xrCamera = vrStereoCameras[i];
                if (xrCamera == null)
                {
                    continue;
                }

                xrCamera.stereoTargetEye = StereoTargetEyeMask.Both;
                xrCamera.rect = fullViewport;
            }
        }

        if (desktopCamera != null)
        {
            desktopCamera.stereoTargetEye = StereoTargetEyeMask.None;
            desktopCamera.rect = fullViewport;
        }
    }

    void ConfigureCanvasScalers()
    {
        if (managedCanvasScalers == null)
        {
            return;
        }

        for (var i = 0; i < managedCanvasScalers.Length; i++)
        {
            var scaler = managedCanvasScalers[i];
            if (scaler == null)
            {
                continue;
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceCanvasResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }
    }

    void ApplyDesktopPresentationDefaults()
    {
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.SetResolution((int)referenceCanvasResolution.x, (int)referenceCanvasResolution.y, FullScreenMode.Windowed);
    }

    void SetRootActiveSafely(GameObject root, bool active)
    {
        if (root == null || root.activeSelf == active)
        {
            return;
        }

        if (!active && (root == gameObject || transform.IsChildOf(root.transform)))
        {
            Debug.LogWarning($"HybridInitializationManager cannot deactivate '{root.name}' because this manager is inside it. Place the manager on a neutral bootstrap object outside both rig roots.", this);
            return;
        }

        root.SetActive(active);
    }

    static void SetBehaviourArrayEnabled<T>(T[] behaviours, bool enabled) where T : Behaviour
    {
        if (behaviours == null)
        {
            return;
        }

        for (var i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null)
            {
                behaviours[i].enabled = enabled;
            }
        }
    }

    static bool ContainsOrdinalIgnoreCase(string value, string fragment)
    {
        return value.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
