using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public sealed class StoreTerminal : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] TextMeshProUGUI scrapBalanceText;
    [SerializeField] TextMeshProUGUI statusText;
    [SerializeField] GameObject processingOverlay;
    [SerializeField] TextMeshProUGUI overlayStatusText;

    [Header("Buttons")]
    [SerializeField] Button pack1Button;
    [SerializeField] Button pack2Button;
    [SerializeField] Button pack3Button;

    // Track active transaction
    ulong _currentOrderID;
    int _pendingScrapAmount;

    void OnEnable()
    {
        UpdateScrapDisplay();
        HideProcessingOverlay();

        if (SteamMicrotxnManager.Instance != null)
        {
            SteamMicrotxnManager.Instance.OnTransactionAuthorized += HandleTransactionAuthorized;
            SteamMicrotxnManager.Instance.OnTransactionFailed += HandleTransactionFailed;
        }

        // Wire button clicks
        if (pack1Button != null) pack1Button.onClick.AddListener(() => BuyScrapPack(101, 500));
        if (pack2Button != null) pack2Button.onClick.AddListener(() => BuyScrapPack(102, 1200));
        if (pack3Button != null) pack3Button.onClick.AddListener(() => BuyScrapPack(103, 3000));
    }

    void OnDisable()
    {
        if (SteamMicrotxnManager.Instance != null)
        {
            SteamMicrotxnManager.Instance.OnTransactionAuthorized -= HandleTransactionAuthorized;
            SteamMicrotxnManager.Instance.OnTransactionFailed -= HandleTransactionFailed;
        }

        if (pack1Button != null) pack1Button.onClick.RemoveAllListeners();
        if (pack2Button != null) pack2Button.onClick.RemoveAllListeners();
        if (pack3Button != null) pack3Button.onClick.RemoveAllListeners();
    }

    public void UpdateScrapDisplay()
    {
        int balance = PlayerPrefs.GetInt("PlayerScrap", 250);
        if (scrapBalanceText != null)
        {
            scrapBalanceText.text = $"SCRAP BALANCE: {balance}";
        }
    }

    void BuyScrapPack(uint itemID, int scrapAmount)
    {
        if (_currentOrderID != 0)
        {
            Debug.LogWarning("[StoreTerminal] Another transaction is already in progress.");
            return;
        }

        _pendingScrapAmount = scrapAmount;
        ShowProcessingOverlay("CONTACTING SECURE MOTHERSHIP SERVER...");

        if (MockServerBridge.Instance != null)
        {
            MockServerBridge.Instance.InitiatePurchase(itemID, 
                onSuccess: (orderID) => {
                    _currentOrderID = orderID;
                    ShowProcessingOverlay("AUTHORIZING TRANSACTION VIA STEAM OVERLAY...");
                },
                onFailure: (error) => {
                    HideProcessingOverlay();
                    ShowStatusError($"INITIATION FAILED: {error}");
                    ResetTransaction();
                }
            );
        }
        else
        {
            HideProcessingOverlay();
            ShowStatusError("SERVER BRIDGE UNAVAILABLE");
            ResetTransaction();
        }
    }

    void HandleTransactionAuthorized(ulong orderID, uint appID, bool authorized)
    {
        if (orderID != _currentOrderID || _currentOrderID == 0)
            return;

        if (!authorized)
        {
            HideProcessingOverlay();
            ShowStatusError("TRANSACTION DENIED BY USER");
            ResetTransaction();
            return;
        }

        ShowProcessingOverlay("VERIFYING TRANSACTION SECURELY...");

        if (MockServerBridge.Instance != null)
        {
            MockServerBridge.Instance.FinalizePurchase(orderID, (success, error) => {
                HideProcessingOverlay();
                if (success)
                {
                    CompletePurchase();
                }
                else
                {
                    ShowStatusError($"VERIFICATION FAILED: {error}");
                    ResetTransaction();
                }
            });
        }
        else
        {
            HideProcessingOverlay();
            ShowStatusError("SERVER BRIDGE OFFLINE");
            ResetTransaction();
        }
    }

    void HandleTransactionFailed(ulong orderID, string error)
    {
        if (orderID != _currentOrderID || _currentOrderID == 0)
            return;

        HideProcessingOverlay();
        ShowStatusError($"TRANSACTION ERROR: {error}");
        ResetTransaction();
    }

    void CompletePurchase()
    {
        int currentScrap = PlayerPrefs.GetInt("PlayerScrap", 250);
        int newScrap = currentScrap + _pendingScrapAmount;
        PlayerPrefs.SetInt("PlayerScrap", newScrap);
        PlayerPrefs.Save();

        UpdateScrapDisplay();

        if (statusText != null)
        {
            statusText.text = $"GRANTED +{_pendingScrapAmount} BIOPUNK SCRAP!";
            statusText.color = new Color(0f, 1.0f, 0.53f, 1f); // Neon Green
        }

        // Trigger Achievement: FIRST_STORE_PURCHASE
        try
        {
            var achType = Type.GetType("AchievementManager");
            if (achType != null)
            {
                var instanceProp = achType.GetProperty("Instance");
                if (instanceProp != null)
                {
                    var achInstance = instanceProp.GetValue(null);
                    if (achInstance != null)
                    {
                        var unlockMethod = achType.GetMethod("Unlock");
                        if (unlockMethod != null)
                        {
                            unlockMethod.Invoke(achInstance, new object[] { "FIRST_STORE_PURCHASE" });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[StoreTerminal] Failed to trigger FIRST_STORE_PURCHASE achievement: {ex.Message}");
        }

        ResetTransaction();
        Invoke(nameof(RestoreDefaultStatus), 4f);
    }

    void RestoreDefaultStatus()
    {
        if (_currentOrderID == 0 && statusText != null)
        {
            statusText.text = "SELECT TRANSACTION TO INITIATE";
            statusText.color = new Color(0.35f, 0.78f, 1f, 1f); // Neon Cyan / light blue-green
        }
    }

    void ShowProcessingOverlay(string text)
    {
        if (processingOverlay != null)
        {
            processingOverlay.SetActive(true);
        }
        if (overlayStatusText != null)
        {
            overlayStatusText.text = text;
        }
    }

    void HideProcessingOverlay()
    {
        if (processingOverlay != null)
        {
            processingOverlay.SetActive(false);
        }
    }

    void ShowStatusError(string text)
    {
        if (statusText != null)
        {
            statusText.text = $"ERROR: {text.ToUpper()}";
            statusText.color = new Color(1f, 0.18f, 0.22f, 1f); // Neon Red
        }
        Invoke(nameof(RestoreDefaultStatus), 4f);
    }

    void ResetTransaction()
    {
        _currentOrderID = 0;
        _pendingScrapAmount = 0;
    }
}
