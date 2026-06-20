using System;
using Steamworks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-10000)]
public sealed class SteamManager : MonoBehaviour
{
    public static SteamManager Instance { get; private set; }

    public static bool IsReady => Instance != null && Instance._initialized;
    public static bool OverlayEnabled => IsReady && SteamUtils.IsOverlayEnabled();
    public static AppId_t AppId => IsReady ? SteamUtils.GetAppID() : AppId_t.Invalid;

    [Header("Development")]
    [SerializeField] bool openOverlayWithHotkey = true;
    [SerializeField] Key overlayHotkey = Key.F10;
    [SerializeField] string overlayDialog = "Friends";

    bool _initialized;
    bool _isQuitting;

    Callback<GameOverlayActivated_t> _overlayActivated;

    public event Action<bool> OnOverlayActivationChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null)
            return;

        var go = new GameObject("SteamManager");
        go.AddComponent<SteamManager>();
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

        InitializeSteam();
    }

    void Update()
    {
        if (!_initialized)
            return;

        try
        {
            SteamAPI.RunCallbacks();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SteamManager] Steam callback pump failed: {ex.Message}", this);
        }

        if (openOverlayWithHotkey && WasOverlayHotkeyPressed())
            OpenOverlay(overlayDialog);
    }

    void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            _overlayActivated?.Dispose();
            _overlayActivated = null;

            if (_initialized)
            {
                SteamAPI.Shutdown();
                _initialized = false;
            }

            Instance = null;
        }
    }

    void InitializeSteam()
    {
        if (_initialized || _isQuitting)
            return;

#if !UNITY_EDITOR
        if (SteamAPI.RestartAppIfNecessary((AppId_t)480))
        {
            Application.Quit();
            return;
        }
#endif

        try
        {
            _initialized = SteamAPI.Init();
        }
        catch (DllNotFoundException ex)
        {
            Debug.LogWarning($"[SteamManager] Steam native library not found: {ex.Message}", this);
            _initialized = false;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SteamManager] SteamAPI.Init failed: {ex.Message}", this);
            _initialized = false;
        }

        if (!_initialized)
        {
            Debug.LogWarning("[SteamManager] Steam API unavailable. Steam-dependent systems will stay offline.", this);
            return;
        }

        _overlayActivated = Callback<GameOverlayActivated_t>.Create(HandleOverlayActivated);

        Debug.Log($"[SteamManager] Initialized Steam AppID {SteamUtils.GetAppID()} for {SteamFriends.GetPersonaName()}. Overlay enabled: {SteamUtils.IsOverlayEnabled()}", this);
    }

    public bool OpenOverlay(string dialog = "Friends")
    {
        if (!_initialized)
        {
            Debug.LogWarning("[SteamManager] Cannot open Steam overlay before Steam initializes.", this);
            return false;
        }

        if (!SteamUtils.IsOverlayEnabled())
        {
            Debug.LogWarning("[SteamManager] Steam overlay is not enabled for this process.", this);
            return false;
        }

        SteamFriends.ActivateGameOverlay(string.IsNullOrWhiteSpace(dialog) ? "Friends" : dialog);
        return true;
    }

    bool WasOverlayHotkeyPressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        KeyControl key = keyboard[overlayHotkey];
        return key != null && key.wasPressedThisFrame;
    }

    void HandleOverlayActivated(GameOverlayActivated_t callback)
    {
        bool active = callback.m_bActive != 0;
        OnOverlayActivationChanged?.Invoke(active);
        Debug.Log($"[SteamManager] Steam overlay {(active ? "opened" : "closed")}.", this);
    }
}
