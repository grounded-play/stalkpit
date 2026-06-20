using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class MenuButtonAnimator : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler,  IPointerUpHandler
{
    static readonly Color NormalBg     = new Color(0.00f, 0.00f, 0.00f, 0.92f);
    static readonly Color HoverBg      = new Color(0.00f, 1.00f, 0.53f, 0.20f);
    static readonly Color PressBg      = new Color(0.00f, 1.00f, 0.53f, 0.35f);
    static readonly Color NormalBorder = new Color(0.00f, 1.00f, 0.53f, 0.35f);
    static readonly Color HoverBorder  = new Color(0.00f, 1.00f, 0.53f, 1.00f);
    static readonly Color NormalText   = new Color(0.55f, 0.90f, 0.60f, 1.00f);
    static readonly Color HoverText    = new Color(1.00f, 1.00f, 1.00f, 1.00f);

    [SerializeField] Image            bgImage;
    [SerializeField] Image            borderImage;
    [SerializeField] Image            glowImage;
    [SerializeField] TextMeshProUGUI  label;
    [SerializeField] float            animSpeed = 12f;

    Vector3 targetScale  = Vector3.one;
    Color   targetBg, targetBorder, targetText;

    void Awake()
    {
        targetBg     = NormalBg;
        targetBorder = NormalBorder;
        targetText   = NormalText;
        if (bgImage)     bgImage.color     = NormalBg;
        if (borderImage) borderImage.color = NormalBorder;
        if (label)       label.color       = NormalText;
        if (glowImage)   glowImage.enabled = false;

        var btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(() => {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
            });
        }
    }

    void Update()
    {
        float t = Time.deltaTime * animSpeed;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, t);
        if (bgImage)     bgImage.color     = Color.Lerp(bgImage.color,     targetBg,     t);
        if (borderImage) borderImage.color = Color.Lerp(borderImage.color, targetBorder, t);
        if (label)       label.color       = Color.Lerp(label.color,       targetText,   t);
    }

    public void OnPointerEnter(PointerEventData _)
    {
        targetScale  = Vector3.one * 1.04f;
        targetBg     = HoverBg;
        targetBorder = HoverBorder;
        targetText   = HoverText;
        if (glowImage) glowImage.enabled = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIHover();
    }

    public void OnPointerExit(PointerEventData _)
    {
        targetScale  = Vector3.one;
        targetBg     = NormalBg;
        targetBorder = NormalBorder;
        targetText   = NormalText;
        if (glowImage) glowImage.enabled = false;
    }

    public void OnPointerDown(PointerEventData _) => targetScale = Vector3.one * 0.97f;
    public void OnPointerUp(PointerEventData _)   => targetScale = Vector3.one * 1.04f;
}
