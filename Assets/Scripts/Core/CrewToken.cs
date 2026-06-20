using System;
using UnityEngine;

/// <summary>
/// Represents a Scout/Engineer/Tank crew unit as a physical token on the holographic command table.
/// Handles selection glow, move-order lerp, portrait sprite, and unit health tracking.
/// </summary>
public sealed class CrewToken : MonoBehaviour
{
    public enum UnitType { None = -1, Scout = 0, Engineer = 1, Tank = 2 }

    [Header("Identity")]
    [SerializeField] UnitType unitType;

    [Header("Visual")]
    [SerializeField] Light selectionGlow;
    [SerializeField] MeshRenderer baseMesh;

    [Header("Movement")]
    [SerializeField] float moveSpeed = 0.4f;

    [Header("Health")]
    [SerializeField] float maxHealth = 100f;
    private float _currentHealth;

    public UnitType Type            => unitType;
    public bool     IsMoving        => _isMoving;
    public float    CurrentHealth   => _currentHealth;
    public float    MaxHealth       => maxHealth;
    public float    Health01        => maxHealth <= 0f ? 0f : Mathf.Clamp01(_currentHealth / maxHealth);
    public bool     IsAlive         => _currentHealth > 0f;

    public int      GridX           { get; set; }
    public int      GridZ           { get; set; }

    public event Action<float, float> OnHealthChanged;

    private bool    _isSelected;
    private bool    _isMoving;
    private Vector3 _targetPos;

    static readonly Color GlowColorNormal   = new Color(0f, 1f, 0.53f);
    static readonly Color GlowColorSelected = new Color(1f, 0.95f, 0.0f);

    void Update()
    {
        if (!_isMoving) return;

        transform.position = Vector3.MoveTowards(transform.position, _targetPos, moveSpeed * Time.deltaTime);
        if (Vector3.Distance(transform.position, _targetPos) < 0.002f)
        {
            transform.position = _targetPos;
            _isMoving = false;
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void Select(Transform grabbingHand = null)
    {
        _isSelected = true;
        if (selectionGlow != null)
        {
            selectionGlow.color     = GlowColorSelected;
            selectionGlow.intensity = 1.4f;
        }
        SetBaseEmission(new Color(0.35f, 0.30f, 0f) * 1.5f);

        if (GloveMaterialManager.Instance != null)
        {
            GloveMaterialManager.Instance.ApplyGloveMaterial(unitType, grabbingHand);
        }
    }

    public void Deselect(Transform grabbingHand = null)
    {
        _isSelected = false;
        if (selectionGlow != null)
        {
            selectionGlow.color     = GlowColorNormal;
            selectionGlow.intensity = 0.5f;
        }
        SetBaseEmission(Color.black);

        if (GloveMaterialManager.Instance != null)
        {
            GloveMaterialManager.Instance.ApplyNeutralGloveMaterial(grabbingHand);
        }
    }

    public void OrderMoveTo(Vector3 worldPos)
    {
        _targetPos = worldPos;
        _isMoving  = true;
    }

    // ── Internals ─────────────────────────────────────────────────────────────

    void SetBaseEmission(Color c)
    {
        if (baseMesh == null) return;
        var mat = baseMesh.sharedMaterial;
        if (mat == null) return;
        mat.SetColor("_EmissionColor", c);
    }

    void Awake()
    {
        _currentHealth = maxHealth;
        GridX = 0;
        GridZ = 0;
        if (selectionGlow != null)
        {
            selectionGlow.color     = GlowColorNormal;
            selectionGlow.intensity = 0.5f;
        }
    }

    // ── Health API ────────────────────────────────────────────────────────────

    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f) return;
        SetHealth(_currentHealth - amount);
        if (!IsAlive) OnUnitDown();
    }

    public void Heal(float amount)
    {
        if (!IsAlive || amount <= 0f) return;
        SetHealth(_currentHealth + amount);
    }

    public void SetHealth(float value)
    {
        float nextHealth = Mathf.Clamp(value, 0f, maxHealth);
        if (Mathf.Approximately(_currentHealth, nextHealth))
            return;

        _currentHealth = nextHealth;
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    void OnUnitDown()
    {
        if (selectionGlow != null)
        {
            selectionGlow.color     = new Color(1f, 0.1f, 0.1f);
            selectionGlow.intensity = 0.3f;
        }
        SetBaseEmission(new Color(0.2f, 0f, 0f));
    }
}
