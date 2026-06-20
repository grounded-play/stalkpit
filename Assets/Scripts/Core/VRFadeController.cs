using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-5000)]
public sealed class VRFadeController : MonoBehaviour
{
    public static VRFadeController Instance { get; private set; }

    [SerializeField] UnityEngine.UI.Image fadePanel;
    [SerializeField] Color fadeColor = Color.black;

    public bool IsFading { get; private set; }

    Material _fadeMat;
    GameObject _quadGO;
    Renderer _quadRenderer;
    Camera _attachedCamera;
    Coroutine _activeCoroutine;

    const string ShaderName = "Universal Render Pipeline/Unlit";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        EnsureFadeQuad();
    }

    Camera ResolveCamera()
    {
        Camera main = Camera.main;
        if (main != null)
            return main;

        Camera[] all = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (Camera c in all)
        {
            if (c.enabled && c.gameObject.activeInHierarchy)
                return c;
        }

        return null;
    }

    void CreateFadeQuad(Camera cam)
    {
        if (_quadGO != null)
            Destroy(_quadGO);

        _quadGO = GameObject.CreatePrimitive(PrimitiveType.Quad);
        _quadGO.name = "VRFadeQuad";
        _quadGO.layer = 0;

        Collider col = _quadGO.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        _quadGO.transform.SetParent(cam.transform, false);
        _attachedCamera = cam;

        float dist = Mathf.Max(cam.nearClipPlane + 0.01f, 0.15f);
        _quadGO.transform.localPosition = new Vector3(0f, 0f, dist);
        _quadGO.transform.localRotation = Quaternion.identity;
        _quadGO.transform.localScale    = new Vector3(0.6f, 0.4f, 1f);

        _fadeMat = BuildTransparentUnlitMaterial();

        _quadRenderer = _quadGO.GetComponent<Renderer>();
        _quadRenderer.material = _fadeMat;
        _quadRenderer.shadowCastingMode  = UnityEngine.Rendering.ShadowCastingMode.Off;
        _quadRenderer.receiveShadows     = false;
        _quadRenderer.lightProbeUsage    = UnityEngine.Rendering.LightProbeUsage.Off;
        _quadRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        SetAlpha(1f);
    }

    void EnsureFadeQuad()
    {
        Camera cam = ResolveCamera();
        if (cam == null)
        {
            Debug.LogWarning("[VRFadeController] No camera found; fade quad will not be created.", this);
            return;
        }

        if (_quadGO == null || _attachedCamera == null || _attachedCamera != cam)
            CreateFadeQuad(cam);
    }

    static Material BuildTransparentUnlitMaterial()
    {
        var mat = new Material(Shader.Find(ShaderName));

        mat.SetFloat("_Surface",  1f);
        mat.SetFloat("_Blend",    0f);
        mat.SetInt("_SrcBlend",   (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend",   (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite",     0);
        mat.SetInt("_ZTest",      (int)UnityEngine.Rendering.CompareFunction.Always);
        mat.SetInt("_Cull",       (int)UnityEngine.Rendering.CullMode.Off);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        mat.color       = Color.black;

        return mat;
    }

    float CurrentAlpha()
    {
        if (_fadeMat != null)
            return _fadeMat.color.a;

        return fadePanel != null ? fadePanel.color.a : 0f;
    }

    void SetAlpha(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);

        if (_fadeMat != null)
        {
            Color c = fadeColor;
            c.a = alpha;
            _fadeMat.color = c;
        }

        if (fadePanel != null)
        {
            Color c = fadeColor;
            c.a = alpha;
            fadePanel.color = c;
            fadePanel.raycastTarget = alpha > 0.001f;
        }
    }

    public void SetFade(float alpha)
    {
        StopActive();
        EnsureFadeQuad();
        SetAlpha(alpha);
        EnsureQuadActive(alpha > 0.001f);
    }

    public void SetBlack()
    {
        StopActive();
        EnsureFadeQuad();
        SetAlpha(1f);
        EnsureQuadActive(true);
    }

    public void SetClear()
    {
        StopActive();
        EnsureFadeQuad();
        SetAlpha(0f);
        EnsureQuadActive(false);
    }

    public IEnumerator FadeToBlack(float duration)
    {
        StopActive();
        EnsureFadeQuad();
        IsFading = true;
        EnsureQuadActive(true);

        float startAlpha = CurrentAlpha();
        float elapsed    = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(1f);
        IsFading = false;
        _activeCoroutine = null;
    }

    public IEnumerator FadeFromBlack(float duration)
    {
        StopActive();
        EnsureFadeQuad();
        IsFading = true;
        EnsureQuadActive(true);

        float startAlpha = CurrentAlpha();
        float elapsed    = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetAlpha(Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(0f);
        EnsureQuadActive(false);
        IsFading = false;
        _activeCoroutine = null;
    }

    void StopActive()
    {
        if (_activeCoroutine != null)
        {
            StopCoroutine(_activeCoroutine);
            _activeCoroutine = null;
        }

        IsFading = false;
    }

    void EnsureQuadActive(bool active)
    {
        if (_quadGO != null)
            _quadGO.SetActive(active);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (_fadeMat != null)
            Destroy(_fadeMat);
    }
}
