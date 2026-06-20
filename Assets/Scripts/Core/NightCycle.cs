using UnityEngine;

/// <summary>
/// Rotates the scene's directional light to simulate a night/day cycle.
/// On an alien planet, night is permanent — the "sun" is a distant star that
/// barely crests the horizon, so we clamp max intensity low and keep ambient dark.
/// </summary>
public sealed class NightCycle : MonoBehaviour
{
    public static NightCycle Instance { get; private set; }

    [SerializeField] Light   sunLight;
    [SerializeField] float   cycleDurationSeconds = 180f;
    [SerializeField] Color   nightAmbient    = new Color(0.015f, 0.020f, 0.035f);
    [SerializeField] Color   starfieldTint   = new Color(0.00f,  0.80f,  1.00f);

    float _t;

    public float NormalizedTime => _t;

    void Awake()
    {
        Instance = this;
        _t = 0.25f; // start just past "midnight" — horizon glow already visible
    }

    void Update()
    {
        _t = (_t + Time.deltaTime / cycleDurationSeconds) % 1f;

        // Distant star — barely above horizon for ~30 % of cycle
        float angle = _t * 360f - 90f;
        transform.rotation = Quaternion.Euler(angle, 30f, 0f);

        if (sunLight != null)
        {
            // Sun height: -1 (below) to +1 (above); low max so the sky stays mostly dark
            float sinH = Mathf.Sin(_t * Mathf.PI * 2f);
            sunLight.intensity = Mathf.Clamp01(sinH) * 0.35f;
            sunLight.color = Color.Lerp(
                new Color(0.6f, 0.3f, 0.8f),   // alien purple rise
                new Color(0.9f, 0.85f, 1.0f),  // cold white zenith
                Mathf.Clamp01(sinH));
        }

        // Ambient stays dark; tiny blue-purple bleed from star field
        RenderSettings.ambientLight = Color.Lerp(
            nightAmbient,
            nightAmbient + starfieldTint * 0.012f,
            Mathf.Clamp01(Mathf.Sin(_t * Mathf.PI * 2f) + 0.25f));
    }
}
