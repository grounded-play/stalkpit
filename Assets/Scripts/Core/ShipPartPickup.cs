using UnityEngine;

[DisallowMultipleComponent]
public sealed class ShipPartPickup : MonoBehaviour
{
    [SerializeField] float rotateSpeed = 45f;
    [SerializeField] AudioClip pickupSfx;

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
        if (SurfaceWorldManager.Instance != null)
        {
            SurfaceWorldManager.Instance.CollectShipPart();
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
