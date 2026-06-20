using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class LoadingScreenController : MonoBehaviour
{
    [Header("Progress Bar")]
    [SerializeField] Transform progressBarFill;

    [Header("Text")]
    [SerializeField] TextMeshPro loadingText;

    [Header("Lighting")]
    [SerializeField] Light loadingLight;

    [Header("Particles")]
    [SerializeField] ParticleSystem loadingParticles;

    string _currentLabel = "LOADING";
    Coroutine _pulseRoutine;

    void Awake()
    {
        gameObject.SetActive(false);
    }

    public void Show(string label = "LOADING")
    {
        _currentLabel = label;
        gameObject.SetActive(true);

        SetFill(0f);

        if (loadingText != null)
            loadingText.text = label;

        if (loadingParticles != null)
            loadingParticles.Play();

        if (_pulseRoutine != null)
            StopCoroutine(_pulseRoutine);

        _pulseRoutine = StartCoroutine(PulseRoutine());
    }

    public void UpdateProgress(float t)
    {
        t = Mathf.Clamp01(t);
        SetFill(t);

        if (loadingText != null)
        {
            int pct = Mathf.RoundToInt(t * 100f);
            loadingText.text = $"{_currentLabel}... {pct}%";
        }
    }

    public void Hide()
    {
        if (_pulseRoutine != null)
        {
            StopCoroutine(_pulseRoutine);
            _pulseRoutine = null;
        }

        if (loadingParticles != null)
            loadingParticles.Stop();

        gameObject.SetActive(false);
    }

    IEnumerator PulseRoutine()
    {
        const float MinIntensity  = 0.5f;
        const float MaxIntensity  = 1.5f;
        const float CycleDuration = 0.6f;

        while (true)
        {
            float elapsed = 0f;
            while (elapsed < CycleDuration)
            {
                elapsed += Time.deltaTime;
                float pingPong = Mathf.PingPong(elapsed, CycleDuration * 0.5f) / (CycleDuration * 0.5f);
                float intensity = Mathf.Lerp(MinIntensity, MaxIntensity, pingPong);
                if (loadingLight != null)
                    loadingLight.intensity = intensity;
                yield return null;
            }
        }
    }

    void SetFill(float t)
    {
        if (progressBarFill == null) return;
        Vector3 s = progressBarFill.localScale;
        s.x = Mathf.Lerp(0f, 1f, t);
        progressBarFill.localScale = s;
    }
}
