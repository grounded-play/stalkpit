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
    
    [Header("Bunker Director")]
    [SerializeField] TMPro.TextMeshProUGUI statusText;
    [SerializeField] GameObject snailPrefab;

    private BunkerDirector _director;
    private Coroutine _typewriterRoutine;

    private int   _scrapCount;
    private float _missionElapsed;
    private bool  _missionActive;
    private bool  _hasPlayerLeftStartRoom;
    private System.Collections.Generic.HashSet<string> _exploredRooms = new System.Collections.Generic.HashSet<string>() { "0,0,0" };
    private MapGenerator.RoomCoord _lastExploredCoord = new MapGenerator.RoomCoord(0, 0, 0);
    private string _summaryCauseOverride;

    public int   ScrapCount       => _scrapCount;
    public float MissionElapsed   => _missionElapsed;
    public bool  MissionActive    => _missionActive;
    public bool  HasPlayerLeftStartRoom => _hasPlayerLeftStartRoom;

    public event Action<int>   OnScrapChanged;
    public event Action<float> OnMissionTimeUpdate;
    public event Action<int, int> OnRoomExplored;
    public event Action<MapGenerator.RoomCoord> OnRoomExplored3D;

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

            // Tick Bunker Director
            if (_director != null)
            {
                float hpFrac = 1f;
                float o2Frac = 1f;
                if (SurvivalSystem.Instance != null)
                {
                    hpFrac = SurvivalSystem.Instance.MaxHealth > 0f ? SurvivalSystem.Instance.CurrentHealth / SurvivalSystem.Instance.MaxHealth : 1f;
                    o2Frac = SurvivalSystem.Instance.MaxOxygen > 0f ? SurvivalSystem.Instance.CurrentOxygen / SurvivalSystem.Instance.MaxOxygen : 1f;
                }

                int depth = _lastExploredCoord.floor * 10 + (_lastExploredCoord.x + _lastExploredCoord.z);
                bool inSafeField = !_hasPlayerLeftStartRoom || (_lastExploredCoord.floor == 0 && _lastExploredCoord.x == 0 && _lastExploredCoord.z == 0);
                bool patrolBias = (PlayerClassRegistry.Current == PlayerClassType.Tank);

                var snapshot = new BunkerDirector.Snapshot(hpFrac, o2Frac, depth, inSafeField, patrolBias);
                DirectorAction action = _director.Tick(Time.deltaTime, snapshot);
                if (action != DirectorAction.None)
                {
                    ExecuteDirectorAction(action);
                }
            }
        }
    }

    void ExecuteDirectorAction(DirectorAction action)
    {
        Debug.Log($"[BunkerDirector] Executing Action: {action}");
        switch (action)
        {
            case DirectorAction.Patrol:
                TriggerPatrolSpawn();
                break;
            case DirectorAction.LightsOut:
                TriggerLightsOut();
                break;
            case DirectorAction.Corrupt:
                TriggerMinimapCorruption();
                break;
            case DirectorAction.Mercy:
                TriggerMercyDrop();
                break;
            case DirectorAction.Taunt:
                TriggerDirectorTaunt();
                break;
        }
    }

    void TriggerPatrolSpawn()
    {
        if (mapGenerator == null || snailPrefab == null) return;

        MapGenerator.RoomCoord playerCoord = _lastExploredCoord;
        var playerCell = mapGenerator.GetCell(playerCoord);
        var validSpawnCoords = new System.Collections.Generic.List<MapGenerator.RoomCoord>();

        if (!playerCell.wallNorth && IsCoordInBounds(playerCoord.floor, playerCoord.x, playerCoord.z + 1))
            validSpawnCoords.Add(new MapGenerator.RoomCoord(playerCoord.floor, playerCoord.x, playerCoord.z + 1));
        if (!playerCell.wallSouth && IsCoordInBounds(playerCoord.floor, playerCoord.x, playerCoord.z - 1))
            validSpawnCoords.Add(new MapGenerator.RoomCoord(playerCoord.floor, playerCoord.x, playerCoord.z - 1));
        if (!playerCell.wallEast && IsCoordInBounds(playerCoord.floor, playerCoord.x + 1, playerCoord.z))
            validSpawnCoords.Add(new MapGenerator.RoomCoord(playerCoord.floor, playerCoord.x + 1, playerCoord.z));
        if (!playerCell.wallWest && IsCoordInBounds(playerCoord.floor, playerCoord.x - 1, playerCoord.z))
            validSpawnCoords.Add(new MapGenerator.RoomCoord(playerCoord.floor, playerCoord.x - 1, playerCoord.z));

        Vector3 spawnPos;
        if (validSpawnCoords.Count > 0)
        {
            var spawnCoord = validSpawnCoords[UnityEngine.Random.Range(0, validSpawnCoords.Count)];
            spawnPos = mapGenerator.GetRoomCenterWorld(spawnCoord);
        }
        else
        {
            spawnPos = mapGenerator.GetRoomCenterWorld(playerCoord) + new Vector3(UnityEngine.Random.Range(-2f, 2f), 0.2f, UnityEngine.Random.Range(-2f, 2f));
        }

        int count = UnityEngine.Random.Range(1, 3);
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), 0.2f, UnityEngine.Random.Range(-0.8f, 0.8f));
            var go = Instantiate(snailPrefab, spawnPos + offset, Quaternion.identity, transform);
            var enemy = go.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                enemy.SetAggro(true);
            }
        }

        ShowDirectorMessage("// WARNING: HOSTILE BIO-SIGNATURES INTEGRATING NEARBY");
    }

    bool IsCoordInBounds(int floor, int x, int z)
    {
        return mapGenerator != null &&
               floor >= 0 && floor < mapGenerator.NumFloors &&
               x >= 0 && x < mapGenerator.GridWidth &&
               z >= 0 && z < mapGenerator.GridLength;
    }

    void TriggerLightsOut()
    {
        StartCoroutine(BlackoutRoutine(6f));
        ShowDirectorMessage("// SYSTEM FAULT: EMERGENCY LIGHTING OFF");
    }

    IEnumerator BlackoutRoutine(float duration)
    {
        if (mapGenerator != null)
        {
            mapGenerator.BlackoutActive = true;
            yield return new WaitForSeconds(duration);
            mapGenerator.BlackoutActive = false;
        }
    }

    void TriggerMinimapCorruption()
    {
        var minimap = FindFirstObjectByType<MinimapController>();
        if (minimap != null)
        {
            StartCoroutine(CorruptionRoutine(minimap, 18f));
        }
        ShowDirectorMessage("// TELEMETRY WARNING: COMPASS INTERFERENCE RUNNING");
    }

    IEnumerator CorruptionRoutine(MinimapController minimap, float duration)
    {
        minimap.IsCorrupted = true;
        yield return new WaitForSeconds(duration);
        minimap.IsCorrupted = false;
    }

    void TriggerMercyDrop()
    {
        var fps = FindFirstObjectByType<FPSController>();
        if (fps == null) return;

        GameObject prefab = null;
        float r = UnityEngine.Random.value;
        if (r < 0.40f) prefab = o2PickupPrefab;
        else if (r < 0.75f) prefab = healthPickupPrefab;
        else prefab = scrapPickupPrefab;

        if (prefab != null)
        {
            Vector3 spawnPos = fps.transform.position + fps.transform.forward * 1.5f + Vector3.up * 0.2f;
            if (Physics.Raycast(spawnPos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f))
            {
                spawnPos = hit.point + Vector3.up * 0.15f;
            }
            Instantiate(prefab, spawnPos, Quaternion.identity, transform);
        }

        ShowDirectorMessage("// TRANSMISSION: SALVAGE INJECTED FOR CREW STABILIZATION");
    }

    private static readonly string[] DirectorTaunts = new string[]
    {
        "// MOTHERSHIP: UNEXPECTED MOTION PATTERN DETECTED.",
        "// MOTHERSHIP: KEEP MOVING. THE SNAILS HUNGER.",
        "// MOTHERSHIP: BIO-SIGNATURES INDICATE SHARP FEAR INGESTION.",
        "// MOTHERSHIP: SYSTEM PRESSURE RISING. STAY VIGILANT.",
        "// MOTHERSHIP: REMEMBER, SALVAGE IS YOUR ONLY VALUE.",
        "// MOTHERSHIP: WE ARE MONITORING YOUR PERFORMANCE METRICS.",
        "// MOTHERSHIP: AVOID DARKNESS. LIGHT CORRIDORS SAFE.",
        "// MOTHERSHIP: SALVAGE RATIO SUBOPTIMAL. DO NOT DISAPPOINT.",
        "// MOTHERSHIP: EXTRATERRESTRIAL PRESENCE STABILIZING AT LEVEL."
    };

    void TriggerDirectorTaunt()
    {
        string taunt = DirectorTaunts[UnityEngine.Random.Range(0, DirectorTaunts.Length)];
        ShowDirectorMessage(taunt);
    }

    public void ShowDirectorMessage(string message)
    {
        if (statusText != null)
        {
            if (_typewriterRoutine != null) StopCoroutine(_typewriterRoutine);
            _typewriterRoutine = StartCoroutine(TypewriterRoutine(message));
        }
    }

    IEnumerator TypewriterRoutine(string message)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUIBoot();
        }

        statusText.text = "";
        for (int i = 0; i < message.Length; i++)
        {
            statusText.text += message[i];
            if (AudioManager.Instance != null && i % 3 == 0)
            {
                AudioManager.Instance.PlayUITyping();
            }
            yield return new WaitForSeconds(0.015f);
        }

        yield return new WaitForSeconds(5.0f);
        statusText.text = "SELECT OPERATIVE";
        _typewriterRoutine = null;
    }

    void Start()
    {
        _missionActive = true;
        _director = new BunkerDirector();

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

            ReportRoomExplored(mapGenerator.GetStartRoomCoord());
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

        MapGenerator.RoomCoord objectiveRoom = mapGenerator.GetEndRoomCoord();
        Vector3 objectivePos = genOrigin + mapGenerator.GetEndRoomPosition() + new Vector3(0f, 0.15f, -0.72f);
        MissionObjectivePickup.CreateRuntimeProp(objectivePos, objectiveRoom, transform);
    }

    public void AddScrap(int amount)
    {
        _scrapCount = Mathf.Max(0, _scrapCount + amount);
        OnScrapChanged?.Invoke(_scrapCount);
    }

    public int ExploredRoomsCount => _exploredRooms.Count;
    public Vector2Int LastExploredRoom => new Vector2Int(_lastExploredCoord.x, _lastExploredCoord.z);
    public int LastExploredFloor => _lastExploredCoord.floor;
    public MapGenerator.RoomCoord LastExploredCoord => _lastExploredCoord;

    public bool IsRoomExplored(int x, int z)
    {
        return _exploredRooms.Contains(RoomKey(_lastExploredCoord.floor, x, z)) ||
               _exploredRooms.Contains(RoomKey(0, x, z));
    }

    public void ReportRoomExplored(int x, int z)
    {
        ReportRoomExplored(new MapGenerator.RoomCoord(0, x, z));
    }

    public void ReportRoomExplored(MapGenerator.RoomCoord coord)
    {
        bool changed = coord.floor != _lastExploredCoord.floor ||
                       coord.x != _lastExploredCoord.x ||
                       coord.z != _lastExploredCoord.z;

        _lastExploredCoord = coord;

        if (!coord.IsStart)
            _hasPlayerLeftStartRoom = true;

        string key = RoomKey(coord);
        bool newlyExplored = _exploredRooms.Add(key);
        if (newlyExplored)
        {
            var mission = MissionManager.Instance;
            if (mission != null && mission.CurrentMission.type == MissionManager.MissionType.SURVEY)
                mission.ReportProgress(1);
        }

        if (changed || newlyExplored)
        {
            OnRoomExplored?.Invoke(coord.x, coord.z);
            OnRoomExplored3D?.Invoke(coord);
        }
    }

    static string RoomKey(MapGenerator.RoomCoord coord) => RoomKey(coord.floor, coord.x, coord.z);
    static string RoomKey(int floor, int x, int z) => $"{floor},{x},{z}";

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
            fps.SetMovementSpeeds(speed, speed * 1.8f);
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
