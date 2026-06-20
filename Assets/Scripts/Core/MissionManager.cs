using System;
using UnityEngine;

/// <summary>
/// Assigns and tracks the current mission. Persists run count across sessions.
/// Runs first 3 as RETRIEVAL, then cycles implemented Sprint 2A mission types until combat is wired.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-9800)]
public sealed class MissionManager : MonoBehaviour
{
    public enum MissionType { RETRIEVAL, SURVEY, ELIMINATION }

    public struct MissionData
    {
        public MissionType type;
        public string      objectiveDescription;
        public string      suggestedCrew;
        public int         objectiveGoal;
        public int         objectiveCount;
        public bool        objectiveComplete;
    }

    public static MissionManager Instance { get; private set; }

    const string RunCountKey = "stalkpit.runCount";

    public MissionData CurrentMission { get; private set; }
    public int         RunCount       => PlayerPrefs.GetInt(RunCountKey, 0);

    public event Action<MissionData> OnMissionAssigned;
    public event Action<MissionData> OnObjectiveProgress;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("MissionManager");
        DontDestroyOnLoad(go);
        go.AddComponent<MissionManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        AssignMission();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AssignMission()
    {
        int run = RunCount;
        MissionType type = run < 3 ? MissionType.RETRIEVAL : (run % 2 == 0 ? MissionType.RETRIEVAL : MissionType.SURVEY);
        SetMission(type);
    }

    void SetMission(MissionType type)
    {
        MissionData m = BuildData(type, 0);
        CurrentMission = m;
        OnMissionAssigned?.Invoke(m);
    }

    // Called by enemy kills (P7), item pickups (P8-C), and room survey (GameSceneManager)
    public void ReportProgress(int delta = 1)
    {
        var m = CurrentMission;
        if (m.objectiveComplete) return;

        m.objectiveCount = Mathf.Min(m.objectiveCount + delta, m.objectiveGoal);
        m.objectiveComplete = m.objectiveCount >= m.objectiveGoal;
        m.objectiveDescription = BuildObjectiveText(m);
        CurrentMission = m;
        OnObjectiveProgress?.Invoke(m);
    }

    public void IncrementRunCount()
    {
        PlayerPrefs.SetInt(RunCountKey, RunCount + 1);
        PlayerPrefs.Save();
    }

    static MissionData BuildData(MissionType type, int progress)
    {
        MissionData m = new MissionData
        {
            type           = type,
            objectiveCount = progress,
            objectiveComplete = false,
        };

        switch (type)
        {
            case MissionType.RETRIEVAL:
                m.objectiveGoal         = 1;
                m.suggestedCrew         = "SCOUT + ENGINEER";
                break;
            case MissionType.SURVEY:
                m.objectiveGoal         = 5;
                m.suggestedCrew         = "SCOUT + TANK";
                break;
            case MissionType.ELIMINATION:
                m.objectiveGoal         = 3;
                m.suggestedCrew         = "TANK + ENGINEER";
                break;
        }

        m.objectiveDescription = BuildObjectiveText(m);
        return m;
    }

    static string BuildObjectiveText(MissionData m)
    {
        switch (m.type)
        {
            case MissionType.RETRIEVAL:   return $"RETRIEVE ITEM [{m.objectiveCount}/{m.objectiveGoal}]";
            case MissionType.SURVEY:      return $"SURVEY SECTOR [{m.objectiveCount}/{m.objectiveGoal} ROOMS]";
            case MissionType.ELIMINATION: return $"ELIMINATE TARGETS [{m.objectiveCount}/{m.objectiveGoal}]";
            default:                      return "";
        }
    }
}
