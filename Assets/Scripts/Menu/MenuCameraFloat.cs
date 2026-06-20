using UnityEngine;

public class MenuCameraFloat : MonoBehaviour
{
    [SerializeField] float bobAmp   = 0.003f;
    [SerializeField] float bobSpeed = 0.3f;
    [SerializeField] float tiltAmp  = 0.12f;

    Vector3    originPos;
    Quaternion originRot;

    void Start()
    {
        originPos = transform.localPosition;
        originRot = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time * bobSpeed;
        transform.localPosition = originPos + new Vector3(
            Mathf.Sin(t * 0.71f) * bobAmp,
            Mathf.Sin(t)         * bobAmp,
            0f);
        if (GetComponent<MenuDesktopMouseLook>() == null && GetComponent<CockpitMouseLook>() == null)
        {
            transform.localRotation = originRot * Quaternion.Euler(
                Mathf.Sin(t * 0.47f) * tiltAmp,
                Mathf.Sin(t * 0.31f) * tiltAmp * 0.5f,
                0f);
        }
    }
}
