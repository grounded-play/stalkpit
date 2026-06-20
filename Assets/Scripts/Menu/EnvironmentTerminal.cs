using UnityEngine;
using TMPro;

public sealed class EnvironmentTerminal : MonoBehaviour
{
    [Header("Terminal Settings")]
    [SerializeField] float interactionRadius = 2.0f;
    [SerializeField] int refillCost = 15;
    [SerializeField] TextMeshProUGUI statusText;

    private Transform _playerTransform;
    private bool _refilled = false;

    void Start()
    {
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            var cam = Camera.main;
            if (cam != null) playerObj = cam.transform.root.gameObject;
        }

        if (playerObj != null)
        {
            _playerTransform = playerObj.transform;
        }

        UpdateStatusText();
    }

    void Update()
    {
        if (_playerTransform == null) return;

        float dist = Vector3.Distance(_playerTransform.position, transform.position);
        if (dist <= interactionRadius)
        {
            // Show prompt
            if (statusText != null && !_refilled)
            {
                statusText.text = $"[ PRESS 'E' TO REFILL O2 ]\nCOST: {refillCost} SCRAP";
            }

            // Interact input
            if (Input.GetKeyDown(KeyCode.E))
            {
                TryRefillO2();
            }
        }
        else
        {
            UpdateStatusText();
        }
    }

    public void TryRefillO2()
    {
        if (GameSceneManager.Instance == null || SurvivalSystem.Instance == null) return;

        if (GameSceneManager.Instance.ScrapCount >= refillCost)
        {
            GameSceneManager.Instance.AddScrap(-refillCost);
            SurvivalSystem.Instance.AddOxygen(100f);
            _refilled = true;
            if (statusText != null) statusText.text = "O2 REFILLED!";
        }
        else
        {
            if (statusText != null) statusText.text = "INSUFFICIENT SCRAP!";
        }
    }

    public void TriggerExtraction()
    {
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.CompleteExtraction();
        }
    }

    void UpdateStatusText()
    {
        if (statusText != null)
        {
            statusText.text = "// AIRLOCK CONTROL TERMINAL\nSTATUS: ONLINE";
        }
    }
}
