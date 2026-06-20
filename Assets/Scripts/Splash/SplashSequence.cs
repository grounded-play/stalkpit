using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SplashSequence : MonoBehaviour
{
    [Header("Dev Splash Overlay")]
    [SerializeField] CanvasGroup devSplashGroup;
    [SerializeField] float devSplashFadeIn  = 0.55f;
    [SerializeField] float devSplashHold    = 2.0f;
    [SerializeField] float devSplashFadeOut = 0.55f;

    [Header("Scene References")]
    [SerializeField] HangarDoor exitDoor;

    [Header("Navigation")]
    [SerializeField] string nextScene = "MainMenu";

    [Header("Timing")]
    [SerializeField] float titleHoldDuration = 2.5f;
    [SerializeField] float logoDuration      = 1.8f;
    [SerializeField] bool  skipInEditor      = true;

    [Header("Logo")]
    [SerializeField] Transform logoRoot;
    [SerializeField] AnimationCurve logoScaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Lighting")]
    [SerializeField] Light[] splashLights;

    [Header("Particles")]
    [SerializeField] ParticleSystem ambientParticles;

    [Header("Text")]
    [SerializeField] TextMeshPro[] subtitleTexts;

    [Header("Audio")]
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioClip   introMusic;

    const float LightFadeInDuration  = 1.5f;
    const float OverallFadeInDuration = 2.0f;
    const float LightDimIntensity    = 0.3f;
    const float SubtitleFadeDuration  = 0.5f;
    const float SubtitleGapDuration   = 0.3f;
    const float PulseDuration         = 0.8f;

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

        // ── Dev company splash ────────────────────────────────────────────────
        // The dev splash overlay sits in Screen Space - Overlay and renders on
        // top of the VRFadeController's black quad, so this always shows first.
        if (devSplashGroup != null)
            yield return StartCoroutine(PlayDevSplash());

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIBoot();

        // ── Main 3D splash sequence ───────────────────────────────────────────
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

    IEnumerator PlayDevSplash()
    {
        if (devSplashGroup == null) yield break;

        devSplashGroup.alpha = 0f;
        devSplashGroup.gameObject.SetActive(true);
        devSplashGroup.interactable = false;
        devSplashGroup.blocksRaycasts = false;

        // Fade in
        float elapsed = 0f;
        while (elapsed < devSplashFadeIn)
        {
            elapsed += Time.deltaTime;
            devSplashGroup.alpha = Mathf.Clamp01(elapsed / devSplashFadeIn);
            yield return null;
        }
        devSplashGroup.alpha = 1f;

        yield return new WaitForSeconds(devSplashHold);

        // Fade out
        elapsed = 0f;
        while (elapsed < devSplashFadeOut)
        {
            elapsed += Time.deltaTime;
            devSplashGroup.alpha = 1f - Mathf.Clamp01(elapsed / devSplashFadeOut);
            yield return null;
        }
        devSplashGroup.alpha = 0f;
        devSplashGroup.gameObject.SetActive(false);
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
            float rawT  = Mathf.Clamp01(elapsed / logoDuration);
            float curveT = logoScaleCurve.Evaluate(rawT);
            logoRoot.localScale = Vector3.one * curveT;
            yield return null;
        }

        logoRoot.localScale = Vector3.one;
    }

    IEnumerator FadeInSubtitlesSequential()
    {
        if (subtitleTexts == null) yield break;

        foreach (TextMeshPro tmp in subtitleTexts)
        {
            if (tmp == null) continue;

            float elapsed = 0f;
            while (elapsed < SubtitleFadeDuration)
            {
                elapsed += Time.deltaTime;
                tmp.alpha = Mathf.Clamp01(elapsed / SubtitleFadeDuration);
                yield return null;
            }
            tmp.alpha = 1f;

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
        foreach (TextMeshPro tmp in subtitleTexts)
        {
            if (tmp != null) tmp.alpha = alpha;
        }
    }

    void PlayMusic()
    {
        if (musicSource == null || introMusic == null) return;
        musicSource.clip = introMusic;
        musicSource.Play();
    }
}
