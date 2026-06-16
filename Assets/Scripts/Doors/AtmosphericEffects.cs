using System.Collections;
using UnityEngine;

public class AtmosphericEffects : MonoBehaviour
{
    [SerializeField] ParticleSystem[] dustBursts;
    [SerializeField] ParticleSystem[] steamVents;
    [SerializeField] Light[] ambientLights;

    [SerializeField] float ambientPulseIntensity = 1.8f;
    [SerializeField] float ambientIdleIntensity  = 0.6f;

    [SerializeField] bool  enableFogDensityChange = false;
    [SerializeField] float fogOpenDensity   = 0.02f;
    [SerializeField] float fogClosedDensity = 0.08f;

    const float AmbientOpenIntensity = 1.0f;
    const float PulseDuration        = 1.4f;
    const float SteamFadeOutDuration = 0.5f;

    Coroutine _pulseRoutine;
    Coroutine _steamFadeRoutine;

    public void TriggerDoorOpen()
    {
        PlayDustBursts();
        EnableSteamVents(true);
        if (_steamFadeRoutine != null) { StopCoroutine(_steamFadeRoutine); _steamFadeRoutine = null; }
        StartAmbientPulse(true);
    }

    public void TriggerDoorClose()
    {
        PlayDustBursts();
        if (_steamFadeRoutine != null) StopCoroutine(_steamFadeRoutine);
        _steamFadeRoutine = StartCoroutine(FadeOutSteam());
        StartAmbientPulse(false);
    }

    public void SetAmbient(bool doorOpen)
    {
        if (_pulseRoutine != null) { StopCoroutine(_pulseRoutine); _pulseRoutine = null; }
        float target = doorOpen ? AmbientOpenIntensity : ambientIdleIntensity;
        SetAllAmbientIntensity(target);
        if (enableFogDensityChange)
            RenderSettings.fogDensity = doorOpen ? fogOpenDensity : fogClosedDensity;
    }

    void StartAmbientPulse(bool opening)
    {
        if (_pulseRoutine != null) StopCoroutine(_pulseRoutine);
        _pulseRoutine = StartCoroutine(AmbientPulse(opening));
    }

    IEnumerator AmbientPulse(bool opening)
    {
        float startIntensity = opening ? ambientIdleIntensity : AmbientOpenIntensity;
        float endIntensity   = opening ? AmbientOpenIntensity : ambientIdleIntensity;

        float elapsed = 0f;
        while (elapsed < PulseDuration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / PulseDuration);

            // Pulse through ambientPulseIntensity at the midpoint
            float intensity;
            if (rawT < 0.5f)
            {
                float t = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f).Evaluate(rawT * 2f);
                intensity = Mathf.Lerp(startIntensity, ambientPulseIntensity, t);
            }
            else
            {
                float t = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f).Evaluate((rawT - 0.5f) * 2f);
                intensity = Mathf.Lerp(ambientPulseIntensity, endIntensity, t);
            }

            SetAllAmbientIntensity(intensity);

            if (enableFogDensityChange)
            {
                float fogT = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f).Evaluate(rawT);
                RenderSettings.fogDensity = opening
                    ? Mathf.Lerp(fogClosedDensity, fogOpenDensity, fogT)
                    : Mathf.Lerp(fogOpenDensity, fogClosedDensity, fogT);
            }

            yield return null;
        }

        SetAllAmbientIntensity(endIntensity);
        if (enableFogDensityChange)
            RenderSettings.fogDensity = opening ? fogOpenDensity : fogClosedDensity;

        _pulseRoutine = null;
    }

    IEnumerator FadeOutSteam()
    {
        // Collect emission rates at start so we can scale down proportionally
        float elapsed = 0f;
        while (elapsed < SteamFadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / SteamFadeOutDuration);
            if (steamVents != null)
            {
                foreach (var ps in steamVents)
                {
                    if (ps == null) continue;
                    var emission = ps.emission;
                    // Lerp rate multiplier toward zero
                    emission.rateOverTimeMultiplier = Mathf.Lerp(1f, 0f, t);
                }
            }
            yield return null;
        }
        EnableSteamVents(false);
        // Reset multipliers so next open starts clean
        if (steamVents != null)
        {
            foreach (var ps in steamVents)
            {
                if (ps == null) continue;
                var emission = ps.emission;
                emission.rateOverTimeMultiplier = 1f;
            }
        }
        _steamFadeRoutine = null;
    }

    void PlayDustBursts()
    {
        if (dustBursts == null) return;
        foreach (var ps in dustBursts)
        {
            if (ps != null) ps.Play();
        }
    }

    void EnableSteamVents(bool enable)
    {
        if (steamVents == null) return;
        foreach (var ps in steamVents)
        {
            if (ps == null) continue;
            if (enable) ps.Play();
            else        ps.Stop();
        }
    }

    void SetAllAmbientIntensity(float intensity)
    {
        if (ambientLights == null) return;
        foreach (var l in ambientLights)
        {
            if (l != null) l.intensity = intensity;
        }
    }
}
