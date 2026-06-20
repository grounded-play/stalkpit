using UnityEngine;

/// <summary>
/// Dynamic material manager for VR gloves.
/// Attaches to a player rig/manager GameObject in the scene.
/// Allows swapping the default VR glove materials to Scout/Engineer/Tank specific emissive gloves.
/// </summary>
public sealed class GloveMaterialManager : MonoBehaviour
{
    public static GloveMaterialManager Instance { get; private set; }

    [Header("Glove Materials")]
    [SerializeField] Material neutralMaterial;
    [SerializeField] Material scoutMaterial;
    [SerializeField] Material engineerMaterial;
    [SerializeField] Material tankMaterial;

    [Header("Injured Glove Materials")]
    [SerializeField] Material neutralInjuredMaterial;
    [SerializeField] Material scoutInjuredMaterial;
    [SerializeField] Material engineerInjuredMaterial;
    [SerializeField] Material tankInjuredMaterial;

    [Header("Health Options")]
    [SerializeField] float injuredHealthThreshold = 40f;

    Transform _leftHand;
    Transform _rightHand;

    CrewToken.UnitType _currentUnitType = CrewToken.UnitType.None;
    bool _isInjured = false;

    public CrewToken.UnitType CurrentUnitType => _currentUnitType;
    public event System.Action<CrewToken.UnitType> OnClassChanged;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        FindHands();
    }

    void Start()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnVitalsChanged += HandleVitalsChanged;
            UpdateInjuryState(SurvivalSystem.Instance.CurrentHealth);
        }

        // Apply initial class selected from Main Menu
        int selectedClass = PlayerPrefs.GetInt("SelectedClass", -1);
        if (selectedClass != -1)
        {
            ApplyGloveMaterial((CrewToken.UnitType)selectedClass);
        }
    }

    void OnDestroy()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnVitalsChanged -= HandleVitalsChanged;
        }
    }

    void HandleVitalsChanged(float health, float oxygen)
    {
        UpdateInjuryState(health);
    }

    void UpdateInjuryState(float health)
    {
        bool targetInjured = health <= injuredHealthThreshold;
        if (targetInjured != _isInjured)
        {
            _isInjured = targetInjured;
            ApplyGloveMaterial(_currentUnitType);
        }
    }

    void Update()
    {
        // Hands can be loaded/activated dynamically, resolve lazily
        FindHands();
    }

    void FindHands()
    {
        if (_leftHand == null)
        {
            var go = GameObject.Find("Left Hand")
                  ?? GameObject.Find("LeftHand")
                  ?? GameObject.Find("Fallback_LeftHand_WristAnchor");
            if (go != null) _leftHand = go.transform;
        }
        if (_rightHand == null)
        {
            var go = GameObject.Find("Right Hand")
                  ?? GameObject.Find("RightHand");
            if (go != null) _rightHand = go.transform;
        }
    }

    /// <summary>
    /// Applies a class-specific glove material to a hand.
    /// </summary>
    public void ApplyGloveMaterial(CrewToken.UnitType unitType, Transform specificHand = null)
    {
        _currentUnitType = unitType;
        Material targetMat = GetMaterialForType(unitType, _isInjured);
        if (targetMat == null) return;

        if (specificHand != null)
        {
            ApplyMaterialToHand(specificHand, targetMat);
        }
        else
        {
            ApplyMaterialToHand(_leftHand, targetMat);
            ApplyMaterialToHand(_rightHand, targetMat);
        }

        OnClassChanged?.Invoke(unitType);
    }

    /// <summary>
    /// Reverts hand glove materials to the neutral state.
    /// </summary>
    public void ApplyNeutralGloveMaterial(Transform specificHand = null)
    {
        ApplyGloveMaterial(CrewToken.UnitType.None, specificHand);
    }

    Material GetMaterialForType(CrewToken.UnitType type, bool injured)
    {
        if (injured)
        {
            switch (type)
            {
                case CrewToken.UnitType.Scout: return scoutInjuredMaterial != null ? scoutInjuredMaterial : scoutMaterial;
                case CrewToken.UnitType.Engineer: return engineerInjuredMaterial != null ? engineerInjuredMaterial : engineerMaterial;
                case CrewToken.UnitType.Tank: return tankInjuredMaterial != null ? tankInjuredMaterial : tankMaterial;
                default: return neutralInjuredMaterial != null ? neutralInjuredMaterial : neutralMaterial;
            }
        }
        else
        {
            switch (type)
            {
                case CrewToken.UnitType.Scout: return scoutMaterial;
                case CrewToken.UnitType.Engineer: return engineerMaterial;
                case CrewToken.UnitType.Tank: return tankMaterial;
                default: return neutralMaterial;
            }
        }
    }

    void ApplyMaterialToHand(Transform hand, Material mat)
    {
        if (hand == null) return;

        // Recursively find and swap materials on mesh renderers in hand hierarchy
        var renderers = hand.GetComponentsInChildren<Renderer>(includeInactive: true);
        foreach (var r in renderers)
        {
            // Skip line pointers, laser beams, UI cursors, etc.
            if (r is LineRenderer || r is TrailRenderer) continue;
            if (r.gameObject.name == "VRRayCursor") continue;

            r.sharedMaterial = mat;
        }
    }
}
