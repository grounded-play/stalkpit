using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSceneManager : MonoBehaviour
{
    public static GameSceneManager Instance { get; private set; }

    [Header("Map Settings")]
    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] Transform playerRigRoot;

    [Header("Terminal & Pickups")]
    [SerializeField] GameObject terminalPrefab;
    [SerializeField] GameObject o2GeneratorPrefab;
    [SerializeField] GameObject o2PickupPrefab;
    [SerializeField] GameObject healthPickupPrefab;
    [SerializeField] GameObject scrapPickupPrefab;

    [Header("Extraction & Summary UI")]
    [SerializeField] GameObject countdownOverlay;
    [SerializeField] TMPro.TextMeshProUGUI countdownText;
    [SerializeField] GameObject summaryOverlay;
    [SerializeField] TMPro.TextMeshProUGUI summaryTypewriterText;
    [SerializeField] TMPro.TextMeshProUGUI summaryRatingText;
    [SerializeField] UnityEngine.UI.Button summaryRetryBtn;
    [SerializeField] UnityEngine.UI.Button summaryQuitBtn;

    private int   _scrapCount;
    private float _missionElapsed;
    private bool  _missionActive;
    private System.Collections.Generic.HashSet<string> _exploredRooms = new System.Collections.Generic.HashSet<string>() { "0,0" };
    private Vector2Int _lastExploredRoom = Vector2Int.zero;
    private string _summaryCauseOverride;

    public int   ScrapCount       => _scrapCount;
    public float MissionElapsed   => _missionElapsed;
    public bool  MissionActive    => _missionActive;

    public event Action<int>   OnScrapChanged;
    public event Action<float> OnMissionTimeUpdate;
    public event Action<int, int> OnRoomExplored;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Update()
    {
        if (_missionActive)
        {
            _missionElapsed += Time.deltaTime;
            OnMissionTimeUpdate?.Invoke(_missionElapsed);
        }
    }

    void Start()
    {
        _missionActive = true;

        if (summaryRetryBtn != null) summaryRetryBtn.onClick.AddListener(HandleRetry);
        if (summaryQuitBtn != null) summaryQuitBtn.onClick.AddListener(HandleReturn);

        // Generate seeded map
        if (mapGenerator != null)
        {
            int seed = UnityEngine.Random.Range(1000, 9999);
            mapGenerator.Generate(seed, playerRigRoot);

            // Move player rig to dungeon start — NavMesh is baked before this line
            if (playerRigRoot != null)
            {
                playerRigRoot.position = mapGenerator.transform.position
                                       + mapGenerator.GetStartRoomPosition();
            }

            // Point fog-of-war at the moving FPS rig, not the static player root
            var fps = FindFirstObjectByType<FPSController>();
            if (fps != null)
                mapGenerator.SetPlayerTransform(fps.transform);

            SpawnLevelEntities();
        }

        ApplyClassStats();

        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnDeath += HandlePlayerDeath;
        }
    }

    void OnDestroy()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnDeath -= HandlePlayerDeath;
        }
    }

    void SpawnLevelEntities()
    {
        if (mapGenerator == null) return;

        // All spawn positions are relative to the MapGenerator's world position,
        // because the dungeon rooms are children of MapGenerator at their offset.
        Vector3 genOrigin = mapGenerator.transform.position;
        float   cell      = mapGenerator.CellSize;

        // Spawn end terminal at the dungeon's far-corner room
        if (terminalPrefab != null)
        {
            Vector3 endPos = genOrigin + mapGenerator.GetEndRoomPosition() + Vector3.up * 0.5f;
            Instantiate(terminalPrefab, endPos, Quaternion.identity, transform);
        }

        if (o2GeneratorPrefab != null)
        {
            Vector3 startPos = genOrigin + mapGenerator.GetStartRoomPosition() + new Vector3(-0.85f, 0f, -0.85f);
            Instantiate(o2GeneratorPrefab, startPos, Quaternion.identity, transform);
        }
        else
        {
            Vector3 startPos = genOrigin + mapGenerator.GetStartRoomPosition() + new Vector3(-0.85f, 0f, -0.85f);
            O2RefillStation.CreateRuntimeProp(startPos, transform);
        }

        // Spawn extraction terminal at the start room position (0,0)
        if (terminalPrefab != null)
        {
            Vector3 startPos = genOrigin + mapGenerator.GetStartRoomPosition() + Vector3.up * 0.5f;
            var extTerminal = Instantiate(terminalPrefab, startPos, Quaternion.identity, transform);
            extTerminal.name = "ExtractionTerminal";

            var envTerm = extTerminal.GetComponent<EnvironmentTerminal>();
            if (envTerm != null)
            {
                Destroy(envTerm);
            }
            extTerminal.AddComponent<ExtractionTerminal>();
        }

        SpawnRetrievalObjective(genOrigin);

        int w = mapGenerator.GridWidth;
        int l = mapGenerator.GridLength;
        for (int x = 0; x < w; x++)
        {
            for (int z = 0; z < l; z++)
            {
                if ((x == 0 && z == 0) || (x == w - 1 && z == l - 1)) continue;

                float jx = UnityEngine.Random.Range(-0.8f, 0.8f);
                float jz = UnityEngine.Random.Range(-0.8f, 0.8f);
                Vector3 roomCenter = genOrigin + new Vector3(x * cell + jx, 0f, z * cell + jz);

                if (UnityEngine.Random.value < 0.25f && o2PickupPrefab != null)
                    Instantiate(o2PickupPrefab, roomCenter + Vector3.up * 0.5f, Quaternion.identity, transform);

                if (UnityEngine.Random.value < 0.15f && scrapPickupPrefab != null)
                    Instantiate(scrapPickupPrefab, roomCenter + Vector3.up * 0.4f, Quaternion.identity, transform);
            }
        }
    }

    void SpawnRetrievalObjective(Vector3 genOrigin)
    {
        var mission = MissionManager.Instance;
        if (mission == null)
            return;

        var data = mission.CurrentMission;
        if (data.type != MissionManager.MissionType.RETRIEVAL || data.objectiveComplete)
            return;

        int objectiveX = Mathf.Max(0, mapGenerator.GridWidth - 1);
        int objectiveZ = Mathf.Max(0, mapGenerator.GridLength - 1);
        Vector3 objectivePos = genOrigin + mapGenerator.GetEndRoomPosition() + new Vector3(0f, 0.15f, -0.72f);
        MissionObjectivePickup.CreateRuntimeProp(objectivePos, objectiveX, objectiveZ, transform);
    }

    public void AddScrap(int amount)
    {
        _scrapCount = Mathf.Max(0, _scrapCount + amount);
        OnScrapChanged?.Invoke(_scrapCount);
    }

    public int ExploredRoomsCount => _exploredRooms.Count;
    public Vector2Int LastExploredRoom => _lastExploredRoom;

    public bool IsRoomExplored(int x, int z)
    {
        return _exploredRooms.Contains(RoomKey(x, z));
    }

    public void ReportRoomExplored(int x, int z)
    {
        _lastExploredRoom = new Vector2Int(x, z);

        string key = RoomKey(x, z);
        if (_exploredRooms.Add(key))
        {
            var mission = MissionManager.Instance;
            if (mission != null && mission.CurrentMission.type == MissionManager.MissionType.SURVEY)
                mission.ReportProgress(1);

            OnRoomExplored?.Invoke(x, z);
        }
    }

    static string RoomKey(int x, int z) => $"{x},{z}";

    public void UpdateCountdownHUD(int seconds)
    {
        if (countdownOverlay != null)
        {
            countdownOverlay.SetActive(true);
        }
        if (countdownText != null)
        {
            countdownText.text = $"// EXTRACTION INITIATED\nEXTRACTING IN :{seconds:00}";
        }
    }

    public void HideCountdownHUD()
    {
        if (countdownOverlay != null)
        {
            countdownOverlay.SetActive(false);
        }
    }

    public void CompleteMission(bool success)
    {
        if (!_missionActive) return;
        _missionActive = false;

        if (success)
        {
            MissionManager.Instance?.IncrementRunCount();

            try
            {
                if (AchievementManager.Instance != null)
                    AchievementManager.Instance.Unlock("FIRST_EXTRACT");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameSceneManager] Failed to unlock FIRST_EXTRACT: {ex.Message}");
            }
        }

        StartCoroutine(ShowSummaryOverlayRoutine(success));
    }

    public void CompleteExtraction()
    {
        bool objectiveComplete = IsCurrentMissionObjectiveComplete();
        _summaryCauseOverride = objectiveComplete
            ? "EXTRACTION COMPLETE"
            : "EXTRACTED WITHOUT PRIMARY OBJECTIVE";
        CompleteMission(objectiveComplete);
    }

    bool IsCurrentMissionObjectiveComplete()
    {
        var mission = MissionManager.Instance;
        if (mission == null)
            return true;

        var data = mission.CurrentMission;
        return data.objectiveComplete || data.objectiveGoal <= 0;
    }

    IEnumerator ShowSummaryOverlayRoutine(bool success)
    {
        HideCountdownHUD();

        // Pause/stop survival timer by disabling depletion rate
        var survival = SurvivalSystem.Instance;
        if (survival != null)
        {
            // We can stop health/O2 depletion by modifying depletion rate or disabling the script
            survival.enabled = false;
        }

        if (summaryOverlay != null)
        {
            summaryOverlay.SetActive(true);
        }

        int score = CalculateScore(success);
        string rating = GetLetterRating(score);

        int personalBest = PlayerPrefs.GetInt("PersonalBestScore", 0);
        bool isNewBest = score > personalBest;
        if (isNewBest)
        {
            PlayerPrefs.SetInt("PersonalBestScore", score);
            PlayerPrefs.Save();
        }

        string statusText = success ? "MISSION SUCCESS" : "MISSION FAILED";
        string causeText = !string.IsNullOrEmpty(_summaryCauseOverride)
            ? _summaryCauseOverride
            : (success ? "EXTRACTION COMPLETE" : "O2 DEPLETION / CRITICAL FAILURE");
        
        string reportText = $"// STALKPIT COMMAND SYSTEM\n" +
                            $"// RUN REPORT: {statusText}\n" +
                            $"--------------------------------\n" +
                            $"CAUSE: {causeText}\n" +
                            $"SCRAP COLLECTED: {_scrapCount} UNITS\n" +
                            $"ELAPSED TIME: {FormatTime(_missionElapsed)}\n" +
                            $"ROOMS EXPLORED: {ExploredRoomsCount}\n" +
                            $"CREW SURVIVED: {GetCrewSurvivorsCount()}/3\n" +
                            $"TOTAL RUN SCORE: {score} PTS\n" +
                            $"--------------------------------\n" +
                            $"{(isNewBest ? "NEW PERSONAL BEST ACHIEVED!\n" : $"PERSONAL BEST: {personalBest} PTS\n")}";

        if (summaryTypewriterText != null)
        {
            summaryTypewriterText.text = "";
            for (int i = 0; i < reportText.Length; i++)
            {
                summaryTypewriterText.text += reportText[i];
                if (AudioManager.Instance != null && i % 3 == 0)
                {
                    AudioManager.Instance.PlayUITyping();
                }
                yield return new WaitForSeconds(0.015f);
            }
        }

        if (summaryRatingText != null)
        {
            summaryRatingText.text = rating;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUIBoot();
            }
        }

        if (summaryRetryBtn != null) summaryRetryBtn.gameObject.SetActive(true);
        if (summaryQuitBtn != null) summaryQuitBtn.gameObject.SetActive(true);
    }

    int CalculateScore(bool success)
    {
        int score = 0;
        if (success) score += 500;
        score += ExploredRoomsCount * 40;
        score += _scrapCount * 10;
        score += GetCrewSurvivorsCount() * 150;
        if (success)
        {
            score += Mathf.Max(0, 800 - (int)_missionElapsed * 2);
        }
        return score;
    }

    string GetLetterRating(int score)
    {
        if (score >= 1500) return "S";
        if (score >= 1000) return "A";
        if (score >= 600)  return "B";
        if (score >= 300)  return "C";
        return "D";
    }

    int GetCrewSurvivorsCount()
    {
        var tokens = FindObjectsByType<CrewToken>(FindObjectsSortMode.None);
        int alive = 0;
        foreach (var token in tokens)
        {
            if (token.IsAlive) alive++;
        }
        return alive;
    }

    string FormatTime(float seconds)
    {
        int min = Mathf.FloorToInt(seconds / 60f);
        int sec = Mathf.FloorToInt(seconds % 60f);
        return $"{min:00}:{sec:00}";
    }

    void ApplyClassStats()
    {
        var classType = PlayerClassRegistry.Current;
        float hp       = PlayerClassRegistry.GetMaxHP(classType);
        float o2       = PlayerClassRegistry.GetMaxO2(classType);
        float drain    = 1.2f * PlayerClassRegistry.GetO2DrainMultiplier(classType);
        float speed    = PlayerClassRegistry.GetSpeed(classType);

        var survival = SurvivalSystem.Instance;
        if (survival != null)
            survival.Configure(hp, o2, drain);

        var fps = FindFirstObjectByType<FPSController>();
        if (fps != null)
            fps.SetWalkSpeed(speed);
    }

    void HandleRetry()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionTo("SampleScene");
        }
        else
        {
            SceneManager.LoadScene("SampleScene");
        }
    }

    void HandleReturn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIClick();
            AudioManager.Instance.StopMenuTheme(0.5f);
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionTo("MainMenu");
        }
        else
        {
            SceneManager.LoadScene("MainMenu");
        }
    }

    void HandlePlayerDeath()
    {
        _summaryCauseOverride = "O2 DEPLETION / CRITICAL FAILURE";
        CompleteMission(success: false);
    }
}
