using System;
using System.Collections;
using UnityEngine;

public sealed class SurvivalSystem : MonoBehaviour
{
    public static SurvivalSystem Instance { get; private set; }

    [Header("Health & O2 Vitals")]
    [SerializeField] float maxHealth = 100f;
    [SerializeField] float maxOxygen = 100f;
    [SerializeField] float o2DepletionRate = 1.2f; // units per second

    [Header("Low O2 Feedback")]
    [SerializeField] float lowO2Threshold = 30f;
    [SerializeField] AudioClip lowO2BreathingSfx;

    private float _currentHealth;
    private float _currentOxygen;
    private Coroutine _o2RefillRoutine;

    private AudioSource _audioSource;
    private float _sfxTimer;

    public float CurrentHealth => _currentHealth;
    public float CurrentOxygen => _currentOxygen;
    public float MaxHealth => maxHealth;
    public float MaxOxygen => maxOxygen;
    public bool IsO2Refilling => _o2RefillRoutine != null;

    public event Action OnDeath;
    public event Action<float, float> OnVitalsChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _currentHealth = maxHealth;
        _currentOxygen = maxOxygen;

        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 0f; // 2D flat sound for player feedback
        _audioSource.loop = false;
        _audioSource.playOnAwake = false;
    }

    void Update()
    {
        if (_currentHealth <= 0) return;

        // Deplete O2
        _currentOxygen = Mathf.Max(0f, _currentOxygen - o2DepletionRate * Time.deltaTime);

        // Take damage if out of oxygen
        if (_currentOxygen <= 0f)
        {
            TakeDamage(10f * Time.deltaTime); // 10 damage/sec
        }

        // Low O2 audio alerts
        if (_currentOxygen > 0f && _currentOxygen < lowO2Threshold)
        {
            _sfxTimer += Time.deltaTime;
            float interval = Mathf.Lerp(1.0f, 2.5f, _currentOxygen / lowO2Threshold);
            if (_sfxTimer >= interval)
            {
                _sfxTimer = 0f;
                if (lowO2BreathingSfx != null)
                {
                    _audioSource.PlayOneShot(lowO2BreathingSfx, 0.75f);
                }
            }
        }

        OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
    }

    public void AddOxygen(float amount)
    {
        _currentOxygen = Mathf.Min(maxOxygen, _currentOxygen + amount);
        OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
    }

    public void TriggerO2Refill(float duration)
    {
        if (_currentHealth <= 0f)
            return;

        if (_o2RefillRoutine != null)
            StopCoroutine(_o2RefillRoutine);

        if (duration <= 0f)
        {
            _currentOxygen = maxOxygen;
            OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
            _o2RefillRoutine = null;
            return;
        }

        _o2RefillRoutine = StartCoroutine(O2RefillRoutine(duration));
    }

    public void AddHealth(float amount)
    {
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
    }

    public void TakeDamage(float amount)
    {
        if (_currentHealth <= 0) return;

        _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);

        if (_currentHealth <= 0f)
        {
            OnDeath?.Invoke();
        }
    }

    public void Configure(float hp, float o2, float drainRate)
    {
        maxHealth = Mathf.Max(1f, hp);
        maxOxygen = Mathf.Max(1f, o2);
        o2DepletionRate = Mathf.Max(0f, drainRate);
        _currentHealth = maxHealth;
        _currentOxygen = maxOxygen;
        OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
    }

    private IEnumerator O2RefillRoutine(float duration)
    {
        float startOxygen = _currentOxygen;
        float elapsed = 0f;

        while (elapsed < duration && _currentHealth > 0f)
        {
            elapsed += Time.deltaTime;
            float targetOxygen = Mathf.Lerp(startOxygen, maxOxygen, Mathf.Clamp01(elapsed / duration));
            if (targetOxygen > _currentOxygen)
            {
                _currentOxygen = targetOxygen;
                OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
            }

            yield return null;
        }

        if (_currentHealth > 0f)
        {
            _currentOxygen = maxOxygen;
            OnVitalsChanged?.Invoke(_currentHealth, _currentOxygen);
        }

        _o2RefillRoutine = null;
    }
}
