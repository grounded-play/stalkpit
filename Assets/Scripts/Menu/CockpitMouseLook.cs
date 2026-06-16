using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Desktop mouse-look for the menu cockpit.
/// Hold right mouse button to look around. Release to snap back toward center.
/// Left click still works normally for UI buttons.
/// </summary>
public class CockpitMouseLook : MonoBehaviour
{
    [SerializeField] Transform rigRoot;          // rotated on Y (yaw)
    [SerializeField] float     sensitivity  = 0.8f;
    [SerializeField] float     yawLimit     = 180f;  // Allow full 360-degree yaw rotation
    [SerializeField] float     pitchLimit   = 80f;   // Look higher and lower
    [SerializeField] float     returnSpeed  = 0f;    // Set to 0 to disable snap-back

    // Scales raw pixel delta to match smooth mouse sensitivity
    const float k_PixelScale = 0.02f;

    float _yaw;
    float _pitch;
    bool  _looking;

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        _looking = mouse.rightButton.isPressed;

        if (_looking)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;

            Vector2 delta = mouse.delta.ReadValue();
            _yaw   += delta.x * sensitivity * k_PixelScale;
            _pitch -= delta.y * sensitivity * k_PixelScale;
            _yaw   = Mathf.Clamp(_yaw,   -yawLimit,  yawLimit);
            _pitch = Mathf.Clamp(_pitch, -pitchLimit, pitchLimit);
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        // Yaw on the rig root, pitch on this camera transform
        if (rigRoot != null)
            rigRoot.localRotation = Quaternion.Euler(0f, _yaw, 0f);

        transform.localRotation = Quaternion.Euler(_pitch - 2f, 0f, 0f);
    }
}
