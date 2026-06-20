using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Animates a 4x4 walk spritesheet on a RawImage when hovered by the pointer.
/// Cycles through columns 0-3 on the specified row.
/// </summary>
[RequireComponent(typeof(RawImage))]
public sealed class AnimatedUICharacter : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Grid Options")]
    [SerializeField] int animRow = 3; // Typically row 3 is walk down/forward in 4x4 sheets
    [SerializeField] float fps = 8f;
    [SerializeField] bool animateOnHoverOnly = true;

    RawImage _rawImage;
    bool _isHovered;
    float _timer;
    int _currentCol;

    void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        UpdateUV(0);
    }

    void OnEnable()
    {
        _timer = 0f;
        _currentCol = 0;
        UpdateUV(0);
    }

    void Update()
    {
        if (animateOnHoverOnly && !_isHovered)
        {
            if (_currentCol != 0)
            {
                _currentCol = 0;
                UpdateUV(0);
            }
            return;
        }

        _timer += Time.deltaTime;
        if (_timer >= 1f / fps)
        {
            _timer -= 1f / fps;
            _currentCol = (_currentCol + 1) % 4;
            UpdateUV(_currentCol);
        }
    }

    void UpdateUV(int col)
    {
        if (_rawImage == null) return;
        
        // In Unity UI, UV (0,0) is bottom-left. 
        // Col: 0 to 3 maps to X: 0 to 0.75
        // Row: 0 to 3 maps to Y: 0 to 0.75
        float x = col * 0.25f;
        float y = animRow * 0.25f;
        _rawImage.uvRect = new Rect(x, y, 0.25f, 0.25f);
    }

    public void SetHovered(bool hovered)
    {
        _isHovered = hovered;
        if (!hovered)
        {
            _currentCol = 0;
            UpdateUV(0);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHovered(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHovered(false);
    }
}
