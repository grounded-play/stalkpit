using UnityEngine;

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

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (sfx2DSource == null)
        {
            sfx2DSource = gameObject.AddComponent<AudioSource>();
            sfx2DSource.playOnAwake = false;
            sfx2DSource.spatialBlend = 0f; // Pure 2D
        }
    }

    public void Play2D(AudioClip clip, float volume = 1f)
    {
        if (clip == null || sfx2DSource == null) return;
        sfx2DSource.PlayOneShot(clip, volume);
    }

    public void Play3D(AudioClip clip, Vector3 position, float volume = 1f, float minDistance = 1f, float maxDistance = 20f)
    {
        if (clip == null) return;

        var tempGo = new GameObject("TempAudioEmitter");
        tempGo.transform.position = position;

        var source = tempGo.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f; // Full 3D Spatialized
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.loop = false;
        source.playOnAwake = false;

        source.Play();
        Destroy(tempGo, clip.length + 0.1f);
    }

    public void PlayUIHover() => Play2D(uiHoverClip, 0.35f);
    public void PlayUIClick() => Play2D(uiClickClip, 0.5f);
    public void PlayUIError() => Play2D(uiErrorClip, 0.5f);
    public void PlayUITyping() => Play2D(uiTypingClip, 0.25f);
    public void PlayUIBoot() => Play2D(uiBootClip, 0.6f);
}
