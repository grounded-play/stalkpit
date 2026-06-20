using UnityEngine;

/// <summary>
/// Manages the concentric danger zones radiating from the crash site.
/// Zone 0 = crash site (safe spawn), zones increase in difficulty outward.
/// </summary>
public sealed class ZoneManager : MonoBehaviour
{
    public static ZoneManager Instance { get; private set; }

    [SerializeField] Transform crashSite;

    // Zone radii in world units from crash site (XZ plane)
    public static readonly float[] ZoneRadii = { 18f, 40f, 70f, 110f };

    // Enemy health/damage multipliers per zone
    static readonly float[] DifficultyMult = { 1.0f, 1.5f, 2.2f, 3.5f, 5.0f };

    public Vector3 CrashSitePosition => crashSite != null
        ? crashSite.position
        : Vector3.zero;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>Returns 0 (crash site) through ZoneRadii.Length (outermost).</summary>
    public int GetZone(Vector3 worldPos)
    {
        float dist = new Vector2(
            worldPos.x - CrashSitePosition.x,
            worldPos.z - CrashSitePosition.z).magnitude;

        for (int i = 0; i < ZoneRadii.Length; i++)
            if (dist < ZoneRadii[i]) return i;
        return ZoneRadii.Length;
    }

    public float GetDifficultyMultiplier(Vector3 worldPos)
    {
        int z = GetZone(worldPos);
        return z < DifficultyMult.Length ? DifficultyMult[z] : DifficultyMult[^1];
    }

    // Draw zone rings in Scene view for debugging
    void OnDrawGizmosSelected()
    {
        Vector3 center = CrashSitePosition;
        Gizmos.color = new Color(0f, 1f, 0.4f, 0.4f);
        foreach (float r in ZoneRadii)
            DrawCircleGizmo(center, r, 48);
    }

    static void DrawCircleGizmo(Vector3 center, float radius, int segs)
    {
        float step = 360f / segs;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segs; i++)
        {
            float rad = i * step * Mathf.Deg2Rad;
            Vector3 next = center + new Vector3(Mathf.Cos(rad) * radius, 0f, Mathf.Sin(rad) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
