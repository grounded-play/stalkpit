using System.Collections;
using UnityEngine;

/// <summary>
/// Drives the atmospheric entry crash sequence at game start.
/// Player begins in an intact flying cockpit at altitude, then crashes onto the surface.
/// </summary>
public sealed class CrashSequenceController : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] Transform    playerRigRoot;
    [SerializeField] GameObject   intactCockpit;          // high-altitude cockpit group
    [SerializeField] GameObject   surfaceWorldRoot;       // planet surface group
    [SerializeField] Transform    crashSiteSpawnPoint;

    [Header("Siren Lights")]
    [SerializeField] Light[]      alarmLights;
    [SerializeField] float        sirenFlashHz = 2.2f;

    [Header("Audio")]
    [SerializeField] AudioSource  audioSource;
    [SerializeField] AudioClip    sirenClip;
    [SerializeField] AudioClip    crashImpactClip;

    [Header("Camera Shake")]
    [SerializeField] Transform    cameraShakeTarget;      // usually the camera or VR rig
    [SerializeField] float        shakeAmplitude  = 0.22f;
    [SerializeField] float        shakeDuration   = 5.5f;

    [Header("Timing")]
    [SerializeField] float        turbulenceSeconds = 6f;
    [SerializeField] float        fadeOutSeconds    = 1.0f;
    [SerializeField] float        blackHoldSeconds  = 0.6f;
    [SerializeField] float        dazeSwaySeconds   = 3.0f;

    // Internal state
    bool _sequenceStarted;

    void Start()
    {
        // Surface world starts disabled; cockpit active at altitude
        if (surfaceWorldRoot != null) surfaceWorldRoot.SetActive(false);
        if (intactCockpit    != null) intactCockpit.SetActive(true);

        // Place player inside the high-altitude cockpit
        if (playerRigRoot != null && intactCockpit != null)
            playerRigRoot.position = intactCockpit.transform.position + new Vector3(0f, 0.9f, 0f);

        StartCoroutine(RunCrashSequence());
    }

    IEnumerator RunCrashSequence()
    {
        _sequenceStarted = true;

        // Phase 1 — Turbulence + alarms
        if (audioSource != null && sirenClip != null)
        {
            audioSource.clip   = sirenClip;
            audioSource.loop   = true;
            audioSource.volume = 0.7f;
            audioSource.Play();
        }

        float elapsed = 0f;
        while (elapsed < turbulenceSeconds)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / turbulenceSeconds;

            // Increasing shake
            float mag = shakeAmplitude * t;
            if (cameraShakeTarget != null)
                cameraShakeTarget.localPosition = new Vector3(
                    Random.Range(-mag, mag),
                    Random.Range(-mag * 0.5f, mag * 0.5f),
                    0f);

            // Flash alarm lights
            if (alarmLights != null)
            {
                bool on = ((int)(elapsed * sirenFlashHz) % 2) == 0;
                foreach (var l in alarmLights)
                    if (l != null) l.enabled = on;
            }

            yield return null;
        }

        // Phase 2 — Fade to black
        float fadeElapsed = 0f;
        while (fadeElapsed < fadeOutSeconds)
        {
            fadeElapsed += Time.deltaTime;
            // VRFadeController drives the actual fade if present
            if (VRFadeController.Instance != null)
                VRFadeController.Instance.SetFade(fadeElapsed / fadeOutSeconds);
            yield return null;
        }

        // Phase 3 — Crash impact (black screen)
        if (audioSource != null) audioSource.Stop();
        if (audioSource != null && crashImpactClip != null)
        {
            audioSource.PlayOneShot(crashImpactClip, 1.0f);
        }

        // Swap scene: disable cockpit, enable surface
        if (intactCockpit    != null) intactCockpit.SetActive(false);
        if (surfaceWorldRoot != null) surfaceWorldRoot.SetActive(true);

        // Reset camera shake position
        if (cameraShakeTarget != null)
            cameraShakeTarget.localPosition = Vector3.zero;

        // Turn off alarms
        if (alarmLights != null)
            foreach (var l in alarmLights) if (l != null) l.enabled = false;

        yield return new WaitForSeconds(blackHoldSeconds);

        // Phase 4 — Fade back in (dazed)
        float reviveElapsed = 0f;
        while (reviveElapsed < fadeOutSeconds)
        {
            reviveElapsed += Time.deltaTime;
            if (VRFadeController.Instance != null)
                VRFadeController.Instance.SetFade(1f - reviveElapsed / fadeOutSeconds);
            yield return null;
        }
        if (VRFadeController.Instance != null)
            VRFadeController.Instance.SetFade(0f);

        // Phase 5 — Dazed sway (camera rolls as player "comes to")
        float dazeElapsed = 0f;
        while (dazeElapsed < dazeSwaySeconds)
        {
            dazeElapsed += Time.deltaTime;
            float sway = Mathf.Sin(dazeElapsed * 1.3f) * Mathf.Lerp(6f, 0f, dazeElapsed / dazeSwaySeconds);
            if (cameraShakeTarget != null)
                cameraShakeTarget.localRotation = Quaternion.Euler(0f, 0f, sway);
            yield return null;
        }
        if (cameraShakeTarget != null)
            cameraShakeTarget.localRotation = Quaternion.identity;

        // Start mission loop
        if (SurfaceWorldManager.Instance != null)
            SurfaceWorldManager.Instance.StartMission();
     }
}
