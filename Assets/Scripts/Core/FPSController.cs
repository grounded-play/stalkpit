using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class FPSController : MonoBehaviour
{
    public static FPSController Instance { get; private set; }

    [Header("Movement")]
    [SerializeField] float walkSpeed = 4.5f;
    [SerializeField] float sprintSpeed = 8.0f;
    [SerializeField] float gravity = -12f;

    [Header("Look")]
    [SerializeField] Transform cameraAnchor;
    [SerializeField] float sensitivity = 1.5f;
    [SerializeField] float pitchMin = -80f;
    [SerializeField] float pitchMax = 80f;

    [Header("Interaction")]
    [SerializeField] float interactRange = 2.5f;
    [SerializeField] LayerMask interactLayers = ~0;

    CharacterController _cc;
    float _pitch;
    float _verticalVelocity;
    bool _cursorLocked;

    void Awake()
    {
        Instance = this;
        _cc = GetComponent<CharacterController>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    IEnumerator Start()
    {
        // Wait one frame so HybridInitializationManager can disable this rig on VR
        yield return null;
        if (!enabled || !gameObject.activeInHierarchy) yield break;
        if (SplashBoot.IsVR) { enabled = false; yield break; }
        LockCursor(true);
    }

    void Update()
    {
        HandleCursorToggle();
        if (_cursorLocked) HandleLook();
        HandleMove();
        HandleInteract();
    }

    void HandleCursorToggle()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            LockCursor(!_cursorLocked);
    }

    void HandleLook()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 delta = mouse.delta.ReadValue() * (sensitivity * 0.1f);
        transform.Rotate(0f, delta.x, 0f, Space.Self);

        _pitch = Mathf.Clamp(_pitch - delta.y, pitchMin, pitchMax);
        if (cameraAnchor != null)
            cameraAnchor.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    void HandleMove()
    {
        var kb = Keyboard.current;
        Vector3 dir = Vector3.zero;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed)    dir += Vector3.forward;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed)  dir += Vector3.back;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  dir += Vector3.left;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += Vector3.right;
        }

        bool sprinting = kb != null && kb.leftShiftKey.isPressed;
        float speed = (dir.sqrMagnitude > 0.01f)
            ? (sprinting ? sprintSpeed : walkSpeed)
            : 0f;

        Vector3 move = transform.TransformDirection(dir.normalized) * speed;

        if (_cc.isGrounded)
            _verticalVelocity = -0.5f;
        else
            _verticalVelocity += gravity * Time.deltaTime;

        move.y = _verticalVelocity;
        _cc.Move(move * Time.deltaTime);
    }

    void HandleInteract()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.eKey.wasPressedThisFrame) return;

        Transform cam = cameraAnchor != null ? cameraAnchor : transform;
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, interactRange, interactLayers, QueryTriggerInteraction.Collide))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            interactable?.Interact(gameObject);
        }
    }

    void LockCursor(bool locked)
    {
        _cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void SetWalkSpeed(float speed) => SetMovementSpeeds(speed, Mathf.Max(1f, speed) * 1.8f);

    public void SetMovementSpeeds(float walk, float sprint)
    {
        walkSpeed = Mathf.Max(1f, walk);
        sprintSpeed = Mathf.Max(walkSpeed, sprint);
    }
}
