using UnityEngine;

/// <summary>
/// Temporary concrete enemy used by P7-A until the specific Cybersnail, Crawler,
/// and Sentinel AI scripts are added.
/// </summary>
public sealed class PlaceholderEnemy : EnemyBase
{
    [SerializeField] float pulseSpeed = 3.5f;
    [SerializeField] float pulseAmount = 0.08f;

    Vector3 baseScale;

    protected override void OnConfigured()
    {
        baseScale = transform.localScale;
    }

    protected override void TickEnemy(float deltaTime)
    {
        if (baseScale == Vector3.zero)
            baseScale = transform.localScale;

        float pulse = IsAggroed ? 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount : 1f;
        transform.localScale = baseScale * pulse;
    }
}
