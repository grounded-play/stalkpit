using UnityEngine;

public sealed class O2RefillStation : MonoBehaviour
{
    [Header("Refill")]
    [SerializeField] float refillDuration = 2f;
    [SerializeField] float retriggerDelay = 0.25f;

    [Header("Visuals")]
    [SerializeField] Light statusLight;
    [SerializeField] Transform refillBarFill;
    [SerializeField] Color idleColor = new Color(0f, 0.45f, 0.24f);
    [SerializeField] Color refillColor = new Color(0f, 1f, 0.53f);

    private float _refillTimer;
    private float _nextRefillTime;
    private Vector3 _barBaseScale;
    private Vector3 _barBasePosition;

    void Awake()
    {
        if (statusLight == null)
            statusLight = GetComponentInChildren<Light>();

        CacheBarState();
    }

    public void Configure(float duration, Light light, Transform refillBar)
    {
        refillDuration = duration;
        statusLight = light;
        refillBarFill = refillBar;
        CacheBarState();
    }

    public static GameObject CreateRuntimeProp(Vector3 position, Transform parent = null)
    {
        var root = new GameObject("O2_Generator_Runtime");
        if (parent != null)
            root.transform.SetParent(parent, false);
        root.transform.position = position;

        var basePlate = CreatePrimitiveChild(root.transform, "BasePlate", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.48f, 0.08f, 0.48f));
        SetMeshEmissive(basePlate, new Color(0.04f, 0.04f, 0.05f), new Color(0f, 0.12f, 0.06f));

        var tank = CreatePrimitiveChild(root.transform, "O2Tank", PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0f), new Vector3(0.24f, 0.46f, 0.24f));
        SetMeshEmissive(tank, new Color(0.03f, 0.06f, 0.05f), new Color(0f, 0.25f, 0.12f));

        var cap = CreatePrimitiveChild(root.transform, "PressureCap", PrimitiveType.Sphere, new Vector3(0f, 1.05f, 0f), new Vector3(0.32f, 0.18f, 0.32f));
        SetMeshEmissive(cap, new Color(0.04f, 0.07f, 0.06f), new Color(0f, 0.55f, 0.29f));

        var screen = CreatePrimitiveChild(root.transform, "StatusScreen", PrimitiveType.Cube, new Vector3(0f, 0.56f, -0.255f), new Vector3(0.42f, 0.24f, 0.025f));
        SetMeshEmissive(screen, new Color(0f, 0.08f, 0.05f), new Color(0f, 0.45f, 0.24f));

        var barBack = CreatePrimitiveChild(root.transform, "RefillBarBack", PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.27f), new Vector3(0.52f, 0.035f, 0.025f));
        SetMeshColor(barBack, new Color(0.01f, 0.015f, 0.012f));

        var barFill = CreatePrimitiveChild(root.transform, "RefillBarFill", PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.292f), new Vector3(0.48f, 0.025f, 0.03f));
        SetMeshEmissive(barFill, new Color(0f, 0.16f, 0.08f), new Color(0f, 1f, 0.53f));

        var lightGO = new GameObject("O2GeneratorGlow");
        lightGO.transform.SetParent(root.transform, false);
        lightGO.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        var glow = lightGO.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(0f, 1f, 0.53f);
        glow.range = 2.2f;
        glow.intensity = 0.85f;
        glow.shadows = LightShadows.None;

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.35f;
        trigger.center = new Vector3(0f, 0.55f, 0f);

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var station = root.AddComponent<O2RefillStation>();
        station.Configure(2f, glow, barFill.transform);
        return root;
    }

    private void CacheBarState()
    {
        if (refillBarFill != null)
        {
            _barBaseScale = refillBarFill.localScale;
            _barBasePosition = refillBarFill.localPosition;
            SetRefillBar(0f);
        }
    }

    void Update()
    {
        bool isRefilling = _refillTimer > 0f;
        if (isRefilling)
        {
            _refillTimer = Mathf.Max(0f, _refillTimer - Time.deltaTime);
            float progress = Mathf.Clamp01(1f - (_refillTimer / Mathf.Max(0.01f, refillDuration)));
            SetRefillBar(progress);
        }
        else
        {
            SetRefillBar(0f);
        }

        if (statusLight != null)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (isRefilling ? 9f : 3f));
            statusLight.color = Color.Lerp(idleColor, refillColor, isRefilling ? 1f : 0f);
            statusLight.intensity = isRefilling ? Mathf.Lerp(1.4f, 2.2f, pulse) : Mathf.Lerp(0.55f, 0.85f, pulse);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        TryStartRefill(other);
    }

    void OnTriggerStay(Collider other)
    {
        TryStartRefill(other);
    }

    private void TryStartRefill(Collider other)
    {
        if (Time.time < _nextRefillTime || !IsRefillTarget(other))
            return;

        var survival = SurvivalSystem.Instance;
        if (survival == null || survival.CurrentHealth <= 0f)
            return;

        if (survival.CurrentOxygen >= survival.MaxOxygen - 0.25f && !survival.IsO2Refilling)
            return;

        survival.TriggerO2Refill(refillDuration);
        _refillTimer = Mathf.Max(0.01f, refillDuration);
        _nextRefillTime = Time.time + refillDuration + retriggerDelay;
    }

    private static bool IsRefillTarget(Collider other)
    {
        if (other == null)
            return false;

        if (other.CompareTag("Player"))
            return true;

        if (other.GetComponentInParent<CrewToken>() != null)
            return true;

        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        Transform root = other.transform.root;
        return root != null && root.GetComponentInChildren<Camera>() != null;
    }

    private void SetRefillBar(float progress)
    {
        if (refillBarFill == null)
            return;

        float fill = Mathf.Clamp01(progress);
        Vector3 scale = _barBaseScale;
        scale.x = Mathf.Max(0.001f, _barBaseScale.x * fill);
        refillBarFill.localScale = scale;

        Vector3 position = _barBasePosition;
        position.x = _barBasePosition.x - (_barBaseScale.x - scale.x) * 0.5f;
        refillBarFill.localPosition = position;
    }

    private static GameObject CreatePrimitiveChild(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        return go;
    }

    private static void SetMeshColor(GameObject go, Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);

        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void SetMeshEmissive(GameObject go, Color baseColor, Color emission)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var mat = new Material(shader);
        mat.color = baseColor;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", emission);
        mat.EnableKeyword("_EMISSION");

        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }
}
