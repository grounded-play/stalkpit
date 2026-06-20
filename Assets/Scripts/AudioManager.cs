using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("UI Audio Clips")]
    public AudioClip uiHoverClip;
    public AudioClip uiClickClip;
    public AudioClip uiErrorClip;
    public AudioClip uiTypingClip;
    public AudioClip uiBootClip;

    [Header("Audio Sources")]
    [SerializeField] AudioSource sfx2DSource;
    [SerializeField] AudioSource musicSource;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] float musicVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] float sfxVolume = 0.8f;

    [Header("Menu / Default Music")]
    [SerializeField] AudioClip menuThemeClip;
    [SerializeField, Range(0f, 1f)] float menuThemeVolume = 0.62f;
    [SerializeField] bool playMenuThemeOnMenuScene = true;
    [SerializeField] string menuSceneName = "MainMenu";

    [Header("Combat Music")]
    [SerializeField] AudioClip combatIntensityClip;
    [SerializeField, Range(0f, 1f)] float combatThemeVolume = 0.72f;
    [SerializeField] float combatCrossfadeDuration = 1.25f;

    [Header("Enemy Audio")]
    [SerializeField] AudioClip enemyDeathClip;

    Coroutine musicFadeRoutine;
    bool combatIntensityActive;

    void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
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

        EnsureAudioSources();
    }

    void Start()
    {
        if (playMenuThemeOnMenuScene && SceneManager.GetActiveScene().name == menuSceneName)
            PlayMenuTheme(2f);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void EnsureAudioSources()
    {
        if (sfx2DSource == null)
        {
            sfx2DSource = gameObject.AddComponent<AudioSource>();
            sfx2DSource.playOnAwake = false;
            sfx2DSource.spatialBlend = 0f;
        }

        sfx2DSource.volume = 1f;

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.loop = true;
            musicSource.volume = 0f;
        }
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!playMenuThemeOnMenuScene)
            return;

        if (scene.name == menuSceneName)
        {
            combatIntensityActive = false;
            PlayMenuTheme(2f);
        }
        else if (!combatIntensityActive)
        {
            StopMenuTheme(0.75f);
        }
    }

    public void Play2D(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfx2DSource == null) return;
        sfx2DSource.PlayOneShot(clip, Mathf.Clamp01(volume) * sfxVolume);
    }

    public void Play3D(AudioClip clip, Vector3 position, float volume = 1f, float minDistance = 1f, float maxDistance = 20f)
    {
        if (clip == null) return;

        var tempGo = new GameObject("TempAudioEmitter");
        tempGo.transform.position = position;

        var source = tempGo.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = Mathf.Clamp01(volume) * sfxVolume;
        source.spatialBlend = 1f;
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.loop = false;
        source.playOnAwake = false;

        source.Play();
        Destroy(tempGo, clip.length + 0.1f);
    }

    public void SetMasterVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        AudioListener.volume = 1f;
        SetMusicVolume(clamped);
        SetSFXVolume(clamped);
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicSource != null && musicFadeRoutine == null && musicSource.isPlaying)
            musicSource.volume = GetMusicVolume(CurrentBaseMusicVolume());
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
    }

    public void PlayMenuTheme(float fadeDuration = 2f)
    {
        if (menuThemeClip == null)
            return;

        combatIntensityActive = false;
        CrossfadeToMusic(menuThemeClip, menuThemeVolume, fadeDuration);
    }

    public void StopMenuTheme(float fadeDuration = 1f)
    {
        if (musicSource == null || (!musicSource.isPlaying && musicSource.volume <= 0f))
            return;

        StartMusicFade(0f, fadeDuration, false, true);
    }

    public void SetCombatIntensity(bool active)
    {
        if (combatIntensityActive == active && musicSource != null && musicSource.isPlaying)
            return;

        combatIntensityActive = active;
        AudioClip targetClip = active && combatIntensityClip != null ? combatIntensityClip : menuThemeClip;
        if (targetClip == null)
            return;

        CrossfadeToMusic(targetClip, active ? combatThemeVolume : menuThemeVolume, combatCrossfadeDuration);
    }

    public void PlayEnemyDeath(Vector3 position)
    {
        Play3D(enemyDeathClip, position, 0.8f, 1f, 16f);
    }

    public void PlayUIHover() => Play2D(uiHoverClip, 0.35f);
    public void PlayUIClick() => Play2D(uiClickClip, 0.5f);
    public void PlayUIError() => Play2D(uiErrorClip, 0.5f);
    public void PlayUITyping() => Play2D(uiTypingClip, 0.25f);
    public void PlayUIBoot() => Play2D(uiBootClip, 0.6f);

    void StartMusicFade(float targetBaseVolume, float duration, bool startPlayback, bool stopWhenDone)
    {
        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine = StartCoroutine(FadeMusic(targetBaseVolume, duration, startPlayback, stopWhenDone));
    }

    void CrossfadeToMusic(AudioClip targetClip, float targetBaseVolume, float duration)
    {
        if (targetClip == null)
            return;

        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine = StartCoroutine(SwitchMusicClip(targetClip, targetBaseVolume, duration));
    }

    IEnumerator SwitchMusicClip(AudioClip targetClip, float targetBaseVolume, float duration)
    {
        EnsureAudioSources();

        if (musicSource.clip == targetClip)
        {
            if (!musicSource.isPlaying)
                musicSource.Play();

            yield return FadeMusicSource(GetMusicVolume(targetBaseVolume), duration);
            musicFadeRoutine = null;
            yield break;
        }

        float halfDuration = Mathf.Max(0f, duration * 0.5f);
        if (musicSource.isPlaying && musicSource.volume > 0.001f && halfDuration > 0f)
            yield return FadeMusicSource(0f, halfDuration);

        musicSource.clip = targetClip;
        musicSource.loop = true;
        musicSource.volume = 0f;
        musicSource.Play();

        yield return FadeMusicSource(GetMusicVolume(targetBaseVolume), halfDuration > 0f ? halfDuration : duration);
        musicFadeRoutine = null;
    }

    IEnumerator FadeMusic(float targetBaseVolume, float duration, bool startPlayback, bool stopWhenDone)
    {
        EnsureAudioSources();

        if (startPlayback && !musicSource.isPlaying)
            musicSource.Play();

        yield return FadeMusicSource(GetMusicVolume(targetBaseVolume), duration);

        if (stopWhenDone)
            musicSource.Stop();

        musicFadeRoutine = null;
    }

    IEnumerator FadeMusicSource(float targetVolume, float duration)
    {
        float startVolume = musicSource.volume;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            musicSource.volume = targetVolume;
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            musicSource.volume = Mathf.Lerp(startVolume, targetVolume, t);
            yield return null;
        }

        musicSource.volume = targetVolume;
    }

    float CurrentBaseMusicVolume()
    {
        if (musicSource != null && musicSource.clip == combatIntensityClip)
            return combatThemeVolume;

        return menuThemeVolume;
    }

    float GetMusicVolume(float baseVolume)
    {
        return Mathf.Clamp01(baseVolume) * musicVolume;
    }
}
