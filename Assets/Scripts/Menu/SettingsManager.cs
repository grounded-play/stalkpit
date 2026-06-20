using TMPro;
using UnityEngine;

/// <summary>
/// Manages game settings with PlayerPrefs persistence.
/// Attach to the MenuManager. MenuSceneBuilder wires the value text references.
/// </summary>
public sealed class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    // ── Quality ───────────────────────────────────────────────────────────────
    static readonly string[] QualityLabels = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
    [SerializeField] TextMeshProUGUI qualityValueText;
    int qualityIndex;

    // ── Volume ────────────────────────────────────────────────────────────────
    static readonly int[] VolumePcts = { 0, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };
    [SerializeField] TextMeshProUGUI musicVolumeValueText;
    [SerializeField] TextMeshProUGUI sfxVolumeValueText;
    [SerializeField] TextMeshProUGUI volumeValueText; // Legacy single-row scenes.
    int musicVolumeIndex;
    int sfxVolumeIndex;

    // ── Sensitivity ───────────────────────────────────────────────────────────
    static readonly float[] SensValues = { 0.5f, 0.75f, 1.0f, 1.5f, 2.0f, 2.5f, 3.0f };
    static readonly string[] SensLabels = { "0.5", "0.75", "1.0", "1.5", "2.0", "2.5", "3.0" };
    [SerializeField] TextMeshProUGUI sensValueText;
    int sensIndex;

    // ── Fullscreen ────────────────────────────────────────────────────────────
    [SerializeField] TextMeshProUGUI fullscreenValueText;
    bool fullscreen;

    // PlayerPrefs keys
    const string KeyQuality     = "cfg_quality";
    const string KeyVolume      = "cfg_volume";
    const string KeyMusicVolume = "cfg_music_volume";
    const string KeySfxVolume   = "cfg_sfx_volume";
    const string KeySens        = "cfg_sens";
    const string KeyFullscreen  = "cfg_fullscreen";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void Start()
    {
        LoadSettings();
        ApplyAll();
        RefreshUI();
    }

    // ── Public cycling methods (called by Button onClick) ────────────────────

    public void CycleQualityUp()
    {
        qualityIndex = (qualityIndex + 1) % QualityLabels.Length;
        ApplyQuality();
        RefreshUI();
    }

    public void CycleQualityDown()
    {
        qualityIndex = (qualityIndex - 1 + QualityLabels.Length) % QualityLabels.Length;
        ApplyQuality();
        RefreshUI();
    }

    public void CycleMusicVolumeUp()
    {
        musicVolumeIndex = Mathf.Min(musicVolumeIndex + 1, VolumePcts.Length - 1);
        ApplyMusicVolume();
        RefreshUI();
    }

    public void CycleMusicVolumeDown()
    {
        musicVolumeIndex = Mathf.Max(musicVolumeIndex - 1, 0);
        ApplyMusicVolume();
        RefreshUI();
    }

    public void CycleSFXVolumeUp()
    {
        sfxVolumeIndex = Mathf.Min(sfxVolumeIndex + 1, VolumePcts.Length - 1);
        ApplySFXVolume();
        RefreshUI();
    }

    public void CycleSFXVolumeDown()
    {
        sfxVolumeIndex = Mathf.Max(sfxVolumeIndex - 1, 0);
        ApplySFXVolume();
        RefreshUI();
    }

    public void CycleVolumeUp()
    {
        musicVolumeIndex = Mathf.Min(musicVolumeIndex + 1, VolumePcts.Length - 1);
        sfxVolumeIndex = Mathf.Min(sfxVolumeIndex + 1, VolumePcts.Length - 1);
        ApplyVolume();
        RefreshUI();
    }

    public void CycleVolumeDown()
    {
        musicVolumeIndex = Mathf.Max(musicVolumeIndex - 1, 0);
        sfxVolumeIndex = Mathf.Max(sfxVolumeIndex - 1, 0);
        ApplyVolume();
        RefreshUI();
    }

    public void CycleSensUp()
    {
        sensIndex = Mathf.Min(sensIndex + 1, SensValues.Length - 1);
        ApplySensitivity();
        RefreshUI();
    }

    public void CycleSensDown()
    {
        sensIndex = Mathf.Max(sensIndex - 1, 0);
        ApplySensitivity();
        RefreshUI();
    }

    public void ToggleFullscreen()
    {
        fullscreen = !fullscreen;
        ApplyFullscreen();
        RefreshUI();
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetInt(KeyQuality,     qualityIndex);
        PlayerPrefs.SetInt(KeyMusicVolume, musicVolumeIndex);
        PlayerPrefs.SetInt(KeySfxVolume,   sfxVolumeIndex);
        PlayerPrefs.SetInt(KeyVolume,      Mathf.RoundToInt((musicVolumeIndex + sfxVolumeIndex) * 0.5f));
        PlayerPrefs.SetInt(KeySens,        sensIndex);
        PlayerPrefs.SetInt(KeyFullscreen,  fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
    }

    // ── Internal ─────────────────────────────────────────────────────────────

    void LoadSettings()
    {
        int legacyVolume = PlayerPrefs.GetInt(KeyVolume, 8);
        qualityIndex      = PlayerPrefs.GetInt(KeyQuality,     2); // default HIGH
        musicVolumeIndex  = PlayerPrefs.GetInt(KeyMusicVolume, legacyVolume);
        sfxVolumeIndex    = PlayerPrefs.GetInt(KeySfxVolume,   legacyVolume);
        sensIndex         = PlayerPrefs.GetInt(KeySens,        3); // default 1.5
        int fs            = PlayerPrefs.GetInt(KeyFullscreen,  1);
        fullscreen        = fs != 0;
    }

    void ApplyAll()
    {
        ApplyQuality();
        ApplyVolume();
        ApplyFullscreen();
        ApplySensitivity();
    }

    void ApplyQuality()
    {
        int level = Mathf.Clamp(qualityIndex, 0, QualitySettings.count - 1);
        QualitySettings.SetQualityLevel(level, true);
    }

    void ApplyVolume()
    {
        ApplyMusicVolume();
        ApplySFXVolume();
    }

    void ApplyMusicVolume()
    {
        float pct = VolumePcts[Mathf.Clamp(musicVolumeIndex, 0, VolumePcts.Length - 1)] / 100f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(pct);
    }

    void ApplySFXVolume()
    {
        float pct = VolumePcts[Mathf.Clamp(sfxVolumeIndex, 0, VolumePcts.Length - 1)] / 100f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetSFXVolume(pct);
    }

    void ApplySensitivity()
    {
        float sens = SensValues[Mathf.Clamp(sensIndex, 0, SensValues.Length - 1)];
        var look = FindFirstObjectByType<MenuDesktopMouseLook>();
        if (look != null) look.Sensitivity = sens;
    }

    void ApplyFullscreen()
    {
        Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    void RefreshUI()
    {
        if (qualityValueText)     qualityValueText.text     = QualityLabels[qualityIndex];
        if (musicVolumeValueText) musicVolumeValueText.text = VolumePcts[musicVolumeIndex] + "%";
        if (sfxVolumeValueText)   sfxVolumeValueText.text   = VolumePcts[sfxVolumeIndex] + "%";
        if (volumeValueText)      volumeValueText.text      = $"M {VolumePcts[musicVolumeIndex]}% / S {VolumePcts[sfxVolumeIndex]}%";
        if (sensValueText)        sensValueText.text        = SensLabels[sensIndex];
        if (fullscreenValueText)  fullscreenValueText.text  = fullscreen ? "ON" : "OFF";
    }
}
