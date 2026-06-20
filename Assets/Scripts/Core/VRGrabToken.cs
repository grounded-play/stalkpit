using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

[RequireComponent(typeof(CrewToken))]
public sealed class VRGrabToken : MonoBehaviour
{
    [SerializeField] float grabRadius = 0.12f;
    [SerializeField] LayerMask mapTileLayer = ~0;

    CrewToken _crewToken;
    TacticalMapDisplay _mapDisplay;

    bool _isGrabbed;
    InputDeviceCharacteristics _grabbingHandChar;
    Transform _grabbingHandTrans;

    Transform _leftHand;
    Transform _rightHand;

    void Awake()
    {
        _crewToken = GetComponent<CrewToken>();
        _mapDisplay = GameObject.FindFirstObjectByType<TacticalMapDisplay>();
        FindHands();
    }

    void Update()
    {
        FindHands();

        if (_isGrabbed)
        {
            UpdateGrabPosition();
        }
        else
        {
            CheckGrabProximity();
        }
    }

    void FindHands()
    {
        if (_leftHand == null)
        {
            var leftGO = GameObject.Find("Left Hand") ?? GameObject.Find("LeftHand") ?? GameObject.Find("Fallback_LeftHand_WristAnchor");
            if (leftGO != null) _leftHand = leftGO.transform;
        }
        if (_rightHand == null)
        {
            var rightGO = GameObject.Find("Right Hand") ?? GameObject.Find("RightHand");
            if (rightGO != null) _rightHand = rightGO.transform;
        }
    }

    void CheckGrabProximity()
    {
        TryGrabWithHand(_leftHand, InputDeviceCharacteristics.Left | InputDeviceCharacteristics.Controller);
        TryGrabWithHand(_rightHand, InputDeviceCharacteristics.Right | InputDeviceCharacteristics.Controller);
    }

    void TryGrabWithHand(Transform handTrans, InputDeviceCharacteristics handChar)
    {
        if (handTrans == null) return;

        float dist = Vector3.Distance(transform.position, handTrans.position);
        if (dist <= grabRadius)
        {
            var device = GetXRDevice(handChar);
            if (device.isValid && device.TryGetFeatureValue(CommonUsages.gripButton, out bool gripPressed) && gripPressed)
            {
                _isGrabbed = true;
                _grabbingHandChar = handChar;
                _grabbingHandTrans = handTrans;

                _crewToken.Select(_grabbingHandTrans);

                // Stop active moving lerps
                var targetField = typeof(CrewToken).GetField("_isMoving", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (targetField != null)
                {
                    targetField.SetValue(_crewToken, false);
                }

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlayUIClick();
            }
        }
    }

    void UpdateGrabPosition()
    {
        if (_grabbingHandTrans == null)
        {
            ReleaseGrab();
            return;
        }

        var device = GetXRDevice(_grabbingHandChar);
        if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.gripButton, out bool gripPressed) || !gripPressed)
        {
            ReleaseGrab();
            return;
        }

        // Follow hand position smoothly
        transform.position = _grabbingHandTrans.position;
        transform.rotation = _grabbingHandTrans.rotation;
    }

    void ReleaseGrab()
    {
        _isGrabbed = false;
        Transform prevHand = _grabbingHandTrans;
        _grabbingHandTrans = null;
        _crewToken.Deselect(prevHand);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIClick();

        // Raycast down to find MapTile
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 2.0f, mapTileLayer))
        {
            var tile = hit.collider.GetComponent<MapTile>();
            if (tile != null && _mapDisplay != null)
            {
                _crewToken.GridX = tile.GridX;
                _crewToken.GridZ = tile.GridZ;

                Vector3 targetPos = _mapDisplay.GetWorldPosForCell(tile.GridX, tile.GridZ);
                
                // Snap directly
                transform.position = targetPos;
                _mapDisplay.RevealCell(tile.GridX, tile.GridZ);

                // Update OrderController text if available
                var orderCtrl = GameObject.FindFirstObjectByType<OrderController>();
                if (orderCtrl != null)
                {
                    var setStatusMethod = typeof(OrderController).GetMethod("SetStatus", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (setStatusMethod != null)
                    {
                        setStatusMethod.Invoke(orderCtrl, new object[] { $"OPERATIVE PLACED: {_crewToken.Type.ToString().ToUpper()}\nPOSITION [{tile.GridX},{tile.GridZ}]" });
                    }
                }

                // Track token movements for achievement: TOKEN_TRIO_MOVED
                TrackTokenMoved(tile.GridX, tile.GridZ);
                return;
            }
        }

        // If dropped outside of table, lerp/snap back to default start/current target position
        // We can just query its targetPos field or let it stay where dropped. Leaving it at dropped position is fine.
    }

    void TrackTokenMoved(int x, int z)
    {
        // Don't count start tile (0,0)
        if (x == 0 && z == 0) return;

        string unitName = _crewToken.Type.ToString();
        PlayerPrefs.SetInt("TokenMoved_" + unitName, 1);
        PlayerPrefs.Save();

        if (PlayerPrefs.GetInt("TokenMoved_Scout") == 1 &&
            PlayerPrefs.GetInt("TokenMoved_Engineer") == 1 &&
            PlayerPrefs.GetInt("TokenMoved_Tank") == 1)
        {
            UnlockAchievement("TOKEN_TRIO_MOVED");
        }
    }

    void UnlockAchievement(string id)
    {
        try
        {
            var achType = Type.GetType("AchievementManager");
            if (achType != null)
            {
                var instanceProp = achType.GetProperty("Instance");
                if (instanceProp != null)
                {
                    var achInstance = instanceProp.GetValue(null);
                    if (achInstance != null)
                    {
                        var unlockMethod = achType.GetMethod("Unlock");
                        if (unlockMethod != null)
                        {
                            unlockMethod.Invoke(achInstance, new object[] { id });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[VRGrabToken] Failed to unlock {id} achievement: {ex.Message}");
        }
    }

    InputDevice GetXRDevice(InputDeviceCharacteristics characteristics)
    {
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(characteristics, devices);
        return devices.Count > 0 ? devices[0] : default;
    }
}
