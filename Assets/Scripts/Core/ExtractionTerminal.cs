using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExtractionTerminal : MonoBehaviour, IInteractable
{
    [SerializeField] float countdownDuration = 10f;
    [SerializeField] float triggerRadius = 1.65f;

    bool _playerInRange;
    bool _countdownActive;
    float _secondsRemaining;
    Coroutine _countdownRoutine;

    public string InteractHint => _countdownActive ? "EXTRACTION RUNNING" : "[ E ] EXTRACT";

    void Awake()
    {
        EnsureTrigger();
    }

    void Update()
    {
        if (_playerInRange && !_countdownActive)
            TryStartCountdown(manual: false);
    }

    public void Interact(GameObject instigator)
    {
        if (IsPlayerTarget(instigator))
            TryStartCountdown(manual: true);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayerTarget(other))
            return;

        _playerInRange = true;
        TryStartCountdown(manual: false);
    }

    void OnTriggerStay(Collider other)
    {
        if (!IsPlayerTarget(other))
            return;

        _playerInRange = true;
        TryStartCountdown(manual: false);
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayerTarget(other))
            return;

        _playerInRange = false;
        if (_countdownActive)
            StopCountdown(cancelled: true);
    }

    void TryStartCountdown(bool manual)
    {
        if (_countdownActive)
            return;

        var manager = GameSceneManager.Instance;
        if (manager == null || !manager.MissionActive)
            return;

        if (!manager.HasPlayerLeftStartRoom)
        {
            if (manual && AudioManager.Instance != null)
                AudioManager.Instance.PlayUIError();
            return;
        }

        StartCountdown();
    }

    void StartCountdown()
    {
        _countdownActive = true;
        _secondsRemaining = countdownDuration;
        _countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    void StopCountdown(bool cancelled)
    {
        _countdownActive = false;
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }

        if (GameSceneManager.Instance != null)
            GameSceneManager.Instance.HideCountdownHUD();

        if (cancelled && AudioManager.Instance != null)
            AudioManager.Instance.PlayUIError();
    }

    IEnumerator CountdownRoutine()
    {
        while (_secondsRemaining > 0f)
        {
            int displaySeconds = Mathf.CeilToInt(_secondsRemaining);
            if (GameSceneManager.Instance != null)
                GameSceneManager.Instance.UpdateCountdownHUD(displaySeconds);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayUIHover();

            yield return new WaitForSeconds(1.0f);
            _secondsRemaining -= 1.0f;

            if (!_playerInRange)
            {
                StopCountdown(cancelled: true);
                yield break;
            }
        }

        _countdownActive = false;
        _countdownRoutine = null;

        if (GameSceneManager.Instance != null)
            GameSceneManager.Instance.CompleteExtraction();
    }

    void EnsureTrigger()
    {
        var trigger = GetComponent<SphereCollider>();
        if (trigger == null)
            trigger = gameObject.AddComponent<SphereCollider>();

        trigger.isTrigger = true;
        trigger.radius = triggerRadius;
        trigger.center = new Vector3(0f, 0.65f, 0f);

        var rb = GetComponent<Rigidbody>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody>();

        rb.isKinematic = true;
        rb.useGravity = false;
    }

    static bool IsPlayerTarget(GameObject obj)
    {
        if (obj == null)
            return false;

        if (obj.CompareTag("Player"))
            return true;

        if (obj.GetComponentInParent<FPSController>() != null)
            return true;

        if (obj.GetComponentInParent<CharacterController>() != null)
            return true;

        return obj.GetComponentInChildren<Camera>() != null;
    }

    static bool IsPlayerTarget(Collider other)
    {
        if (other == null)
            return false;

        if (other.CompareTag("Player"))
            return true;

        if (other.GetComponentInParent<FPSController>() != null)
            return true;

        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        Transform root = other.transform.root;
        return root != null && root.GetComponentInChildren<Camera>() != null;
    }
}
