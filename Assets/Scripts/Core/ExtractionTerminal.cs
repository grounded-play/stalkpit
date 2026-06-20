using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ExtractionTerminal : MonoBehaviour
{
    [SerializeField] float countdownDuration = 10f;
    [SerializeField] float checkInterval = 0.4f;

    private bool _hasLeftStartRoom = false;
    private bool _countdownActive = false;
    private float _secondsRemaining;
    private Coroutine _countdownRoutine;

    void Start()
    {
        StartCoroutine(MonitorCrewPosition());
    }

    IEnumerator MonitorCrewPosition()
    {
        var wait = new WaitForSeconds(checkInterval);
        while (true)
        {
            yield return wait;

            var tokens = FindObjectsByType<CrewToken>(FindObjectsSortMode.None);
            if (tokens == null || tokens.Length == 0) continue;

            // Check if any tokens have left the start room (0,0)
            int tokensAtTerminal = 0;
            int totalAliveTokens = 0;

            foreach (var token in tokens)
            {
                if (token.IsAlive)
                {
                    totalAliveTokens++;
                    if (token.GridX == 0 && token.GridZ == 0 && !token.IsMoving)
                    {
                        tokensAtTerminal++;
                    }
                }
            }

            // Once at least one token moves away from cell (0,0), mark _hasLeftStartRoom as true
            if (!_hasLeftStartRoom && tokensAtTerminal < totalAliveTokens && totalAliveTokens > 0)
            {
                _hasLeftStartRoom = true;
                Debug.Log("[ExtractionTerminal] Crew has left the start room. Extraction terminal is now armed.");
            }

            // If crew has left start room, monitor if they return
            if (_hasLeftStartRoom)
            {
                if (tokensAtTerminal > 0)
                {
                    if (!_countdownActive)
                    {
                        StartCountdown();
                    }
                }
                else
                {
                    if (_countdownActive)
                    {
                        StopCountdown(cancelled: true);
                    }
                }
            }
        }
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
        {
            GameSceneManager.Instance.HideCountdownHUD();
        }

        if (cancelled)
        {
            Debug.Log("[ExtractionTerminal] Extraction countdown cancelled: all crew tokens left the terminal.");
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUIError();
            }
        }
    }

    IEnumerator CountdownRoutine()
    {
        while (_secondsRemaining > 0f)
        {
            int displaySeconds = Mathf.CeilToInt(_secondsRemaining);
            if (GameSceneManager.Instance != null)
            {
                GameSceneManager.Instance.UpdateCountdownHUD(displaySeconds);
            }

            if (AudioManager.Instance != null)
            {
                // Play warning beep sound
                AudioManager.Instance.PlayUIHover();
            }

            yield return new WaitForSeconds(1.0f);
            _secondsRemaining -= 1.0f;
        }

        // Countdown complete
        _countdownActive = false;
        _countdownRoutine = null;

        Debug.Log("[ExtractionTerminal] Countdown complete. Triggering extraction!");
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.CompleteExtraction();
        }
    }
}
