using System.Collections;
using UnityEngine;

public sealed class SplashSequence : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] HangarDoor exitDoor;

    [Header("Navigation")]
    [SerializeField] string nextScene = "MainMenu";

    [Header("Timing")]
    [SerializeField] float titleHoldDuration = 2.5f;
    [SerializeField] float logoDuration      = 1.8f;
    [SerializeField] bool  skipInEditor      = false;

    [Header("Logo")]
    [SerializeField] Transform logoRoot;
    [SerializeField] AnimationCurve logoScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Lighting")]
    [SerializeField] Light[] splashLights;

    [Header("Particles")]
    [SerializeField] ParticleSystem ambientParticles;

    [Header("Text")]
    [SerializeField] TextMesh[] subtitleTexts;

    [Header("Audio")]
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioClip   introMusic;

    const float LightFadeInDuration = 1.5f;
    const float OverallFadeInDuration = 2.0f;
    const float LightDimIntensity   = 0.3f;
    const float SubtitleFadeDuration = 0.5f;
    const float SubtitleGapDuration  = 0.3f;
    const float PulseDuration        = 0.8f;

    void Start()
    {
        StartCoroutine(RunSequence());
    }

    IEnumerator RunSequence()
    {
        VRFadeController fader = VRFadeController.Instance;
        if (fader != null)
            fader.SetBlack();

        SetLightsIntensity(0f);
        SetLogoScale(Vector3.zero);
        SetSubtitleAlpha(0f);

        if (skipInEditor && Application.isEditor)
        {
            yield return new WaitForSeconds(0.5f);
            BeginTransition();
            yield break;
        }

        if (ambientParticles != null)
            ambientParticles.Play();

        // Parallel: fade lights in over 1.5s and fade from black over 2s
        StartCoroutine(FadeLightsIn(LightFadeInDuration));
        if (fader != null)
            yield return StartCoroutine(fader.FadeFromBlack(OverallFadeInDuration));
        else
            yield return new WaitForSeconds(OverallFadeInDuration);

        PlayMusic();

        yield return StartCoroutine(AnimateLogoScale());

        yield return StartCoroutine(FadeInSubtitlesSequential());

        yield return StartCoroutine(PulseLights());

        yield return new WaitForSeconds(titleHoldDuration);

        BeginTransition();
    }

    void BeginTransition()
    {
        if (SceneTransitionManager.Instance != null)
        {
            if (exitDoor != null)
                SceneTransitionManager.Instance.TransitionTo(nextScene, exitDoor);
            else
                SceneTransitionManager.Instance.TransitionTo(nextScene);
        }
        else
        {
            Debug.LogWarning("[SplashSequence] SceneTransitionManager not found; loading scene directly.", this);
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);
        }
    }

    IEnumerator FadeLightsIn(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetLightsIntensity(Mathf.Lerp(0f, LightDimIntensity, t));
            yield return null;
        }

        SetLightsIntensity(LightDimIntensity);
    }

    IEnumerator AnimateLogoScale()
    {
        if (logoRoot == null)
            yield break;

        float elapsed = 0f;
        while (elapsed < logoDuration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / logoDuration);
            float curveT = logoScaleCurve.Evaluate(rawT);
            logoRoot.localScale = Vector3.one * curveT;
            yield return null;
        }

        logoRoot.localScale = Vector3.one;
    }

    IEnumerator FadeInSubtitlesSequential()
    {
        if (subtitleTexts == null) yield break;

        foreach (TextMesh tm in subtitleTexts)
        {
            if (tm == null) continue;

            Renderer r = tm.GetComponent<Renderer>();
            if (r == null) continue;

            float elapsed = 0f;
            while (elapsed < SubtitleFadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / SubtitleFadeDuration);
                Color c = r.material.color;
                c.a = t;
                r.material.color = c;
                yield return null;
            }

            Color final = r.material.color;
            final.a = 1f;
            r.material.color = final;

            yield return new WaitForSeconds(SubtitleGapDuration);
        }
    }

    IEnumerator PulseLights()
    {
        if (splashLights == null || splashLights.Length == 0) yield break;

        float baseline = LightDimIntensity;
        float peak     = baseline * 2f;
        float elapsed  = 0f;

        while (elapsed < PulseDuration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / PulseDuration);
            float intensity = rawT < 0.5f
                ? Mathf.Lerp(baseline, peak, rawT * 2f)
                : Mathf.Lerp(peak, baseline, (rawT - 0.5f) * 2f);
            SetLightsIntensity(intensity);
            yield return null;
        }

        SetLightsIntensity(baseline);
    }

    void SetLightsIntensity(float intensity)
    {
        if (splashLights == null) return;
        foreach (Light l in splashLights)
        {
            if (l != null) l.intensity = intensity;
        }
    }

    void SetLogoScale(Vector3 scale)
    {
        if (logoRoot != null)
            logoRoot.localScale = scale;
    }

    void SetSubtitleAlpha(float alpha)
    {
        if (subtitleTexts == null) return;
        foreach (TextMesh tm in subtitleTexts)
        {
            if (tm == null) continue;
            Renderer r = tm.GetComponent<Renderer>();
            if (r == null) continue;
            Color c = r.material.color;
            c.a = alpha;
            r.material.color = c;
        }
    }

    void PlayMusic()
    {
        if (musicSource == null || introMusic == null) return;
        musicSource.clip = introMusic;
        musicSource.Play();
    }
}
