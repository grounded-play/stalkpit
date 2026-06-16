using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class MenuDesktopMouseLook : MonoBehaviour
{
    [SerializeField] float sensitivity = 1.8f;
    private float rotationX = 0f;
    private float rotationY = 0f;

    // Scales raw pixel delta to roughly match legacy Input.GetAxis("Mouse X/Y") magnitude
    const float k_PixelScale = 0.1f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector3 rot = transform.localEulerAngles;
        rotationY = rot.y;
        rotationX = rot.x;
    }

    void Update()
    {
        var mouse    = Mouse.current;
        var keyboard = Keyboard.current;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            // Toggle cursor lock back with left click
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        if (mouse != null)
        {
            Vector2 delta  = mouse.delta.ReadValue();
            float mouseX   = delta.x * sensitivity * k_PixelScale;
            float mouseY   = delta.y * sensitivity * k_PixelScale;

            rotationY += mouseX;
            rotationX -= mouseY;
            rotationX = Mathf.Clamp(rotationX, -85f, 85f);

            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0f);
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
