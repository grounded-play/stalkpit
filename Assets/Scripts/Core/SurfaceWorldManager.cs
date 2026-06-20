using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the open-world alien planet surface gameplay.
/// Spawns snail enemies by zone, manages ship-repair progress, handles death/retry.
/// Replaces the MapGenerator-based room system for the surface world.
/// </summary>
public sealed class SurfaceWorldManager : MonoBehaviour
{
    public static SurfaceWorldManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] Transform            playerRigRoot;
    [SerializeField] Transform            crashSiteTransform;
    [SerializeField] ZoneManager          zoneManager;

    [Header("Enemy Prefabs")]
    [SerializeField] GameObject           snailPrefab;

    [Header("Pickups")]
    [SerializeField] GameObject           o2PickupPrefab;
    [SerializeField] GameObject           healthPickupPrefab;
    [SerializeField] GameObject           scrapPickupPrefab;
    [SerializeField] GameObject           shipPartPickupPrefab;

    [Header("UI")]
    [SerializeField] UnityEngine.UI.Button   summaryRetryBtn;
    [SerializeField] UnityEngine.UI.Button   summaryQuitBtn;
    [SerializeField] GameObject              summaryOverlay;
    [SerializeField] TMPro.TextMeshProUGUI   summaryText;
    [SerializeField] GameObject              countdownOverlay;
    [SerializeField] TMPro.TextMeshProUGUI   countdownText;
    [SerializeField] TMPro.TextMeshProUGUI   partsText;

    [Header("Ship Repair")]
    [SerializeField] int totalPartsNeeded = 6;

    [Header("Spawn Settings")]
    // How many snails to spawn per zone ring at mission start
    [SerializeField] int[] snailsPerZone = { 0, 3, 5, 7, 4 };

    int   _scrapCount;
    int   _partsCollected;
    float _missionElapsed;
    bool  _missionActive;

    public int   ScrapCount      => _scrapCount;
    public float MissionElapsed  => _missionElapsed;
    public bool  MissionActive   => _missionActive;
    public int   PartsCollected  => _partsCollected;
    public int   TotalParts      => totalPartsNeeded;

    public event System.Action<int>   OnScrapChanged;
    public event System.Action<float> OnMissionTimeUpdate;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (summaryRetryBtn != null) summaryRetryBtn.onClick.AddListener(HandleRetry);
        if (summaryQuitBtn  != null) summaryQuitBtn.onClick.AddListener(HandleQuit);

        if (SurvivalSystem.Instance != null)
            SurvivalSystem.Instance.OnDeath += HandlePlayerDeath;

        // Mission start is deferred: CrashSequenceController calls StartMission()
        // after the crash animation completes. If no controller is present we auto-start.
        if (FindObjectOfType<CrashSequenceController>() == null)
            StartMission();
    }

    /// <summary>Called by CrashSequenceController after the crash animation completes.</summary>
    public void StartMission()
    {
        if (_missionActive) return; // guard against double-call
        _missionActive = true;

        // Place player at crash site for the wake-up
        if (playerRigRoot != null && crashSiteTransform != null)
            playerRigRoot.position = crashSiteTransform.position + new Vector3(0f, 0.1f, 2f);

        SpawnPickups();
        SpawnEnemies();
    }

    void OnDestroy()
    {
        if (SurvivalSystem.Instance != null)
            SurvivalSystem.Instance.OnDeath -= HandlePlayerDeath;
    }

    void Update()
    {
        if (_missionActive)
        {
            _missionElapsed += Time.deltaTime;
            OnMissionTimeUpdate?.Invoke(_missionElapsed);
        }
    }

    void SpawnEnemies()
    {
        if (snailPrefab == null || zoneManager == null) return;

        int outerZone = ZoneManager.ZoneRadii.Length; // zone beyond last ring

        for (int zone = 1; zone < snailsPerZone.Length; zone++)
        {
            int count = snailsPerZone[zone];
            float innerR = zone < ZoneManager.ZoneRadii.Length ? ZoneManager.ZoneRadii[zone - 1] : 18f;
            float outerR = zone < ZoneManager.ZoneRadii.Length ? ZoneManager.ZoneRadii[zone]     : 110f;
            float diffMult = zoneManager.GetDifficultyMultiplier(
                zoneManager.CrashSitePosition + Vector3.right * (innerR + outerR) * 0.5f);

            Vector3 center = zoneManager.CrashSitePosition;
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * 360f * Mathf.Deg2Rad;
                float dist  = Random.Range(innerR + 2f, outerR - 2f);
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);

                var go    = Instantiate(snailPrefab, pos, Quaternion.Euler(0, Random.Range(0, 360f), 0));
                var snail = go.GetComponent<SnailEnemy>();
                if (snail != null) snail.ConfigureForZone(zone, diffMult);
            }
        }

        // Snail Boss — one giant boss in the outermost ring
        if (snailPrefab != null)
        {
            float bossAngle = Random.value * 360f * Mathf.Deg2Rad;
            float bossR     = ZoneManager.ZoneRadii[^1] * 0.75f; // at 75 % of max radius
            Vector3 bossPos = zoneManager.CrashSitePosition +
                new Vector3(Mathf.Cos(bossAngle) * bossR, 0f, Mathf.Sin(bossAngle) * bossR);

            var bossGO    = Instantiate(snailPrefab, bossPos, Quaternion.Euler(0, Random.Range(0, 360f), 0));
            bossGO.name   = "SnailBoss";
            var bossSnail = bossGO.GetComponent<SnailEnemy>();
            if (bossSnail != null)
            {
                float bossDiffMult = zoneManager.GetDifficultyMultiplier(bossPos);
                bossSnail.ConfigureAsBoss(outerZone, bossDiffMult);
            }
        }
    }

    void SpawnPickups()
    {
        Vector3 center = crashSiteTransform != null ? crashSiteTransform.position : Vector3.zero;
        int[] o2Counts   = { 2, 2, 1 };
        int[] hpCounts   = { 1, 2, 2 };
        int[] scrapPiles = { 2, 3, 4 };
        int[] partCounts = { 1, 2, 3 }; // 6 parts total
        float[] ringR    = { 12f, 30f, 55f };

        for (int ring = 0; ring < ringR.Length; ring++)
        {
            SpawnPickupsInRing(o2PickupPrefab,    center, ringR[ring], o2Counts[ring]);
            SpawnPickupsInRing(healthPickupPrefab, center, ringR[ring], hpCounts[ring]);
            SpawnPickupsInRing(scrapPickupPrefab,  center, ringR[ring], scrapPiles[ring]);
            SpawnPickupsInRing(shipPartPickupPrefab, center, ringR[ring], partCounts[ring]);
        }
    }

    void SpawnPickupsInRing(GameObject prefab, Vector3 center, float radius, int count)
    {
        if (prefab == null) return;
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * 360f * Mathf.Deg2Rad + Random.value * 0.8f;
            float dist  = radius + Random.Range(-3f, 3f);
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            Instantiate(prefab, pos, Quaternion.identity, transform);
        }
    }

    public void AddScrap(int amount)
    {
        _scrapCount += amount;
        OnScrapChanged?.Invoke(_scrapCount);
    }

    public void CollectShipPart()
    {
        _partsCollected++;
        if (partsText != null)
            partsText.text = $"PARTS  {_partsCollected} / {totalPartsNeeded}";
        if (_partsCollected >= totalPartsNeeded)
            StartCoroutine(TriggerExtraction());
    }

    IEnumerator TriggerExtraction()
    {
        _missionActive = false;
        if (countdownText != null) countdownText.text = "SHIP REPAIRED — LAUNCHING";
        if (countdownOverlay != null) countdownOverlay.SetActive(true);
        yield return new WaitForSeconds(4f);
        if (countdownOverlay != null) countdownOverlay.SetActive(false);
        ShowSummary("ESCAPED");
    }

    void HandlePlayerDeath()
    {
        _missionActive = false;
        StartCoroutine(DelayedSummary("KIA"));
    }

    IEnumerator DelayedSummary(string cause)
    {
        yield return new WaitForSeconds(1.5f);
        ShowSummary(cause);
    }

    void ShowSummary(string result)
    {
        if (summaryOverlay != null) summaryOverlay.SetActive(true);
        if (summaryText != null)
        {
            int mins = (int)(_missionElapsed / 60f);
            int secs = (int)(_missionElapsed % 60f);
            summaryText.text = $"{result}\n\nSURVIVAL TIME  {mins:00}:{secs:00}\n\nSCRAP COLLECTED  {_scrapCount}";
        }
    }

    void HandleRetry() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    void HandleQuit()  => SceneManager.LoadScene("MainMenu");
}
