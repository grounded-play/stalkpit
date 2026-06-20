using System;
using System.Collections;
using System.Collections.Generic;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-9900)]
public sealed class AchievementManager : MonoBehaviour
{
    public static AchievementManager Instance { get; private set; }

    const string PrefPrefix = "stalkpit.achievement.";

    static readonly AchievementDefinition[] Definitions =
    {
        new AchievementDefinition("FIRST_EXTRACT", "First Extraction"),
        new AchievementDefinition("FULL_CREW_ALIVE", "No One Left Behind"),
        new AchievementDefinition("SCOUT_PATHFINDER", "Scout Pathfinder"),
        new AchievementDefinition("ENGINEER_FIXER", "Engineer Fixer"),
        new AchievementDefinition("TANK_GUARDIAN", "Tank Guardian"),
        new AchievementDefinition("SCRAP_HOARDER", "Scrap Hoarder"),
        new AchievementDefinition("O2_SURVIVOR", "Borrowed Breath"),
        new AchievementDefinition("LOW_O2_EXTRACT", "Last Breath Exit"),
        new AchievementDefinition("NO_DAMAGE_RUN", "Untouched"),
        new AchievementDefinition("SPEED_RUN", "Fast Command"),
        new AchievementDefinition("FIRST_STORE_PURCHASE", "Company Credit"),
        new AchievementDefinition("TOKEN_TRIO_MOVED", "Crew in Motion"),
    };

    readonly Dictionary<string, AchievementDefinition> _definitionsById = new Dictionary<string, AchievementDefinition>(StringComparer.OrdinalIgnoreCase);
    readonly Queue<AchievementDefinition> _toastQueue = new Queue<AchievementDefinition>();

    Canvas _toastCanvas;
    RectTransform _toastRoot;
    TMP_Text _toastTitle;
    TMP_Text _toastBody;
    TMP_FontAsset _toastFont;
    Coroutine _toastRoutine;

    Callback<UserStatsStored_t> _statsStored;

    bool _steamStatsReady;

    public event Action<string> OnAchievementUnlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null)
            return;

        var go = new GameObject("AchievementManager");
        go.AddComponent<AchievementManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < Definitions.Length; i++)
            _definitionsById[Definitions[i].Id] = Definitions[i];
    }

    void Start()
    {
        TryRequestSteamStats();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            _statsStored?.Dispose();
            _statsStored = null;
            Instance = null;
        }
    }

    public static bool UnlockAchievement(string id)
    {
        if (Instance == null)
            Bootstrap();

        return Instance != null && Instance.Unlock(id);
    }

    public bool Unlock(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        if (!_definitionsById.TryGetValue(id, out AchievementDefinition achievement))
        {
            Debug.LogWarning($"[AchievementManager] Unknown achievement id '{id}'.", this);
            return false;
        }

        string prefKey = PrefPrefix + achievement.Id;
        if (PlayerPrefs.GetInt(prefKey, 0) == 1)
            return false;

        bool steamUnlocked = TryUnlockSteamAchievement(achievement.Id);

        PlayerPrefs.SetInt(prefKey, 1);
        PlayerPrefs.Save();

        OnAchievementUnlocked?.Invoke(achievement.Id);
        QueueToast(achievement);

        Debug.Log($"[AchievementManager] Unlocked {achievement.Id} ({achievement.DisplayName}). Steam updated: {steamUnlocked}", this);
        return true;
    }

    public bool IsUnlocked(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        return PlayerPrefs.GetInt(PrefPrefix + id, 0) == 1;
    }

    public IReadOnlyList<string> GetAchievementIds()
    {
        string[] ids = new string[Definitions.Length];
        for (int i = 0; i < Definitions.Length; i++)
            ids[i] = Definitions[i].Id;

        return ids;
    }

    void TryRequestSteamStats()
    {
        if (!SteamManager.IsReady)
            return;

        _statsStored = Callback<UserStatsStored_t>.Create(HandleStatsStored);
        _steamStatsReady = true;
    }

    bool TryUnlockSteamAchievement(string id)
    {
        if (!SteamManager.IsReady || !_steamStatsReady)
            return false;

        bool alreadyUnlocked;
        if (SteamUserStats.GetAchievement(id, out alreadyUnlocked) && alreadyUnlocked)
            return true;

        bool set = SteamUserStats.SetAchievement(id);
        bool stored = set && SteamUserStats.StoreStats();
        return set && stored;
    }

    void HandleStatsStored(UserStatsStored_t callback)
    {
        if (callback.m_eResult != EResult.k_EResultOK)
            Debug.LogWarning($"[AchievementManager] Steam stats store returned {callback.m_eResult}.", this);
    }

    void QueueToast(AchievementDefinition achievement)
    {
        _toastQueue.Enqueue(achievement);
        if (_toastRoutine == null)
            _toastRoutine = StartCoroutine(ShowToasts());
    }

    IEnumerator ShowToasts()
    {
        EnsureToastUi();

        while (_toastQueue.Count > 0)
        {
            AchievementDefinition achievement = _toastQueue.Dequeue();
            _toastTitle.text = "ACHIEVEMENT UNLOCKED";
            _toastBody.text = achievement.DisplayName;

            yield return AnimateToast(true, 0.22f);
            yield return new WaitForSecondsRealtime(2.4f);
            yield return AnimateToast(false, 0.18f);
        }

        _toastRoutine = null;
    }

    IEnumerator AnimateToast(bool show, float duration)
    {
        Vector2 hidden = new Vector2(380f, -76f);
        Vector2 visible = new Vector2(-24f, -76f);
        Vector2 from = show ? hidden : visible;
        Vector2 to = show ? visible : hidden;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);
            _toastRoot.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
            yield return null;
        }

        _toastRoot.anchoredPosition = to;
    }

    void EnsureToastUi()
    {
        if (_toastCanvas != null)
            return;

        var canvasGo = new GameObject("AchievementToastCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(canvasGo);

        _toastCanvas = canvasGo.GetComponent<Canvas>();
        _toastCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _toastCanvas.sortingOrder = 5000;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var rootGo = new GameObject("Toast", typeof(RectTransform), typeof(Image));
        rootGo.transform.SetParent(canvasGo.transform, false);
        _toastRoot = rootGo.GetComponent<RectTransform>();
        _toastRoot.anchorMin = new Vector2(1f, 1f);
        _toastRoot.anchorMax = new Vector2(1f, 1f);
        _toastRoot.pivot = new Vector2(1f, 1f);
        _toastRoot.sizeDelta = new Vector2(356f, 96f);
        _toastRoot.anchoredPosition = new Vector2(380f, -76f);

        var bg = rootGo.GetComponent<Image>();
        bg.color = new Color(0.015f, 0.035f, 0.02f, 0.94f);

        var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        accentGo.transform.SetParent(rootGo.transform, false);
        var accentRect = accentGo.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(5f, 0f);
        var accent = accentGo.GetComponent<Image>();
        accent.color = new Color(0.18f, 1f, 0.45f, 1f);

        _toastTitle = CreateToastText("Title", rootGo.transform, new Vector2(24f, -18f), 18, new Color(0.3f, 1f, 0.55f, 1f));
        _toastBody = CreateToastText("Body", rootGo.transform, new Vector2(24f, -48f), 24, Color.white);
    }

    TMP_Text CreateToastText(string name, Transform parent, Vector2 anchoredPosition, int fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.SetActive(false);
        go.transform.SetParent(parent, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.offsetMin = new Vector2(24f, anchoredPosition.y - 28f);
        rect.offsetMax = new Vector2(-18f, anchoredPosition.y);

        var text = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = ResolveToastFont();
        if (font != null)
            text.font = font;

        text.fontSize = fontSize;
        text.color = color;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = TextAlignmentOptions.Left;
        go.SetActive(true);
        return text;
    }

    TMP_FontAsset ResolveToastFont()
    {
        if (_toastFont != null)
            return _toastFont;

        _toastFont = TMP_Settings.defaultFontAsset;
        if (_toastFont != null)
            return _toastFont;

        var loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < loadedFonts.Length; i++)
        {
            if (loadedFonts[i] != null && loadedFonts[i].name.Contains("Orbitron"))
            {
                _toastFont = loadedFonts[i];
                return _toastFont;
            }
        }

        return loadedFonts.Length > 0 ? loadedFonts[0] : null;
    }

    readonly struct AchievementDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;

        public AchievementDefinition(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }
    }
}
