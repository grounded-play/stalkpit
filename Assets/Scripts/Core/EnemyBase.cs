using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Shared foundation for all hostile entities. Specific enemies can override the
/// aggro and tick hooks without reimplementing health, contact damage, or death VFX.
/// </summary>
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] float maxHealth = 2f;
    [SerializeField] float contactDamage = 10f;
    [SerializeField] float contactDamageCooldown = 1.0f;
    [SerializeField] float aggroRadius = 2.4f;

    [Header("Visuals")]
    [SerializeField] Color deathVfxColor = new Color(0f, 1f, 0.53f, 1f);
    [SerializeField] Renderer bodyRenderer;
    [SerializeField] Light aggroLight;

    [Header("Loot")]
    [SerializeField] bool dropScrapOnDeath = true;
    [SerializeField, Min(1)] int scrapDropAmount = 1;

    static int activeCombatIntensityRefs;
    static Transform _cachedPlayerTransform;
    readonly HashSet<Component> aggroTargets = new HashSet<Component>();

    float currentHealth;
    float nextContactDamageTime;
    Color baseEmission;
    EnemyAggroSensor aggroSensor;
    NavMeshAgent _agent;

    public event Action<EnemyBase, bool> AggroChanged;
    public event Action<EnemyBase> Died;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float ContactDamage => contactDamage;
    public float AggroRadius => aggroRadius;
    public bool IsAlive => currentHealth > 0f;
    public bool IsAggroed { get; private set; }
    public int GridX { get; private set; }
    public int GridZ { get; private set; }
    public MapGenerator.RoomType RoomType { get; private set; }

    protected virtual void Awake()
    {
        currentHealth = Mathf.Max(1f, maxHealth);
        CacheVisuals();
        EnsureNavAgent();
        EnsurePhysics();
        EnsureAggroSensor();
        ApplyAggroVisual(false);
    }

    protected virtual void Update()
    {
        if (!IsAlive)
            return;

        TickMovement(Time.deltaTime);
        TickEnemy(Time.deltaTime);
    }

    public void Configure(
        int gridX,
        int gridZ,
        MapGenerator.RoomType roomType,
        float health,
        float damage,
        float radius,
        Color vfxColor)
    {
        GridX = gridX;
        GridZ = gridZ;
        RoomType = roomType;
        maxHealth = Mathf.Max(1f, health);
        contactDamage = Mathf.Max(0f, damage);
        aggroRadius = Mathf.Max(0.5f, radius);
        deathVfxColor = vfxColor;
        currentHealth = maxHealth;

        CacheVisuals();
        EnsurePhysics();
        EnsureAggroSensor();
        aggroSensor.SetRadius(aggroRadius);
        OnConfigured();
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnDamaged(amount);

        if (currentHealth <= 0f)
            Die();
    }

    public void Die()
    {
        if (!IsAlive && currentHealth < 0f)
            return;

        currentHealth = -1f;
        SetAggro(false);
        SpawnDeathVfx();
        DropDeathLoot();
        PlayDeathAudio();
        ReportMissionKill();
        Died?.Invoke(this);
        OnDeath();
        Destroy(gameObject);
    }

    internal void NotifyAggroEnter(Collider other)
    {
        Component target = GetAggroTarget(other);
        if (target == null)
            return;

        aggroTargets.Add(target);
        SetAggro(aggroTargets.Count > 0);
    }

    internal void NotifyAggroExit(Collider other)
    {
        Component target = GetAggroTarget(other);
        if (target == null)
            return;

        aggroTargets.Remove(target);
        SetAggro(aggroTargets.Count > 0);
    }

    void TickMovement(float dt)
    {
        if (_agent == null || !_agent.isOnNavMesh)
            return;

        if (IsAggroed)
        {
            Transform pt = GetPlayerTransform();
            if (pt != null)
            {
                _agent.isStopped = false;
                _agent.SetDestination(pt.position);
            }
        }
        else
        {
            _agent.isStopped = true;
        }
    }

    static Transform GetPlayerTransform()
    {
        if (_cachedPlayerTransform != null)
            return _cachedPlayerTransform;

        var fps = FindFirstObjectByType<FPSController>();
        if (fps != null)
        {
            _cachedPlayerTransform = fps.transform;
            return _cachedPlayerTransform;
        }

        if (SurvivalSystem.Instance != null)
            _cachedPlayerTransform = SurvivalSystem.Instance.transform;

        return _cachedPlayerTransform;
    }

    void OnCollisionStay(Collision collision)
    {
        TryDealContactDamage(collision.collider);
    }

    internal void NotifyContactDamage(Collider other) => TryDealContactDamage(other);

    internal void TryDealContactDamage(Collider other)
    {
        if (!IsAlive || contactDamage <= 0f || Time.time < nextContactDamageTime)
            return;

        var token = other.GetComponentInParent<CrewToken>();
        if (token != null && token.IsAlive)
        {
            token.TakeDamage(contactDamage);
            nextContactDamageTime = Time.time + contactDamageCooldown;
            return;
        }

        var survival = other.GetComponentInParent<SurvivalSystem>();
        if (survival != null)
        {
            survival.TakeDamage(contactDamage);
            nextContactDamageTime = Time.time + contactDamageCooldown;
        }
    }

    public void SetAggro(bool active)
    {
        if (IsAggroed == active)
            return;

        IsAggroed = active;
        ApplyAggroVisual(active);
        OnAggro(active);
        AggroChanged?.Invoke(this, active);
    }

    void ApplyAggroVisual(bool active)
    {
        if (aggroLight != null)
            aggroLight.intensity = active ? 1.8f : 0.45f;

        if (bodyRenderer == null || bodyRenderer.material == null)
            return;

        bodyRenderer.material.EnableKeyword("_EMISSION");
        bodyRenderer.material.SetColor(
            "_EmissionColor",
            active ? new Color(1f, 0.08f, 0.03f) * 1.4f : baseEmission);
    }

    void CacheVisuals()
    {
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<Renderer>();

        if (aggroLight == null)
            aggroLight = GetComponentInChildren<Light>();

        if (bodyRenderer != null && bodyRenderer.sharedMaterial != null)
        {
            if (bodyRenderer.sharedMaterial.HasProperty("_EmissionColor"))
                baseEmission = bodyRenderer.sharedMaterial.GetColor("_EmissionColor");
            else
                baseEmission = Color.black;
        }
    }

    void EnsurePhysics()
    {
        var bodyCollider = GetComponent<Collider>();
        if (bodyCollider != null)
            bodyCollider.isTrigger = false;

        // NavMeshAgent handles position — adding a Rigidbody alongside it causes conflicts
        if (_agent != null)
            return;

        var rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.isKinematic = true;
        rb.useGravity = false;
    }

    void EnsureNavAgent()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (_agent == null)
            _agent = gameObject.AddComponent<NavMeshAgent>();

        _agent.speed = 2.2f;
        _agent.angularSpeed = 240f;
        _agent.acceleration = 10f;
        _agent.stoppingDistance = 1.0f;
        _agent.autoBraking = true;
        _agent.radius = 0.35f;
        _agent.height = 1.0f;
    }

    void EnsureAggroSensor()
    {
        if (aggroSensor != null)
            return;

        Transform existing = transform.Find("AggroRadius");
        GameObject sensorGO = existing != null
            ? existing.gameObject
            : new GameObject("AggroRadius");

        sensorGO.transform.SetParent(transform, false);
        sensorGO.transform.localPosition = Vector3.zero;

        aggroSensor = sensorGO.GetComponent<EnemyAggroSensor>();
        if (aggroSensor == null)
            aggroSensor = sensorGO.AddComponent<EnemyAggroSensor>();

        aggroSensor.Bind(this, aggroRadius);
    }

    static Component GetAggroTarget(Collider other)
    {
        var token = other.GetComponentInParent<CrewToken>();
        if (token != null && token.IsAlive)
            return token;

        var survival = other.GetComponentInParent<SurvivalSystem>();
        if (survival != null)
            return survival;

        return null;
    }

    void DropDeathLoot()
    {
        if (!dropScrapOnDeath || scrapDropAmount <= 0)
            return;

        var dropGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dropGO.name = "EnemyScrapDrop";
        dropGO.transform.position = transform.position + Vector3.up * 0.22f;
        dropGO.transform.localScale = new Vector3(0.16f, 0.16f, 0.16f);

        var collider = dropGO.GetComponent<Collider>();
        if (collider != null)
            collider.isTrigger = true;

        var rb = dropGO.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var pickup = dropGO.AddComponent<SurvivalPickup>();
        pickup.Configure(SurvivalPickup.PickupType.Scrap, scrapDropAmount);

        var renderer = dropGO.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = CreateLootMaterial();

        var lightGO = new GameObject("LootGlow");
        lightGO.transform.SetParent(dropGO.transform, false);
        lightGO.transform.localPosition = Vector3.zero;
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.84f, 0.08f);
        light.intensity = 0.75f;
        light.range = 1.2f;
        light.shadows = LightShadows.None;
    }

    void PlayDeathAudio()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayEnemyDeath(transform.position);
    }

    void ReportMissionKill()
    {
        var mission = MissionManager.Instance;
        if (mission != null && mission.CurrentMission.type == MissionManager.MissionType.ELIMINATION)
            mission.ReportProgress(1);
    }

    static Material CreateLootMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var mat = new Material(shader);
        var color = new Color(1f, 0.84f, 0.08f);
        mat.color = color;
        mat.SetColor("_BaseColor", color);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * 1.2f);
        return mat;
    }

    void SpawnDeathVfx()
    {
        var burstGO = new GameObject(name + "_DeathBurst");
        burstGO.transform.position = transform.position + Vector3.up * 0.35f;

        var ps = burstGO.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.11f);
        main.startColor = deathVfxColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.22f;

        var lights = ps.lights;
        lights.enabled = false;

        ps.Play();
        Destroy(burstGO, 1.5f);
    }

    protected virtual void OnConfigured() { }
    protected virtual void OnDamaged(float amount) { }
    protected virtual void OnDeath() { }

    protected virtual void OnAggro(bool active)
    {
        activeCombatIntensityRefs = Mathf.Max(0, activeCombatIntensityRefs + (active ? 1 : -1));
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetCombatIntensity(activeCombatIntensityRefs > 0);
    }

    protected virtual void TickEnemy(float deltaTime) { }
}

[RequireComponent(typeof(SphereCollider))]
sealed class EnemyAggroSensor : MonoBehaviour
{
    EnemyBase owner;
    SphereCollider trigger;

    public void Bind(EnemyBase enemy, float radius)
    {
        owner = enemy;
        SetRadius(radius);
    }

    public void SetRadius(float radius)
    {
        if (trigger == null)
            trigger = GetComponent<SphereCollider>();

        trigger.isTrigger = true;
        trigger.radius = Mathf.Max(0.5f, radius);
    }

    void Awake()
    {
        trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        owner?.NotifyAggroEnter(other);
    }

    void OnTriggerStay(Collider other)
    {
        owner?.NotifyAggroEnter(other);

        // Melee contact damage — fires when player is within 1.2m of enemy centre
        if (owner != null)
        {
            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist < 1.2f)
                owner.NotifyContactDamage(other);
        }
    }

    void OnTriggerExit(Collider other)
    {
        owner?.NotifyAggroExit(other);
    }
}
