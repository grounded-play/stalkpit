using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// WASD / Q-E fly movement for the desktop menu camera rig.
/// Attach to Desktop Rig Root. Speed multiplied by Shift.
/// </summary>
[RequireComponent(typeof(Transform))]
public sealed class CockpitDesktopMove : MonoBehaviour
{
    [SerializeField] float moveSpeed  = 2.5f;
    [SerializeField] float fastMult   = 3f;

    // Reference to the camera child so we can read its facing direction.
    [SerializeField] Camera cam;

    void Start()
    {
        if (cam == null) cam = GetComponentInChildren<Camera>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        Vector3 dir = Vector3.zero;

        // Forward / back — project camera forward onto horizontal plane
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)
            dir += HorizontalForward();
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)
            dir -= HorizontalForward();

        // Strafe
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
            dir += HorizontalRight();
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
            dir -= HorizontalRight();

        // Vertical
        if (kb.eKey.isPressed) dir += Vector3.up;
        if (kb.qKey.isPressed) dir -= Vector3.up;

        if (dir.sqrMagnitude < 0.001f) return;

        float speed = moveSpeed * (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? fastMult : 1f);
        transform.position += dir.normalized * speed * Time.deltaTime;
    }

    Vector3 HorizontalForward()
    {
        if (cam == null) return transform.forward;
        Vector3 f = cam.transform.forward;
        f.y = 0f;
        return f.sqrMagnitude > 0.001f ? f.normalized : transform.forward;
    }

    Vector3 HorizontalRight()
    {
        if (cam == null) return transform.right;
        Vector3 r = cam.transform.right;
        r.y = 0f;
        return r.sqrMagnitude > 0.001f ? r.normalized : transform.right;
    }
}
