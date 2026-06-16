using UnityEngine;

public sealed class SurvivalPickup : MonoBehaviour
{
    public enum PickupType
    {
        Oxygen,
        Health,
        Scrap
    }

    [Header("Settings")]
    [SerializeField] PickupType type = PickupType.Oxygen;
    [SerializeField] float value = 25f;
    [SerializeField] float rotateSpeed = 45f;
    [SerializeField] AudioClip pickupSfx;

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        // Check for player tag or components
        if (other.CompareTag("Player") || other.GetComponentInParent<CharacterController>() != null || other.GetComponentInChildren<Camera>() != null)
        {
            ApplyPickup();
        }
    }

    void ApplyPickup()
    {
        if (type == PickupType.Oxygen && SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.AddOxygen(value);
        }
        else if (type == PickupType.Health && SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.AddHealth(value);
        }
        else if (type == PickupType.Scrap && GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.AddScrap((int)value);
        }

        // Play audio at parent position
        if (pickupSfx != null)
        {
            AudioSource.PlayClipAtPoint(pickupSfx, transform.position, 1.0f);
        }

        Destroy(gameObject);
    }
}
