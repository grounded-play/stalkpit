using UnityEngine;
using UnityEngine.AI;

public sealed class CybersnailAI : EnemyBase
{
    [SerializeField] float idlePulseSpeed = 2.4f;
    [SerializeField] float idlePulseAmount = 0.04f;
    [SerializeField] float enragedSpeedMultiplier = 1.6f;

    Vector3 baseScale;
    Renderer cachedRenderer;
    NavMeshAgent cachedAgent;
    bool enraged;

    protected override void OnConfigured()
    {
        baseScale = transform.localScale;
        cachedRenderer = GetComponentInChildren<Renderer>();
        cachedAgent = GetComponent<NavMeshAgent>();
        if (cachedAgent != null)
            cachedAgent.speed = 1.2f;
    }

    protected override void OnDamaged(float amount)
    {
        if (!enraged && CurrentHealth <= 1f && IsAlive)
            Enrage();
    }

    protected override void TickEnemy(float deltaTime)
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;

        float pulse = 1f + Mathf.Sin(Time.time * idlePulseSpeed) * idlePulseAmount;
        transform.localScale = baseScale * pulse;
    }

    void Enrage()
    {
        enraged = true;

        if (cachedAgent == null)
            cachedAgent = GetComponent<NavMeshAgent>();

        if (cachedAgent != null)
            cachedAgent.speed *= enragedSpeedMultiplier;

        if (cachedRenderer != null && cachedRenderer.material != null)
        {
            cachedRenderer.material.EnableKeyword("_EMISSION");
            cachedRenderer.material.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.03f) * 1.6f);
        }
    }
}
