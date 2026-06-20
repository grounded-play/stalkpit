using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class WeaponController : MonoBehaviour
{
    public static WeaponController Instance { get; private set; }

    [Header("References")]
    [SerializeField] Transform fireOrigin;

    [Header("Weapon")]
    [SerializeField] int maxAmmo = 30;
    [SerializeField] float range = 18f;
    [SerializeField] float fireCooldown = 0.3f;
    [SerializeField] float damage = 15f;
    [SerializeField] LayerMask hitMask = ~0;

    [Header("Visuals")]
    [SerializeField] Color tracerColor = new Color(0f, 0.92f, 1f, 1f);
    [SerializeField] float tracerDuration = 0.08f;

    int currentAmmo;
    float nextFireTime;

    public int CurrentAmmo => currentAmmo;
    public int MaxAmmo => maxAmmo;
    public event Action<int, int> OnAmmoChanged;

    void Awake()
    {
        Instance = this;
        currentAmmo = Mathf.Max(0, maxAmmo);
    }

    void Start()
    {
        if (fireOrigin == null && Camera.main != null)
            fireOrigin = Camera.main.transform;

        ConfigureForClass(PlayerClassRegistry.Current);
        NotifyAmmoChanged();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            TryFire();
    }

    public void ConfigureForClass(PlayerClassType classType)
    {
        switch (classType)
        {
            case PlayerClassType.Scout:
                fireCooldown = 0.3f;
                damage = 15f;
                break;
            case PlayerClassType.Tank:
                fireCooldown = 0.9f;
                damage = 40f;
                break;
            default:
                fireCooldown = 0.6f;
                damage = 20f;
                break;
        }
    }

    public bool TryFire()
    {
        if (Time.time < nextFireTime || currentAmmo <= 0)
        {
            if (currentAmmo <= 0 && AudioManager.Instance != null)
                AudioManager.Instance.PlayUIError();
            return false;
        }

        nextFireTime = Time.time + Mathf.Max(0.02f, fireCooldown);
        currentAmmo = Mathf.Max(0, currentAmmo - 1);
        NotifyAmmoChanged();

        Transform origin = ResolveFireOrigin();
        Vector3 start = origin.position;
        Vector3 end = start + origin.forward * range;

        if (Physics.Raycast(start, origin.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
            var enemy = hit.collider.GetComponentInParent<EnemyBase>();
            if (enemy != null)
                enemy.TakeDamage(damage);
        }

        StartCoroutine(TracerRoutine(start, end));
        return true;
    }

    public void AddAmmo(int amount)
    {
        if (amount <= 0)
            return;

        currentAmmo = Mathf.Clamp(currentAmmo + amount, 0, maxAmmo);
        NotifyAmmoChanged();
    }

    Transform ResolveFireOrigin()
    {
        if (fireOrigin != null)
            return fireOrigin;

        if (Camera.main != null)
            return Camera.main.transform;

        return transform;
    }

    IEnumerator TracerRoutine(Vector3 start, Vector3 end)
    {
        var go = new GameObject("WeaponTracer");
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.startWidth = 0.025f;
        line.endWidth = 0.005f;
        line.material = CreateTracerMaterial();
        line.startColor = tracerColor;
        line.endColor = new Color(tracerColor.r, tracerColor.g, tracerColor.b, 0f);

        yield return new WaitForSeconds(tracerDuration);
        Destroy(go);
    }

    Material CreateTracerMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        var mat = new Material(shader);
        mat.color = tracerColor;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", tracerColor);
        return mat;
    }

    void NotifyAmmoChanged()
    {
        OnAmmoChanged?.Invoke(currentAmmo, maxAmmo);
    }
}
