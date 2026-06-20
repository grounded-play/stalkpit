using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using XRInputDevice = UnityEngine.XR.InputDevice;

/// <summary>
/// Lightweight VR detection for the Splash scene. Stores result in static IsVR
/// so downstream scenes (MainMenu via MenuBoot) can short-circuit their own probes.
/// Run at -9000 so it fires before SplashSequence (-5000 from VRFadeController).
/// </summary>
[DefaultExecutionOrder(-9000)]
public sealed class SplashBoot : MonoBehaviour
{
    public static bool IsVR { get; private set; }
    public static bool DetectionComplete { get; private set; }

    IEnumerator Start()
    {
        DetectionComplete = false;

        var manager = XRGeneralSettings.Instance != null
            ? XRGeneralSettings.Instance.Manager : null;

#if !(UNITY_EDITOR && !UNITY_EDITOR_WIN)
        if (manager != null && manager.activeLoader == null)
            manager.InitializeLoaderSync();
#endif

        if (manager != null && manager.activeLoader != null)
        {
            manager.StartSubsystems();
            yield return null; // one frame for XR to surface head node

            var heads = new List<XRInputDevice>(4);
            InputDevices.GetDevicesAtXRNode(XRNode.Head, heads);

            for (int i = 0; i < heads.Count; i++)
            {
                var d = heads[i];
                if (!d.isValid) continue;
                var ch = d.characteristics;
                if ((ch & InputDeviceCharacteristics.HeadMounted) != 0 &&
                    (ch & InputDeviceCharacteristics.TrackedDevice) != 0)
                {
                    IsVR = true;
                    DetectionComplete = true;
                    Debug.Log("[SplashBoot] VR headset detected — IsVR = true.");
                    yield break;
                }
            }

            // No HMD found — shut down XR to avoid idle overhead.
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        IsVR = false;
        DetectionComplete = true;
        Debug.Log("[SplashBoot] No VR headset — running in desktop mode.");
    }
}
