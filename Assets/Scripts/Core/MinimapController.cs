using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MinimapController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] RectTransform tileRoot;
    [SerializeField] RectTransform markerRoot;
    [SerializeField] TextMeshProUGUI baseDirectionText;

    [Header("Layout")]
    [SerializeField] Vector2 mapSize = new Vector2(128f, 128f);
    [SerializeField] float tileGap = 1.5f;

    static readonly Color CommandColor = new Color(0f, 0.86f, 1f);
    static readonly Color BiotechColor = new Color(0f, 1f, 0.42f);
    static readonly Color PlasmaColor = new Color(1f, 0.55f, 0.05f);
    static readonly Color VoidColor = new Color(0.72f, 0f, 1f);
    static readonly Color ShipColor = new Color(0f, 1f, 0.53f);
    static readonly Color CurrentRoomColor = new Color(1f, 1f, 1f);
    static readonly Color ObjectiveColor = new Color(1f, 0.84f, 0.08f);

    MapGenerator.RoomCell[,] grid;
    Image[,] tileFills;
    Image shipMarker;
    Image currentRoomMarker;
    Image objectiveMarker;
    int width;
    int length;
    int currentX;
    int currentZ;
    bool boundMap;
    bool boundGameManager;
    bool boundMission;
    bool hasMission;
    MissionManager boundMissionManager;
    MissionManager.MissionData currentMission;

    void Awake()
    {
        if (tileRoot == null)
            tileRoot = transform as RectTransform;
        if (markerRoot == null)
            markerRoot = tileRoot;

        BindMapGenerator();
    }

    void Start()
    {
        if (mapGenerator == null)
            mapGenerator = FindFirstObjectByType<MapGenerator>();

        BindMapGenerator();
        BindGameManager();
        BindMission();

        if (mapGenerator != null && mapGenerator.Grid != null)
            BuildDisplay(mapGenerator.Grid);

        RefreshNow();
    }

    void OnDestroy()
    {
        if (boundMap && mapGenerator != null)
            mapGenerator.OnMapGenerated -= BuildDisplay;

        if (boundGameManager && GameSceneManager.Instance != null)
            GameSceneManager.Instance.OnRoomExplored -= HandleRoomExplored;

        if (boundMission && boundMissionManager != null)
        {
            boundMissionManager.OnMissionAssigned -= HandleMissionAssigned;
            boundMissionManager.OnObjectiveProgress -= HandleMissionAssigned;
        }
    }

    void Update()
    {
        if (!boundGameManager)
            BindGameManager();

        if (!boundMission)
            BindMission();

        if (IsCorrupted)
        {
            PositionMarkers();
            UpdateBaseDirectionText();
        }
    }

    public void RefreshNow()
    {
        if (grid == null || tileFills == null)
            return;

        var manager = GameSceneManager.Instance;
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < length; z++)
            {
                bool explored = (x == 0 && z == 0) || (manager != null && manager.IsRoomExplored(x, z));
                SetTileExplored(x, z, explored);
            }
        }

        if (manager != null)
        {
            Vector2Int last = manager.LastExploredRoom;
            currentX = Mathf.Clamp(last.x, 0, Mathf.Max(0, width - 1));
            currentZ = Mathf.Clamp(last.y, 0, Mathf.Max(0, length - 1));
        }

        PositionMarkers();
        UpdateBaseDirectionText();
    }

    void BindMapGenerator()
    {
        if (boundMap || mapGenerator == null)
            return;

        mapGenerator.OnMapGenerated += BuildDisplay;
        boundMap = true;
    }

    void BindGameManager()
    {
        if (boundGameManager || GameSceneManager.Instance == null)
            return;

        GameSceneManager.Instance.OnRoomExplored += HandleRoomExplored;
        boundGameManager = true;
    }

    void BindMission()
    {
        if (boundMission || MissionManager.Instance == null)
            return;

        boundMissionManager = MissionManager.Instance;
        boundMissionManager.OnMissionAssigned += HandleMissionAssigned;
        boundMissionManager.OnObjectiveProgress += HandleMissionAssigned;
        boundMission = true;
        HandleMissionAssigned(boundMissionManager.CurrentMission);
    }

    void BuildDisplay(MapGenerator.RoomCell[,] generatedGrid)
    {
        ClearChildren(tileRoot);
        if (markerRoot != tileRoot)
            ClearChildren(markerRoot);

        grid = generatedGrid;
        width = grid.GetLength(0);
        length = grid.GetLength(1);
        tileFills = new Image[width, length];
        currentX = 0;
        currentZ = 0;

        Vector2 size = GetMapSize();
        float tileW = (size.x - tileGap * Mathf.Max(0, width - 1)) / Mathf.Max(1, width);
        float tileH = (size.y - tileGap * Mathf.Max(0, length - 1)) / Mathf.Max(1, length);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < length; z++)
            {
                var tile = new GameObject($"MiniTile_{x}_{z}", typeof(RectTransform));
                tile.transform.SetParent(tileRoot, false);

                var tileRT = (RectTransform)tile.transform;
                tileRT.anchorMin = new Vector2(0.5f, 0.5f);
                tileRT.anchorMax = new Vector2(0.5f, 0.5f);
                tileRT.sizeDelta = new Vector2(tileW, tileH);
                tileRT.anchoredPosition = GetAnchoredTilePosition(x, z, tileW, tileH);

                var border = tile.AddComponent<Image>();
                border.color = WithAlpha(RoomColor(grid[x, z].type), 0.22f);

                var fillGO = new GameObject("Fill", typeof(RectTransform));
                fillGO.transform.SetParent(tile.transform, false);
                var fillRT = (RectTransform)fillGO.transform;
                fillRT.anchorMin = Vector2.zero;
                fillRT.anchorMax = Vector2.one;
                fillRT.offsetMin = new Vector2(1.5f, 1.5f);
                fillRT.offsetMax = new Vector2(-1.5f, -1.5f);

                var fill = fillGO.AddComponent<Image>();
                tileFills[x, z] = fill;
            }
        }

        shipMarker = CreateMarker("ShipMarker", ShipColor, 0.58f, 45f);
        objectiveMarker = CreateMarker("ObjectiveMarker", ObjectiveColor, 0.46f, 0f);
        currentRoomMarker = CreateMarker("CurrentRoomMarker", CurrentRoomColor, 0.32f, 0f);
        RefreshNow();
    }

    void HandleRoomExplored(int x, int z)
    {
        currentX = Mathf.Clamp(x, 0, Mathf.Max(0, width - 1));
        currentZ = Mathf.Clamp(z, 0, Mathf.Max(0, length - 1));
        SetTileExplored(currentX, currentZ, true);
        PositionMarkers();
        UpdateBaseDirectionText();
    }

    void HandleMissionAssigned(MissionManager.MissionData mission)
    {
        currentMission = mission;
        hasMission = true;
        PositionMarkers();
        UpdateBaseDirectionText();
    }

    void SetTileExplored(int x, int z, bool explored)
    {
        if (!IsValid(x, z))
            return;

        Color c = RoomColor(grid[x, z].type);
        tileFills[x, z].color = explored
            ? WithAlpha(c, 0.86f)
            : WithAlpha(c, 0.04f);
    }

    void PositionMarkers()
    {
        if (grid == null)
            return;

        if (shipMarker != null)
            PositionMarker(shipMarker.rectTransform, 0, 0);
        if (objectiveMarker != null)
        {
            bool showObjective = TryGetObjectiveCell(out int objectiveX, out int objectiveZ);
            objectiveMarker.gameObject.SetActive(showObjective);
            if (showObjective)
                PositionMarker(objectiveMarker.rectTransform, objectiveX, objectiveZ);
        }
        if (currentRoomMarker != null)
            PositionMarker(currentRoomMarker.rectTransform, currentX, currentZ);
    }

    public bool IsCorrupted { get; set; }

    void PositionMarker(RectTransform marker, int x, int z)
    {
        Vector2 size = GetMapSize();
        float tileW = (size.x - tileGap * Mathf.Max(0, width - 1)) / Mathf.Max(1, width);
        float tileH = (size.y - tileGap * Mathf.Max(0, length - 1)) / Mathf.Max(1, length);
        marker.sizeDelta = new Vector2(tileW * 0.52f, tileH * 0.52f);
        Vector2 pos = GetAnchoredTilePosition(x, z, tileW, tileH);
        if (IsCorrupted)
        {
            pos.x += Random.Range(-15f, 15f);
            pos.y += Random.Range(-15f, 15f);
        }
        marker.anchoredPosition = pos;
    }

    void UpdateBaseDirectionText()
    {
        if (baseDirectionText == null)
            return;

        if (IsCorrupted)
        {
            baseDirectionText.text = "NAV STATE: UNSTABLE\n" + GetGlitchText();
            return;
        }

        string baseLine = BuildBaseReadout();
        string objectiveLine = BuildObjectiveReadout();
        baseDirectionText.text = string.IsNullOrEmpty(objectiveLine)
            ? baseLine
            : $"{baseLine}\n{objectiveLine}";
    }

    string GetGlitchText()
    {
        string[] options = {
            "SYS_ERR_0xBC", "CORRUPTING...", "SIGNAL_LOST", "TELEMETRY_JITTER", "01001001", "CRITICAL_GRID_FAULT", "RECALIBRATING"
        };
        return options[Random.Range(0, options.Length)];
    }

    string BuildBaseReadout()
    {
        int rooms = Mathf.Abs(currentX) + Mathf.Abs(currentZ);
        return rooms == 0
            ? "BASE: HOME"
            : $"BASE: {rooms} ROOMS {DirectionToBase(currentX, currentZ)}";
    }

    string BuildObjectiveReadout()
    {
        if (!hasMission)
            return string.Empty;

        if (currentMission.objectiveComplete)
            return "OBJ: COMPLETE";

        if (!TryGetObjectiveCell(out int targetX, out int targetZ))
            return string.Empty;

        int rooms = Mathf.Abs(targetX - currentX) + Mathf.Abs(targetZ - currentZ);
        return rooms == 0
            ? "OBJ: HERE"
            : $"OBJ: {rooms} ROOMS {DirectionToTarget(currentX, currentZ, targetX, targetZ)}";
    }

    bool TryGetObjectiveCell(out int targetX, out int targetZ)
    {
        targetX = 0;
        targetZ = 0;

        if (grid == null || !hasMission || currentMission.objectiveComplete)
            return false;

        switch (currentMission.type)
        {
            case MissionManager.MissionType.RETRIEVAL:
                targetX = width - 1;
                targetZ = length - 1;
                return IsValid(targetX, targetZ);
            case MissionManager.MissionType.SURVEY:
                return TryGetSurveyTarget(out targetX, out targetZ);
            default:
                return false;
        }
    }

    bool TryGetSurveyTarget(out int targetX, out int targetZ)
    {
        int targetDistance = Mathf.Max(1, currentMission.objectiveGoal);
        int maxDistance = Mathf.Max(0, width - 1) + Mathf.Max(0, length - 1);
        targetDistance = Mathf.Clamp(targetDistance, 0, maxDistance);

        for (int x = Mathf.Min(width - 1, targetDistance); x >= 0; x--)
        {
            int z = targetDistance - x;
            if (IsValid(x, z))
            {
                targetX = x;
                targetZ = z;
                return true;
            }
        }

        targetX = width - 1;
        targetZ = length - 1;
        return IsValid(targetX, targetZ);
    }

    Vector2 GetAnchoredTilePosition(int x, int z, float tileW, float tileH)
    {
        return new Vector2(
            (x - (width - 1) * 0.5f) * (tileW + tileGap),
            (z - (length - 1) * 0.5f) * (tileH + tileGap));
    }

    Image CreateMarker(string markerName, Color color, float tileScale, float rotationDegrees)
    {
        var go = new GameObject(markerName, typeof(RectTransform));
        go.transform.SetParent(markerRoot, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.localRotation = Quaternion.Euler(0f, 0f, rotationDegrees);
        rt.localScale = Vector3.one * tileScale;

        var image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    Vector2 GetMapSize()
    {
        if (tileRoot == null)
            return mapSize;

        Vector2 size = tileRoot.rect.size;
        if (size.x <= 0.01f || size.y <= 0.01f)
            return mapSize;

        return size;
    }

    bool IsValid(int x, int z)
    {
        return tileFills != null && x >= 0 && x < width && z >= 0 && z < length;
    }

    static void ClearChildren(Transform root)
    {
        if (root == null)
            return;

        for (int i = root.childCount - 1; i >= 0; i--)
            Destroy(root.GetChild(i).gameObject);
    }

    static string DirectionToBase(int x, int z)
    {
        string ns = z > 0 ? "S" : "";
        string ew = x > 0 ? "W" : "";
        return string.IsNullOrEmpty(ns + ew) ? "HERE" : ns + ew;
    }

    static string DirectionToTarget(int fromX, int fromZ, int targetX, int targetZ)
    {
        int dx = targetX - fromX;
        int dz = targetZ - fromZ;
        string ns = dz > 0 ? "N" : dz < 0 ? "S" : "";
        string ew = dx > 0 ? "E" : dx < 0 ? "W" : "";
        return string.IsNullOrEmpty(ns + ew) ? "HERE" : ns + ew;
    }

    static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    static Color RoomColor(MapGenerator.RoomType type)
    {
        switch (type)
        {
            case MapGenerator.RoomType.COMMAND: return CommandColor;
            case MapGenerator.RoomType.BIOTECH: return BiotechColor;
            case MapGenerator.RoomType.PLASMA: return PlasmaColor;
            case MapGenerator.RoomType.VOID: return VoidColor;
            default: return Color.white;
        }
    }
}
