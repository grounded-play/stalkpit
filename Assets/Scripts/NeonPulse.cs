using UnityEngine;

/// <summary>
/// Pulses emission intensity on a Renderer using a MaterialPropertyBlock.
/// Attach to any world-space emissive renderer to make it breathe at runtime.
/// </summary>
[RequireComponent(typeof(Renderer))]
public sealed class NeonPulse : MonoBehaviour
{
    [SerializeField] Color baseEmission = new Color(0f, 1f, 0.42f);
    [SerializeField] float minIntensity = 0.7f;
    [SerializeField] float maxIntensity = 2.8f;
    [SerializeField] float speed        = 1.4f;
    [SerializeField] float phaseOffset  = 0f;

    Renderer             _renderer;
    MaterialPropertyBlock _mpb;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _mpb      = new MaterialPropertyBlock();
    }

    void Update()
    {
        float t         = Mathf.Sin((Time.time * speed) + phaseOffset) * 0.5f + 0.5f;
        float intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
        _mpb.SetColor("_EmissionColor", baseEmission * intensity);
        _renderer.SetPropertyBlock(_mpb);
    }
}
