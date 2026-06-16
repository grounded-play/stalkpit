using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class WristDisplay : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] TextMeshProUGUI healthText;
    [SerializeField] TextMeshProUGUI o2Text;
    [SerializeField] TextMeshProUGUI scrapText;
    [SerializeField] Image healthBarFill;
    [SerializeField] Image o2BarFill;

    [Header("Presentation Options")]
    [SerializeField] Transform leftHandAnchor;
    [SerializeField] bool isDesktopHud;

    void Start()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnVitalsChanged += UpdateVitals;
            UpdateVitals(SurvivalSystem.Instance.CurrentHealth, SurvivalSystem.Instance.CurrentOxygen);
        }

        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnScrapChanged += UpdateScrap;
            UpdateScrap(GameSceneManager.Instance.ScrapCount);
        }

        // Auto-attach to hand if left hand anchor is set
        if (!isDesktopHud && leftHandAnchor != null)
        {
            transform.SetParent(leftHandAnchor, false);
            transform.localPosition = new Vector3(0.05f, 0.05f, 0.1f);
            transform.localRotation = Quaternion.Euler(45f, 90f, 0f);
        }
    }

    void OnDestroy()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnVitalsChanged -= UpdateVitals;
        }
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.OnScrapChanged -= UpdateScrap;
        }
    }

    void UpdateVitals(float health, float o2)
    {
        if (healthText != null)
            healthText.text = $"HP: {Mathf.CeilToInt(health)}%";
        if (o2Text != null)
            o2Text.text = $"O2: {Mathf.CeilToInt(o2)}%";

        if (healthBarFill != null && SurvivalSystem.Instance != null)
            healthBarFill.fillAmount = health / SurvivalSystem.Instance.MaxHealth;
        if (o2BarFill != null && SurvivalSystem.Instance != null)
            o2BarFill.fillAmount = o2 / SurvivalSystem.Instance.MaxOxygen;
    }

    void UpdateScrap(int scrap)
    {
        if (scrapText != null)
            scrapText.text = $"SCRAP: {scrap}";
    }
}
