using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Valve.VR;

/// <summary>
/// VR locomotion: smooth left-stick movement, right-stick snap turn, trigger teleport.
/// Uses SteamVR Input actions when available (requires Window > SteamVR Input > Save and Generate),
/// falls back to Unity XRI InputDevices API otherwise.
///
/// SteamVR actions used:
///   /actions/platformer/in/Move      (Vector2) – left-stick locomotion
///   /actions/default/in/Teleport     (Boolean) – right trigger teleport
///   /actions/default/in/SnapTurnLeft (Boolean) – snap turn -45°
///   /actions/default/in/SnapTurnRight(Boolean) – snap turn +45°
/// </summary>
[DisallowMultipleComponent]
public sealed class VRLocomotionManager : MonoBehaviour
{
    [Header("Smooth Locomotion")]
    [SerializeField] float moveSpeed       = 2.5f;
    [SerializeField] float joystickDeadzone = 0.2f;

    [Header("Snap Turn")]
    [SerializeField] float snapTurnAngle     = 45f;
    [SerializeField] float snapTurnThreshold = 0.7f;

    [Header("Teleport")]
    [SerializeField] Material laserMaterial;
    [SerializeField] float    maxTeleportDistance = 10f;
    [SerializeField] LayerMask groundLayer        = ~0;

    [Header("Shortcut")]
    [SerializeField] Vector3 tablePosition = new Vector3(0f, 0f, -1.35f);

    // SteamVR actions — loaded lazily; null if SteamVR runtime is absent
    LineRenderer _leftLaser;
    LineRenderer _rightLaser;

    bool _rightStickReturned = true;
    bool _isTeleportingLeft;
    bool _isTeleportingRight;

    Transform _leftHand;
    Transform _rightHand;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void Awake()
    {
        FindHands();
        SetupLasers();
    }

    void Update()
    {
        FindHands();

        bool hasHmd = false;
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);
        if (devices.Count > 0 && devices[0].isValid)
        {
            hasHmd = true;
        }

        if (SteamVR.active || hasHmd)
        {
            HandleSmoothLocomotion();
            HandleSnapTurn();
            HandleTeleport(InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller,
                           ref _isTeleportingRight, _rightHand, _rightLaser,
                           SteamVR_Actions.default_Teleport, SteamVR_Input_Sources.RightHand);
            HandleTeleport(InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller,
                           ref _isTeleportingLeft, _leftHand, _leftLaser,
                           SteamVR_Actions.default_Teleport, SteamVR_Input_Sources.LeftHand);
            HandleInstantTableReturn();
        }
        else
        {
            HandleDesktopLocomotion();
        }
    }

    // ── Desktop Controls Fallback ─────────────────────────────────────────────

    void HandleDesktopLocomotion()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (kb == null) return;

        // W/S/A/D or Arrows for translation
        Vector3 dir = Vector3.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)
            dir += GetHeadForwardFlat();
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed)
            dir -= GetHeadForwardFlat();
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
            dir += GetHeadRightFlat();
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
            dir -= GetHeadRightFlat();

        if (dir.sqrMagnitude > 0.001f)
        {
            float speed = moveSpeed * (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed ? 2.5f : 1f);
            transform.position += dir.normalized * speed * Time.deltaTime;
        }

        // Q/E for snap turning
        if (kb.qKey.wasPressedThisFrame)
        {
            RotateRig(-snapTurnAngle);
        }
        if (kb.eKey.wasPressedThisFrame)
        {
            RotateRig(snapTurnAngle);
        }

        // Mouse right-drag rotation
        if (mouse != null && mouse.rightButton.isPressed)
        {
            float mouseX = mouse.delta.x.ReadValue();
            if (Mathf.Abs(mouseX) > 0.01f)
            {
                RotateRig(mouseX * 0.1f * snapTurnAngle);
            }
        }

        // R for table teleport
        if (kb.rKey.wasPressedThisFrame)
        {
            TeleportTo(tablePosition);
        }
    }

    // ── Smooth Locomotion ─────────────────────────────────────────────────────

    void HandleSmoothLocomotion()
    {
        Vector2 axis = ReadLeftStick();
        if (axis.sqrMagnitude < joystickDeadzone * joystickDeadzone) return;

        Vector3 forward  = GetHeadForwardFlat();
        Vector3 right    = Vector3.Cross(Vector3.up, forward);
        Vector3 moveDir  = forward * axis.y + right * axis.x;
        transform.position += moveDir.normalized * moveSpeed * axis.magnitude * Time.deltaTime;
    }

    Vector2 ReadLeftStick()
    {
        // Priority 1: SteamVR platformer/Move action
        if (SteamVR.active && SteamVR_Actions.platformer_Move != null)
        {
            try
            {
                Vector2 sv = SteamVR_Actions.platformer_Move.GetAxis(SteamVR_Input_Sources.LeftHand);
                if (sv.sqrMagnitude > 0.001f) return sv;
            }
            catch { }
        }

        // Priority 2: Unity XRI left thumbstick
        var dev = GetXRDevice(InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller);
        if (dev.isValid && dev.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 xri))
            return xri;

        return Vector2.zero;
    }

    Vector3 GetHeadForwardFlat()
    {
        Camera head = Camera.main;
        if (head != null)
        {
            Vector3 f = head.transform.forward;
            f.y = 0f;
            if (f.sqrMagnitude > 0.001f) return f.normalized;
        }
        return transform.forward;
    }

    Vector3 GetHeadRightFlat()
    {
        Camera head = Camera.main;
        if (head != null)
        {
            Vector3 r = head.transform.right;
            r.y = 0f;
            if (r.sqrMagnitude > 0.001f) return r.normalized;
        }
        return transform.right;
    }

    // ── Snap Turn ─────────────────────────────────────────────────────────────

    void HandleSnapTurn()
    {
        // SteamVR dedicated snap-turn actions (one button per direction)
        if (SteamVR.active && SteamVR_Actions.default_SnapTurnLeft != null && SteamVR_Actions.default_SnapTurnRight != null)
        {
            try
            {
                if (SteamVR_Actions.default_SnapTurnLeft.GetStateDown(SteamVR_Input_Sources.Any))  { RotateRig(-snapTurnAngle); return; }
                if (SteamVR_Actions.default_SnapTurnRight.GetStateDown(SteamVR_Input_Sources.Any)) { RotateRig( snapTurnAngle); return; }
            }
            catch { }
        }

        // Fallback: right thumbstick X threshold
        var dev = GetXRDevice(InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller);
        if (!dev.isValid) return;

        if (dev.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick))
        {
            if (_rightStickReturned)
            {
                if (stick.x > snapTurnThreshold)       { RotateRig( snapTurnAngle); _rightStickReturned = false; }
                else if (stick.x < -snapTurnThreshold) { RotateRig(-snapTurnAngle); _rightStickReturned = false; }
            }
            else if (Mathf.Abs(stick.x) < joystickDeadzone)
            {
                _rightStickReturned = true;
            }
        }
    }

    void RotateRig(float angle) => transform.Rotate(Vector3.up, angle, Space.World);

    // ── Teleport ──────────────────────────────────────────────────────────────

    void HandleTeleport(
        InputDeviceCharacteristics ctrl,
        ref bool isTeleporting,
        Transform hand,
        LineRenderer laser,
        SteamVR_Action_Boolean svAction,
        SteamVR_Input_Sources inputSource)
    {
        if (hand == null || laser == null) return;

        bool held = ReadTeleportHeld(ctrl, svAction, inputSource);

        if (held)
        {
            isTeleporting = true;
            laser.enabled = true;
            UpdateLaserAim(hand, laser);
        }
        else if (isTeleporting)
        {
            // Button released — execute teleport to aimed surface
            laser.enabled = false;
            isTeleporting = false;
            if (Physics.Raycast(hand.position, hand.forward, out RaycastHit hit, maxTeleportDistance, groundLayer))
                TeleportTo(hit.point);
        }
        else
        {
            laser.enabled = false;
        }
    }

    bool ReadTeleportHeld(
        InputDeviceCharacteristics ctrl,
        SteamVR_Action_Boolean svAction,
        SteamVR_Input_Sources src)
    {
        if (SteamVR.active && svAction != null)
        {
            try { return svAction.GetState(src); }
            catch { }
        }
        var dev = GetXRDevice(ctrl);
        return dev.isValid
               && dev.TryGetFeatureValue(CommonUsages.triggerButton, out bool t)
               && t;
    }

    void UpdateLaserAim(Transform hand, LineRenderer laser)
    {
        Vector3 origin = hand.position;
        Vector3 end    = origin + hand.forward * maxTeleportDistance;
        if (Physics.Raycast(origin, hand.forward, out RaycastHit hit, maxTeleportDistance, groundLayer))
            end = hit.point;
        laser.SetPosition(0, origin);
        laser.SetPosition(1, end);
    }

    void TeleportTo(Vector3 target)
    {
        Vector3 cur = transform.position;
        transform.position = new Vector3(target.x, cur.y, target.z);
    }

    // ── Left primary button: instant return to command table ──────────────────

    void HandleInstantTableReturn()
    {
        // 1. SteamVR Action
        if (SteamVR.active && SteamVR_Actions.default_InteractUI != null)
        {
            try
            {
                if (SteamVR_Actions.default_InteractUI.GetStateDown(SteamVR_Input_Sources.LeftHand))
                {
                    TeleportTo(tablePosition);
                    return;
                }
            }
            catch { }
        }

        // 2. Unity XRI fallback
        var dev = GetXRDevice(InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller);
        if (dev.isValid && dev.TryGetFeatureValue(CommonUsages.primaryButton, out bool pressed) && pressed)
        {
            TeleportTo(tablePosition);
        }
    }

    // ── Setup helpers ─────────────────────────────────────────────────────────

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
            var go = GameObject.Find("Right Hand") ?? GameObject.Find("RightHand");
            if (go != null) _rightHand = go.transform;
        }
    }

    void SetupLasers()
    {
        if (laserMaterial == null)
        {
            laserMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            laserMaterial.color = new Color(0f, 1f, 0.53f, 0.5f);
        }
        _leftLaser  = CreateLaser("LeftTeleportLaser");
        _rightLaser = CreateLaser("RightTeleportLaser");
    }

    LineRenderer CreateLaser(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.startWidth    = 0.01f;
        lr.endWidth      = 0.01f;
        lr.material      = laserMaterial;
        lr.positionCount = 2;
        lr.enabled       = false;
        return lr;
    }

    InputDevice GetXRDevice(InputDeviceCharacteristics chars)
    {
        var list = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(chars, list);
        return list.Count > 0 ? list[0] : default;
    }
}
