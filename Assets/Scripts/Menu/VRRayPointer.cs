using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Draws a neon-green ray pointer from a VR hand controller toward UI canvases.
/// Attach to the hand anchor game object inside the XR rig.
/// Queries XRRayInteractor for the actual hit point when present; falls back to
/// Physics.Raycast so it works even without an XR Interaction Toolkit ray interactor.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public sealed class VRRayPointer : MonoBehaviour
{
    [Header("Ray Visual")]
    [SerializeField] float maxRayLength = 4.5f;
    [SerializeField] float startWidth   = 0.003f;
    [SerializeField] float endWidth     = 0.001f;
    [SerializeField] Color rayColor     = new Color(0f, 1f, 0.53f, 0.80f);

    [Header("Cursor Dot")]
    [SerializeField] float cursorRadius = 0.010f;
    [SerializeField] Color cursorColor  = new Color(0f, 1f, 0.53f, 1f);

    LineRenderer   _line;
    GameObject     _cursor;
    XRRayInteractor _xrRay;

    void Awake()
    {
        _line = GetComponent<LineRenderer>();
        _line.positionCount = 2;
        _line.startWidth    = startWidth;
        _line.endWidth      = endWidth;
        _line.useWorldSpace = true;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;

        var lineMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lineMat.color = rayColor;
        _line.material = lineMat;

        // Cursor dot sphere
        _cursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _cursor.name = "VRRayCursor";
        Destroy(_cursor.GetComponent<Collider>());
        _cursor.transform.localScale = Vector3.one * (cursorRadius * 2f);
        var cursorMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        cursorMat.color = cursorColor;
        _cursor.GetComponent<MeshRenderer>().material = cursorMat;
        _cursor.SetActive(false);

        // Optional XRRayInteractor on same or parent GameObject
        _xrRay = GetComponentInParent<XRRayInteractor>(includeInactive: true);
    }

    void LateUpdate()
    {
        Vector3 origin   = transform.position;
        Vector3 endpoint = origin + transform.forward * maxRayLength;
        bool    hasHit   = false;

        // 1. Ask XRRayInteractor for its authoritative hit point (handles TrackedDeviceGraphicRaycaster)
        if (_xrRay != null && _xrRay.isActiveAndEnabled)
        {
            if (_xrRay.TryGetHitInfo(out Vector3 hitPos, out _, out _, out bool validTarget) && validTarget)
            {
                endpoint = hitPos;
                hasHit   = true;
            }
            else if (_xrRay.TryGetCurrentUIRaycastResult(out RaycastResult uiResult) && uiResult.isValid)
            {
                endpoint = uiResult.worldPosition;
                hasHit   = true;
            }
        }

        // 2. Physics fallback — catches world-space geometry and any BoxCollider on the canvas
        if (!hasHit && Physics.Raycast(origin, transform.forward, out RaycastHit physHit, maxRayLength))
        {
            endpoint = physHit.point;
            hasHit   = true;
        }

        _line.SetPosition(0, origin);
        _line.SetPosition(1, endpoint);

        _cursor.SetActive(hasHit);
        if (hasHit)
            _cursor.transform.position = endpoint;
    }

    void OnDestroy()
    {
        if (_cursor != null)
            Destroy(_cursor);
    }
}
