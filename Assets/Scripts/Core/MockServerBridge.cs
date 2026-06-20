using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MockServerBridge : MonoBehaviour
{
    public static MockServerBridge Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null)
            return;

        var go = new GameObject("MockServerBridge");
        go.AddComponent<MockServerBridge>();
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

    /// <summary>
    /// Simulates initiating a Steam Microtransaction on the secure game server backend.
    /// </summary>
    public void InitiatePurchase(uint itemID, Action<ulong> onSuccess, Action<string> onFailure)
    {
        StartCoroutine(InitiatePurchaseCoroutine(itemID, onSuccess, onFailure));
    }

    IEnumerator InitiatePurchaseCoroutine(uint itemID, Action<ulong> onSuccess, Action<string> onFailure)
    {
        Debug.Log($"[MockServerBridge] Sending InitTxn request to server for ItemID={itemID}...");
        
        // Simulate network latency
        yield return new WaitForSeconds(1.0f);

        // Generate a mock Order ID
        ulong mockOrderID = (ulong)UnityEngine.Random.Range(1000000000000000UL, 9999999999999999UL);
        Debug.Log($"[MockServerBridge] Server approved InitTxn. Mock OrderID={mockOrderID}. Dispatching authorization...");

        onSuccess?.Invoke(mockOrderID);

        // Simulate the Steam Overlay callback after a 1.5 second user authorization delay
        yield return new WaitForSeconds(1.5f);

        uint appId = 480; // Spacewar appid
        if (SteamManager.IsReady)
        {
            appId = SteamManager.AppId.m_AppId;
        }

        if (SteamMicrotxnManager.Instance != null)
        {
            SteamMicrotxnManager.Instance.SimulateMicroTxnResponse(mockOrderID, appId, true);
        }
    }

    /// <summary>
    /// Simulates verifying and finalizing the transaction on the backend server.
    /// </summary>
    public void FinalizePurchase(ulong orderID, Action<bool, string> onComplete)
    {
        StartCoroutine(FinalizePurchaseCoroutine(orderID, onComplete));
    }

    IEnumerator FinalizePurchaseCoroutine(ulong orderID, Action<bool, string> onComplete)
    {
        Debug.Log($"[MockServerBridge] Sending FinalizeTxn request to server for OrderID={orderID}...");

        // Simulate network latency
        yield return new WaitForSeconds(1.0f);

        Debug.Log($"[MockServerBridge] Server finalized purchase for OrderID={orderID}. Purchase verified.");

        onComplete?.Invoke(true, "Success");
    }
}
