using UnityEngine;

public sealed class PlayerRoomTracker : MonoBehaviour
{
    public static PlayerRoomTracker Active { get; private set; }

    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] float pollInterval = 0.15f;

    MapGenerator.RoomCoord _currentRoom;
    bool _hasCurrentRoom;
    float _nextPollTime;

    public bool HasCurrentRoom => _hasCurrentRoom;
    public bool HasLeftStartRoom { get; private set; }
    public MapGenerator.RoomCoord CurrentRoom => _currentRoom;

    void OnEnable()
    {
        Active = this;
        ResolveMapGenerator();
        ReportCurrentRoom(force: true);
    }

    void OnDisable()
    {
        if (Active == this)
            Active = null;
    }

    void Update()
    {
        if (Time.time < _nextPollTime)
            return;

        _nextPollTime = Time.time + Mathf.Max(0.02f, pollInterval);
        ReportCurrentRoom(force: false);
    }

    void ResolveMapGenerator()
    {
        if (mapGenerator == null)
            mapGenerator = FindFirstObjectByType<MapGenerator>();
    }

    void ReportCurrentRoom(bool force)
    {
        ResolveMapGenerator();
        if (mapGenerator == null)
            return;

        if (!mapGenerator.TryGetRoomCoord(transform.position, out MapGenerator.RoomCoord coord))
            return;

        bool changed = !_hasCurrentRoom ||
                       coord.floor != _currentRoom.floor ||
                       coord.x != _currentRoom.x ||
                       coord.z != _currentRoom.z;

        if (!changed && !force)
            return;

        _currentRoom = coord;
        _hasCurrentRoom = true;

        if (!coord.IsStart)
            HasLeftStartRoom = true;

        if (GameSceneManager.Instance != null)
            GameSceneManager.Instance.ReportRoomExplored(coord);
    }
}
