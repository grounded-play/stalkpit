using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Alien snail enemy. Extends EnemyBase for health/aggro/loot.
/// Patrols its spawn area when idle; chases the player when aggroed.
/// Stats are scaled by the zone difficulty at spawn time.
/// </summary>
public sealed class SnailEnemy : EnemyBase
{
    [Header("Snail Movement")]
    [SerializeField] float patrolRadius   = 10f;
    [SerializeField] float baseSpeed      = 1.4f;
    [SerializeField] float aggroSpeedMult = 1.7f;

    [Header("Shell Visuals")]
    [SerializeField] Transform shellTransform;
    [SerializeField] float shellBobSpeed = 1.3f;
    [SerializeField] float shellBobAmt   = 0.05f;

    [Header("Boss Mode")]
    [SerializeField] bool isBoss = false;

    NavMeshAgent _agent;
    Vector3      _spawnPos;
    float        _bobTime;
    float        _patrolTimer;

    protected override void Awake()
    {
        base.Awake();
        _agent    = GetComponent<NavMeshAgent>();
        _spawnPos = transform.position;
        if (_agent != null) _agent.speed = baseSpeed;
    }

    protected override void OnConfigured()
    {
        _spawnPos = transform.position;
        if (_agent != null) _agent.speed = baseSpeed;

        if (isBoss)
            ApplyBossVisuals();
    }

    void ApplyBossVisuals()
    {
        transform.localScale = Vector3.one * 3f;

        // Pulse all renderers in red/magenta
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            var pulse   = r.gameObject.AddComponent<NeonPulse>();
            var mpb     = new MaterialPropertyBlock();
            mpb.SetColor("_EmissionColor", new Color(1f, 0f, 0.5f));
            r.SetPropertyBlock(mpb);
        }
    }

    protected override void OnAggro(bool active)
    {
        if (_agent == null) return;
        _agent.speed = active ? baseSpeed * aggroSpeedMult : baseSpeed;
        _agent.isStopped = false;
    }

    protected override void TickEnemy(float dt)
    {
        if (!IsAlive) return;

        // Shell bob while moving
        if (_agent != null && _agent.velocity.sqrMagnitude > 0.04f)
        {
            _bobTime += dt * shellBobSpeed;
            if (shellTransform != null)
            {
                var lp = shellTransform.localPosition;
                lp.y = Mathf.Sin(_bobTime) * shellBobAmt;
                shellTransform.localPosition = lp;
            }
        }

        // Patrol when not aggroed (EnemyBase stops movement; we override with patrol)
        if (!IsAggroed)
        {
            _patrolTimer -= dt;
            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
                return;

            if (_patrolTimer <= 0f || (_agent != null && _agent.isOnNavMesh && _agent.remainingDistance < 0.8f))
            {
                _patrolTimer = Random.Range(3f, 7f);
                TrySetPatrolDest();
            }
        }
    }

    void TrySetPatrolDest()
    {
        if (_agent == null || !_agent.isOnNavMesh) return;
        Vector3 candidate = _spawnPos + new Vector3(
            Random.Range(-patrolRadius, patrolRadius), 0f,
            Random.Range(-patrolRadius, patrolRadius));
        if (NavMesh.SamplePosition(candidate, out var hit, patrolRadius, NavMesh.AllAreas))
        {
            _agent.isStopped = false;
            _agent.SetDestination(hit.position);
        }
    }

    /// <summary>Configure this snail for the given zone difficulty multiplier.</summary>
    public void ConfigureForZone(int zone, float diffMult)
    {
        Configure(
            gridX:    0,
            gridZ:    zone,
            roomType: MapGenerator.RoomType.VOID,
            health:   40f  * diffMult,
            damage:   8f   * diffMult,
            radius:   10f  + zone * 2f,
            vfxColor: Color.Lerp(new Color(0.4f, 1f, 0.3f), new Color(1f, 0.3f, 0.1f), zone / 4f));
    }

    /// <summary>Configure this snail as a boss — massive stats, 3x scale, red pulse.</summary>
    public void ConfigureAsBoss(int zone, float diffMult)
    {
        isBoss = true;
        Configure(
            gridX:    0,
            gridZ:    zone,
            roomType: MapGenerator.RoomType.VOID,
            health:   800f * diffMult,
            damage:   35f  * diffMult,
            radius:   18f,
            vfxColor: new Color(1f, 0f, 0.5f));
    }
}
