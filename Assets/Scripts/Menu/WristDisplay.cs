using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public sealed class WristDisplay : MonoBehaviour
{
    [Header("Mission")]
    [SerializeField] TextMeshProUGUI missionTimerText;
    [SerializeField] TextMeshProUGUI objectiveText;

    [Header("Navigation")]
    [SerializeField] MinimapController minimapController;

    [Header("Commander Resources")]
    [SerializeField] TextMeshProUGUI healthText;
    [SerializeField] TextMeshProUGUI o2Text;
    [SerializeField] TextMeshProUGUI scrapText;
    [SerializeField] TextMeshProUGUI ammoText;
    [SerializeField] Image healthBarFill;
    [SerializeField] Image o2BarFill;

    [Header("Crew Health")]
    [SerializeField] TextMeshProUGUI scoutHealthText;
    [SerializeField] Image scoutHealthBarFill;
    [SerializeField] TextMeshProUGUI engineerHealthText;
    [SerializeField] Image engineerHealthBarFill;
    [SerializeField] TextMeshProUGUI tankHealthText;
    [SerializeField] Image tankHealthBarFill;

    [Header("Presentation Options")]
    [SerializeField] Transform leftHandAnchor;
    [SerializeField] bool isDesktopHud;

    [Header("Critical Resource Feedback")]
    [SerializeField, Range(0.01f, 1f)] float criticalO2Ratio = 0.25f;
    [SerializeField, Range(0f, 1f)] float hapticAmplitude = 0.42f;
    [SerializeField] float hapticDuration = 0.12f;
    [SerializeField] float hapticPulseInterval = 2.0f;

    readonly List<CrewToken> crewTokens = new List<CrewToken>(3);
    readonly List<InputDevice> hapticDevices = new List<InputDevice>(4);

    CrewToken scoutToken;
    CrewToken engineerToken;
    CrewToken tankToken;

    bool boundSurvival;
    bool boundGameManager;
    bool boundMission;
    bool boundWeapon;
    float fallbackMissionElapsed;
    float crewRefreshTimer;
    float hapticTimer;

    void Start()
    {
        if (minimapController == null)
            minimapController = GetComponentInChildren<MinimapController>(true);

        AttachToHandIfNeeded();
        CacheCrewTokens();
        EnsureRuntimeBindings();
        RefreshMissionTimer(0f);
        RefreshCrewVitals();
    }

    void Update()
    {
        EnsureRuntimeBindings();

        if (!boundGameManager)
        {
            fallbackMissionElapsed += Time.deltaTime;
            RefreshMissionTimer(fallbackMissionElapsed);
        }

        crewRefreshTimer += Time.deltaTime;
        if (crewRefreshTimer >= 0.5f)
        {
            crewRefreshTimer = 0f;
            if (crewTokens.Count == 0)
                CacheCrewTokens();
            else
                RefreshCrewVitals();
        }

        UpdateCriticalResourceFeedback();
    }

    void OnDestroy()
    {
        if (boundSurvival && SurvivalSystem.Instance != null)
            SurvivalSystem.Instance.OnVitalsChanged -= UpdateVitals;

        if (boundGameManager)
        {
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.OnScrapChanged -= UpdateScrap;
                GameSceneManager.Instance.OnMissionTimeUpdate -= RefreshMissionTimer;
            }
            else if (SurfaceWorldManager.Instance != null)
            {
                SurfaceWorldManager.Instance.OnScrapChanged -= UpdateScrap;
                SurfaceWorldManager.Instance.OnMissionTimeUpdate -= RefreshMissionTimer;
            }
        }

        if (boundMission && MissionManager.Instance != null)
            MissionManager.Instance.OnObjectiveProgress -= UpdateObjective;

        if (boundWeapon && WeaponController.Instance != null)
            WeaponController.Instance.OnAmmoChanged -= UpdateAmmo;

        UnsubscribeCrewTokens();
    }

    void EnsureRuntimeBindings()
    {
        if (!boundSurvival && SurvivalSystem.Instance != null)
        {
            boundSurvival = true;
            SurvivalSystem.Instance.OnVitalsChanged += UpdateVitals;
            UpdateVitals(SurvivalSystem.Instance.CurrentHealth, SurvivalSystem.Instance.CurrentOxygen);
        }

        if (!boundGameManager)
        {
            if (GameSceneManager.Instance != null)
            {
                boundGameManager = true;
                GameSceneManager.Instance.OnScrapChanged += UpdateScrap;
                GameSceneManager.Instance.OnMissionTimeUpdate += RefreshMissionTimer;
                UpdateScrap(GameSceneManager.Instance.ScrapCount);
                RefreshMissionTimer(GameSceneManager.Instance.MissionElapsed);
            }
            else if (SurfaceWorldManager.Instance != null)
            {
                boundGameManager = true;
                SurfaceWorldManager.Instance.OnScrapChanged += UpdateScrap;
                SurfaceWorldManager.Instance.OnMissionTimeUpdate += RefreshMissionTimer;
                UpdateScrap(SurfaceWorldManager.Instance.ScrapCount);
                RefreshMissionTimer(SurfaceWorldManager.Instance.MissionElapsed);
            }
        }

        if (!boundMission && objectiveText != null && MissionManager.Instance != null)
        {
            boundMission = true;
            MissionManager.Instance.OnObjectiveProgress += UpdateObjective;
            UpdateObjective(MissionManager.Instance.CurrentMission);
        }

        if (!boundWeapon && WeaponController.Instance != null)
        {
            boundWeapon = true;
            WeaponController.Instance.OnAmmoChanged += UpdateAmmo;
            UpdateAmmo(WeaponController.Instance.CurrentAmmo, WeaponController.Instance.MaxAmmo);
        }
    }

    void UpdateObjective(MissionManager.MissionData m)
    {
        if (objectiveText == null) return;
        objectiveText.text = m.objectiveComplete
            ? "OBJECTIVE: COMPLETE"
            : $"OBJ: {m.objectiveDescription}";
    }

    void AttachToHandIfNeeded()
    {
        if (isDesktopHud || leftHandAnchor == null)
            return;

        transform.SetParent(leftHandAnchor, false);
        transform.localPosition = new Vector3(0.035f, 0.018f, 0.075f);
        transform.localRotation = Quaternion.Euler(58f, 90f, 0f);
    }

    void CacheCrewTokens()
    {
        UnsubscribeCrewTokens();

        scoutToken = null;
        engineerToken = null;
        tankToken = null;

        var tokens = Object.FindObjectsByType<CrewToken>(FindObjectsSortMode.None);
        foreach (var token in tokens)
        {
            if (token == null) continue;

            crewTokens.Add(token);
            token.OnHealthChanged += HandleCrewHealthChanged;

            switch (token.Type)
            {
                case CrewToken.UnitType.Scout:
                    scoutToken = token;
                    break;
                case CrewToken.UnitType.Engineer:
                    engineerToken = token;
                    break;
                case CrewToken.UnitType.Tank:
                    tankToken = token;
                    break;
            }
        }

        RefreshCrewVitals();
    }

    void UnsubscribeCrewTokens()
    {
        foreach (var token in crewTokens)
        {
            if (token != null)
                token.OnHealthChanged -= HandleCrewHealthChanged;
        }
        crewTokens.Clear();
    }

    void HandleCrewHealthChanged(float currentHealth, float maxHealth)
    {
        RefreshCrewVitals();
    }

    void RefreshMissionTimer(float elapsedSeconds)
    {
        if (missionTimerText == null)
            return;

        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(elapsedSeconds));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        missionTimerText.text = $"MISSION {minutes:00}:{seconds:00}";
    }

    void RefreshCrewVitals()
    {
        RefreshCrewRow(scoutToken, scoutHealthText, scoutHealthBarFill, "SCOUT");
        RefreshCrewRow(engineerToken, engineerHealthText, engineerHealthBarFill, "ENGINEER");
        RefreshCrewRow(tankToken, tankHealthText, tankHealthBarFill, "TANK");
    }

    static void RefreshCrewRow(CrewToken token, TextMeshProUGUI label, Image bar, string fallbackName)
    {
        float health01 = token != null ? token.Health01 : 0f;
        int pct = Mathf.RoundToInt(health01 * 100f);

        if (label != null)
            label.text = token != null ? $"{fallbackName}: {pct}%" : $"{fallbackName}: --";

        if (bar != null)
            bar.fillAmount = health01;
    }

    void UpdateVitals(float health, float o2)
    {
        float healthRatio = 1f;
        float o2Ratio = 1f;

        if (SurvivalSystem.Instance != null)
        {
            healthRatio = SurvivalSystem.Instance.MaxHealth <= 0f
                ? 0f
                : Mathf.Clamp01(health / SurvivalSystem.Instance.MaxHealth);
            o2Ratio = SurvivalSystem.Instance.MaxOxygen <= 0f
                ? 0f
                : Mathf.Clamp01(o2 / SurvivalSystem.Instance.MaxOxygen);
        }

        if (healthText != null)
            healthText.text = $"HP: {Mathf.RoundToInt(healthRatio * 100f)}%";
        if (o2Text != null)
            o2Text.text = $"O2: {Mathf.RoundToInt(o2Ratio * 100f)}%";

        if (healthBarFill != null)
            healthBarFill.fillAmount = healthRatio;
        if (o2BarFill != null)
            o2BarFill.fillAmount = o2Ratio;
    }

    void UpdateScrap(int scrap)
    {
        if (scrapText != null)
            scrapText.text = $"SCRAP: {scrap}";
    }

    void UpdateAmmo(int current, int max)
    {
        if (ammoText != null)
            ammoText.text = $"AMMO: {current:00}/{max:00}";
    }

    void UpdateCriticalResourceFeedback()
    {
        if (isDesktopHud || SurvivalSystem.Instance == null)
            return;

        float maxO2 = SurvivalSystem.Instance.MaxOxygen;
        if (maxO2 <= 0f)
            return;

        float o2Ratio = Mathf.Clamp01(SurvivalSystem.Instance.CurrentOxygen / maxO2);
        if (o2Ratio > criticalO2Ratio)
        {
            hapticTimer = 0f;
            return;
        }

        hapticTimer -= Time.deltaTime;
        if (hapticTimer > 0f)
            return;

        float urgency = criticalO2Ratio <= 0f ? 1f : 1f - Mathf.Clamp01(o2Ratio / criticalO2Ratio);
        hapticTimer = Mathf.Lerp(hapticPulseInterval, hapticPulseInterval * 0.45f, urgency);
        PulseHaptics();
    }

    void PulseHaptics()
    {
        hapticDevices.Clear();
        InputDevices.GetDevicesWithCharacteristics(
            InputDeviceCharacteristics.Controller | InputDeviceCharacteristics.HeldInHand,
            hapticDevices);

        foreach (var device in hapticDevices)
        {
            if (!device.isValid)
                continue;

            if (device.TryGetHapticCapabilities(out HapticCapabilities capabilities) &&
                capabilities.supportsImpulse)
            {
                device.SendHapticImpulse(0u, hapticAmplitude, hapticDuration);
            }
        }
    }
}
