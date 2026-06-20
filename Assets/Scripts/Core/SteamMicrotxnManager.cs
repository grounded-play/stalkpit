using System;
using Steamworks;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-9900)]
public sealed class SteamMicrotxnManager : MonoBehaviour
{
    public static SteamMicrotxnManager Instance { get; private set; }

    public event Action<ulong, uint, bool> OnTransactionAuthorized;
    public event Action<ulong, string> OnTransactionFailed;

    Callback<MicroTxnAuthorizationResponse_t> _microTxnCallback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null)
            return;

        var go = new GameObject("SteamMicrotxnManager");
        go.AddComponent<SteamMicrotxnManager>();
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
    }

    void OnEnable()
    {
        if (SteamManager.IsReady)
        {
            try
            {
                _microTxnCallback = Callback<MicroTxnAuthorizationResponse_t>.Create(HandleMicroTxnResponse);
                Debug.Log("[SteamMicrotxnManager] Registered Steamworks MicroTxn callback.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SteamMicrotxnManager] Failed to register Steam callback: {ex.Message}");
            }
        }
    }

    void OnDisable()
    {
        if (_microTxnCallback != null)
        {
            _microTxnCallback.Dispose();
            _microTxnCallback = null;
        }
    }

    void HandleMicroTxnResponse(MicroTxnAuthorizationResponse_t callback)
    {
        bool authorized = callback.m_bAuthorized != 0;
        ulong orderID = callback.m_ulOrderID;
        uint appID = callback.m_unAppID;

        Debug.Log($"[SteamMicrotxnManager] Microtransaction response received: OrderID={orderID}, AppID={appID}, Authorized={authorized}");

        OnTransactionAuthorized?.Invoke(orderID, appID, authorized);
    }

    /// <summary>
    /// Helper to manually trigger the callback for local mock / offline simulation.
    /// </summary>
    public void SimulateMicroTxnResponse(ulong orderID, uint appID, bool authorized)
    {
        Debug.Log($"[SteamMicrotxnManager] Simulating microtransaction callback: OrderID={orderID}, AppID={appID}, Authorized={authorized}");
        OnTransactionAuthorized?.Invoke(orderID, appID, authorized);
    }
}
