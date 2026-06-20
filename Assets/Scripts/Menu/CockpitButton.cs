using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public sealed class CockpitButton : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] Color idleColor    = new Color(0.05f, 0.22f, 0.05f);
    [SerializeField] Color hoverColor   = new Color(0.10f, 0.80f, 0.10f);
    [SerializeField] Color pressedColor = new Color(0.80f, 1.00f, 0.30f);
    [SerializeField] float pressDepth   = 0.008f;
    [SerializeField] float pressSpeed   = 18f;

    [Header("Audio")]
    [SerializeField] AudioClip clickSfx;

    [Header("Events")]
    public UnityEvent OnPressed;

    Renderer   _rend;
    AudioSource _audio;
    MaterialPropertyBlock _mpb;
    static readonly int s_ColorId = Shader.PropertyToID("_BaseColor");
    static readonly int s_EmitId  = Shader.PropertyToID("_EmissionColor");

    Vector3  _restPos;
    Vector3  _pressedPos;
    bool     _hovered;
    bool     _pressed;
    Camera   _cam;

    void Awake()
    {
        _rend     = GetComponentInChildren<Renderer>();
        _mpb      = new MaterialPropertyBlock();
        _restPos  = transform.localPosition;
        _pressedPos = _restPos - transform.forward * pressDepth;

        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        _audio.spatialBlend = 1f;
        _audio.minDistance = 0.5f;
        _audio.maxDistance = 4f;
    }

    void Start()
    {
        _cam = Camera.main;
        SetColor(idleColor, idleColor * 0.3f);
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || _cam == null) return;

        // Raycast from camera through mouse position
        Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
        bool hit = Physics.Raycast(ray, out RaycastHit info, 10f)
                   && info.collider != null
                   && info.collider.transform == transform;

        // Hover enter/exit
        if (hit && !_hovered) { _hovered = true;  SetColor(hoverColor, hoverColor * 0.6f); }
        if (!hit && _hovered) { _hovered = false; _pressed = false; SetColor(idleColor, idleColor * 0.3f); }

        // Press
        if (_hovered && mouse.leftButton.wasPressedThisFrame)
        {
            _pressed = true;
            SetColor(pressedColor, pressedColor);
            if (clickSfx) _audio.PlayOneShot(clickSfx);
            OnPressed.Invoke();
        }

        if (_pressed && mouse.leftButton.wasReleasedThisFrame)
        {
            _pressed = false;
            SetColor(_hovered ? hoverColor : idleColor,
                     _hovered ? hoverColor * 0.6f : idleColor * 0.3f);
        }

        // Animate press depth
        Vector3 target = _pressed ? _pressedPos : _restPos;
        transform.localPosition = Vector3.Lerp(transform.localPosition, target, Time.deltaTime * pressSpeed);
    }

    void SetColor(Color base_, Color emit)
    {
        if (_rend == null) return;
        _rend.GetPropertyBlock(_mpb);
        _mpb.SetColor(s_ColorId, base_);
        _mpb.SetColor(s_EmitId,  emit);
        _rend.SetPropertyBlock(_mpb);
    }

    // Called from inspector or other scripts to flash the button
    public void Flash(Color c, float duration = 0.15f)
        => StartCoroutine(FlashRoutine(c, duration));

    System.Collections.IEnumerator FlashRoutine(Color c, float dur)
    {
        SetColor(c, c);
        yield return new WaitForSeconds(dur);
        SetColor(_pressed ? pressedColor : (_hovered ? hoverColor : idleColor),
                 _pressed ? pressedColor : (_hovered ? hoverColor * 0.6f : idleColor * 0.3f));
    }
}
