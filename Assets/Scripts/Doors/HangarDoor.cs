using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class HangarDoor : MonoBehaviour
{
    public enum DoorState { Closed, Opening, Open, Closing }

    public DoorState State { get; private set; }

    [SerializeField] Transform panelLeft;
    [SerializeField] Transform panelRight;
    [SerializeField] float slideDistance = 1.8f;
    [SerializeField] float openDuration = 1.4f;
    [SerializeField] float closeDuration = 1.0f;
    [SerializeField] AnimationCurve openCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] AnimationCurve closeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [SerializeField] Renderer[] glowRenderers;
    [SerializeField] Light[] doorLights;

    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip openClip;
    [SerializeField] AudioClip closeClip;

    [Header("Scene Transition")]
    [SerializeField] bool registerAsEntryDoor;

    public UnityEvent OnFullyOpen;
    public UnityEvent OnFullyClosed;

    static readonly int EmissionColorID = Shader.PropertyToID("_EmissionColor");

    static readonly Color GlowIdle     = new Color(0.05f, 0.25f, 0.05f) * 0.3f;
    static readonly Color GlowOpening  = new Color(0f,    1f,    0.8f)  * 2.5f;
    static readonly Color GlowOpen     = new Color(0.1f,  0.9f,  0.1f)  * 0.8f;
    static readonly Color GlowClosing  = new Color(1f,    0.5f,  0f)    * 2.0f;

    const float LightIdle    = 0.3f;
    const float LightPeakOpen  = 3f;
    const float LightSteadyOpen = 1f;

    Vector3 _restLeft;
    Vector3 _restRight;
    MaterialPropertyBlock _mpb;
    Coroutine _slideRoutine;
    bool _hasRestPositions;

    void Awake()
    {
        _mpb = new MaterialPropertyBlock();
        CacheRestPositions();
    }

    void Start()
    {
        CacheRestPositions();
        ApplyGlow(GlowIdle);
        SetLightIntensity(LightIdle);

        if (registerAsEntryDoor)
            SceneTransitionManager.Register(this, true);
    }

    public void Open()
    {
        if (State == DoorState.Open) return;
        if (!EnsurePanels()) return;
        if (_slideRoutine != null) StopCoroutine(_slideRoutine);
        State = DoorState.Opening;
        PlayClip(openClip);
        _slideRoutine = StartCoroutine(SlideRoutine(true));
    }

    public void Close()
    {
        if (State == DoorState.Closed) return;
        if (!EnsurePanels()) return;
        if (_slideRoutine != null) StopCoroutine(_slideRoutine);
        State = DoorState.Closing;
        PlayClip(closeClip);
        _slideRoutine = StartCoroutine(SlideRoutine(false));
    }

    public void SetInstant(bool open)
    {
        if (!EnsurePanels()) return;
        if (_slideRoutine != null) StopCoroutine(_slideRoutine);
        _slideRoutine = null;

        if (open)
        {
            SetPanelPositions(1f);
            State = DoorState.Open;
            ApplyGlow(GlowOpen);
            SetLightIntensity(LightSteadyOpen);
        }
        else
        {
            SetPanelPositions(0f);
            State = DoorState.Closed;
            ApplyGlow(GlowIdle);
            SetLightIntensity(LightIdle);
        }
    }

    void CacheRestPositions()
    {
        if (_hasRestPositions || panelLeft == null || panelRight == null)
            return;

        _restLeft  = panelLeft.localPosition;
        _restRight = panelRight.localPosition;
        _hasRestPositions = true;
    }

    bool EnsurePanels()
    {
        CacheRestPositions();
        if (panelLeft != null && panelRight != null)
            return true;

        Debug.LogWarning("[HangarDoor] Door panels are not assigned.", this);
        return false;
    }

    IEnumerator SlideRoutine(bool opening)
    {
        // Determine where the panels currently are in [0,1] open-space
        float startT = GetCurrentT();
        float duration = opening ? openDuration : closeDuration;
        AnimationCurve curve = opening ? openCurve : closeCurve;

        ApplyGlow(opening ? GlowOpening : GlowClosing);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float curveT = curve.Evaluate(rawT);
            float t = opening ? Mathf.Lerp(startT, 1f, curveT)
                              : Mathf.Lerp(startT, 0f, curveT);

            SetPanelPositions(t);
            PulseLights(opening, rawT);
            yield return null;
        }

        SetPanelPositions(opening ? 1f : 0f);

        if (opening)
        {
            State = DoorState.Open;
            ApplyGlow(GlowOpen);
            SetLightIntensity(LightSteadyOpen);
            OnFullyOpen?.Invoke();
        }
        else
        {
            State = DoorState.Closed;
            ApplyGlow(GlowIdle);
            SetLightIntensity(LightIdle);
            OnFullyClosed?.Invoke();
        }

        _slideRoutine = null;
    }

    // Returns how far open the panels currently are in normalised [0,1]
    float GetCurrentT()
    {
        if (slideDistance < 0.0001f) return 0f;
        float currentOffset = panelLeft.localPosition.x - _restLeft.x;
        return Mathf.Clamp01(-currentOffset / slideDistance);
    }

    void SetPanelPositions(float t)
    {
        panelLeft.localPosition  = _restLeft  + Vector3.left  * (slideDistance * t);
        panelRight.localPosition = _restRight + Vector3.right * (slideDistance * t);
    }

    void PulseLights(bool opening, float rawT)
    {
        float intensity;
        if (opening)
        {
            // 0→peak at midpoint→steady
            intensity = rawT < 0.5f
                ? Mathf.Lerp(0f, LightPeakOpen, rawT * 2f)
                : Mathf.Lerp(LightPeakOpen, LightSteadyOpen, (rawT - 0.5f) * 2f);
        }
        else
        {
            // steady→0
            intensity = Mathf.Lerp(LightSteadyOpen, 0f, rawT);
        }
        SetLightIntensity(intensity);
    }

    void ApplyGlow(Color color)
    {
        if (glowRenderers == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        _mpb.SetColor(EmissionColorID, color);
        foreach (var r in glowRenderers)
        {
            if (r != null) r.SetPropertyBlock(_mpb);
        }
    }

    void SetLightIntensity(float intensity)
    {
        if (doorLights == null) return;
        foreach (var l in doorLights)
        {
            if (l != null) l.intensity = intensity;
        }
    }

    void PlayClip(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.Play();
    }
}
