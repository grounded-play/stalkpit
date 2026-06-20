using UnityEngine;

/// <summary>
/// Positioned on a primitive mesh (e.g. Capsule) representing the player's torso.
/// Tracks the headset camera's XZ position and yaw rotation, and dynamically
/// swaps materials to match the player's current suit class.
/// </summary>
public sealed class VRBodyManager : MonoBehaviour
{
    [Header("Tracking")]
    [SerializeField] Transform vrCamera;
    [SerializeField] float heightOffset = 0.65f;
    [SerializeField] float followSpeed = 15f;
    [SerializeField] float rotationSpeed = 10f;

    [Header("Suit Materials")]
    [SerializeField] Renderer bodyRenderer;
    [SerializeField] Material defaultSuitMat;
    [SerializeField] Material scoutSuitMat;
    [SerializeField] Material engineerSuitMat;
    [SerializeField] Material tankSuitMat;

    void Start()
    {
        if (vrCamera == null)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                vrCamera = cam.transform;
            }
        }

        if (bodyRenderer == null)
        {
            bodyRenderer = GetComponent<Renderer>();
        }

        // Apply initial material
        int initialClass = PlayerPrefs.GetInt("SelectedClass", 0);
        ApplySuitMaterial((CrewToken.UnitType)initialClass);

        // Subscribe to glove class change events
        if (GloveMaterialManager.Instance != null)
        {
            GloveMaterialManager.Instance.OnClassChanged += HandleClassChanged;
            
            // If GloveMaterialManager already has a class, prioritize it
            if (GloveMaterialManager.Instance.CurrentUnitType != CrewToken.UnitType.None)
            {
                ApplySuitMaterial(GloveMaterialManager.Instance.CurrentUnitType);
            }
        }
    }

    void OnDestroy()
    {
        if (GloveMaterialManager.Instance != null)
        {
            GloveMaterialManager.Instance.OnClassChanged -= HandleClassChanged;
        }
    }

    void LateUpdate()
    {
        if (vrCamera == null) return;

        // Position torso directly under the headset camera, with a height offset
        Vector3 targetPos = vrCamera.position - Vector3.up * heightOffset;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);

        // Match head yaw rotation (lock pitch and roll)
        Vector3 forward = vrCamera.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(forward.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
        }
    }

    void HandleClassChanged(CrewToken.UnitType unitType)
    {
        ApplySuitMaterial(unitType);
    }

    public void ApplySuitMaterial(CrewToken.UnitType unitType)
    {
        if (bodyRenderer == null) return;

        Material targetMat = defaultSuitMat;
        switch (unitType)
        {
            case CrewToken.UnitType.Scout:
                targetMat = scoutSuitMat != null ? scoutSuitMat : defaultSuitMat;
                break;
            case CrewToken.UnitType.Engineer:
                targetMat = engineerSuitMat != null ? engineerSuitMat : defaultSuitMat;
                break;
            case CrewToken.UnitType.Tank:
                targetMat = tankSuitMat != null ? tankSuitMat : defaultSuitMat;
                break;
        }

        if (targetMat != null)
        {
            bodyRenderer.sharedMaterial = targetMat;
        }
    }
}
