using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Controls a class selection card in the Main Menu briefing panel.
/// </summary>
public sealed class HeroSelectionCard : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Identity")]
    [SerializeField] CrewToken.UnitType unitType;

    [Header("Visuals")]
    [SerializeField] Image borderImage;
    [SerializeField] Image glowImage;
    [SerializeField] TextMeshProUGUI nameLabel;
    [SerializeField] AnimatedUICharacter animCharacter;

    [Header("Colors")]
    [SerializeField] Color selectedColor = new Color(0f, 1f, 0.53f, 1f); // NeonGreen
    [SerializeField] Color hoverColor = new Color(0f, 0.7f, 1f, 0.8f);    // Cyan
    [SerializeField] Color normalColor = new Color(0f, 1f, 0.53f, 0.2f);   // Semi-transparent dim green

    bool _isSelected;
    bool _isHovered;

    public CrewToken.UnitType ClassType => unitType;

    void Start()
    {
        UpdateVisuals();
    }

    public void Setup(CrewToken.UnitType type, Image border, Image glow, TextMeshProUGUI label, AnimatedUICharacter character)
    {
        unitType = type;
        borderImage = border;
        glowImage = glow;
        nameLabel = label;
        animCharacter = character;
        UpdateVisuals();
    }

    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (borderImage != null)
        {
            if (_isSelected)
                borderImage.color = selectedColor;
            else if (_isHovered)
                borderImage.color = hoverColor;
            else
                borderImage.color = normalColor;
        }

        if (glowImage != null)
        {
            glowImage.gameObject.SetActive(_isSelected || _isHovered);
            glowImage.color = _isSelected ? selectedColor : hoverColor;
        }

        if (nameLabel != null)
        {
            nameLabel.color = _isSelected ? selectedColor : (_isHovered ? hoverColor : new Color(0.7f, 0.8f, 0.75f));
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        var menuCtrl = Object.FindFirstObjectByType<MainMenuController>();
        if (menuCtrl != null)
        {
            menuCtrl.OnClassSelected((int)unitType);
        }
        else
        {
            var briefing = Object.FindFirstObjectByType<MissionBriefingUI>();
            if (briefing != null)
            {
                briefing.SelectClass(unitType);
            }
        }
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIClick();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        UpdateVisuals();
        if (animCharacter != null)
        {
            animCharacter.SetHovered(true);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIHover();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        UpdateVisuals();
        if (animCharacter != null)
        {
            animCharacter.SetHovered(false);
        }
    }
}
