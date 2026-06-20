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

    public void Configure(PickupType pickupType, float pickupValue, AudioClip sfx = null)
    {
        type = pickupType;
        value = pickupValue;
        pickupSfx = sfx;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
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
        else if (type == PickupType.Scrap)
        {
            if (GameSceneManager.Instance != null)
                GameSceneManager.Instance.AddScrap((int)value);
            else if (SurfaceWorldManager.Instance != null)
                SurfaceWorldManager.Instance.AddScrap((int)value);
        }

        if (pickupSfx != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play3D(pickupSfx, transform.position, 1f, 1f, 12f);
            else
                AudioSource.PlayClipAtPoint(pickupSfx, transform.position, 1.0f);
        }

        Destroy(gameObject);
    }
}
