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

    Transform _leftHand;
    Transform _rightHand;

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
        Material targetMat = GetMaterialForType(unitType);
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
    }

    /// <summary>
    /// Reverts hand glove materials to the neutral state.
    /// </summary>
    public void ApplyNeutralGloveMaterial(Transform specificHand = null)
    {
        if (neutralMaterial == null) return;

        if (specificHand != null)
        {
            ApplyMaterialToHand(specificHand, neutralMaterial);
        }
        else
        {
            ApplyMaterialToHand(_leftHand, neutralMaterial);
            ApplyMaterialToHand(_rightHand, neutralMaterial);
        }
    }

    Material GetMaterialForType(CrewToken.UnitType type)
    {
        switch (type)
        {
            case CrewToken.UnitType.Scout: return scoutMaterial;
            case CrewToken.UnitType.Engineer: return engineerMaterial;
            case CrewToken.UnitType.Tank: return tankMaterial;
            default: return neutralMaterial;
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
