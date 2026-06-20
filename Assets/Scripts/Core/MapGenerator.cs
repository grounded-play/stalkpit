using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public sealed class MapGenerator : MonoBehaviour
{
    public enum RoomType { COMMAND, BIOTECH, PLASMA, VOID }

    // Markov context tags — assigned after DFS based on local connection pattern
    public enum RoomTag { None, DeadEnd, Junction, HubRoom, CorridorStretch }

    public struct RoomCell
    {
        public int x;
        public int z;
        public bool visited;
        public bool wallNorth;
        public bool wallSouth;
        public bool wallEast;
        public bool wallWest;
        public RoomType type;
        public RoomTag  tag;
        public bool hasLadderUp;
        public bool hasLadderDown;
        public GameObject roomObj;
        public List<Light> lights;
    }

    public struct RoomCoord
    {
        public int floor;
        public int x;
        public int z;

        public RoomCoord(int floor, int x, int z)
        {
            this.floor = floor;
            this.x = x;
            this.z = z;
        }

        public bool IsStart => floor == 0 && x == 0 && z == 0;
        public override string ToString() => $"{floor},{x},{z}";
    }

    [Header("Generator Settings")]
    [SerializeField] int gridWidth  = 9;
    [SerializeField] int gridLength = 9;
    [SerializeField] float cellSize   = 6f;
    [SerializeField] float wallHeight = 3.5f;
    [SerializeField] int seed = 42;

    [Header("Multi-Floor")]
    [SerializeField] int   numFloors    = 3;
    [SerializeField] float floorSpacing = 5f;

    [Header("Bioluminescent Colors")]
    [SerializeField] Color commandColor = new Color(0f, 0.86f, 1f);
    [SerializeField] Color biotechColor = new Color(0f, 1f, 0.42f);
    [SerializeField] Color plasmaColor  = new Color(1f, 0.55f, 0.05f);
    [SerializeField] Color voidColor    = new Color(0.72f, 0f, 1f);

    [Header("Materials")]
    [SerializeField] Material wallMaterial;
    [SerializeField] Material floorMaterial;

    RoomCell[,]       _grid;
    Transform         _playerTransform;
    readonly List<RoomCell>    _roomsList  = new List<RoomCell>();
    readonly List<RoomCell[,]> _floorGrids = new List<RoomCell[,]>();

    public event System.Action<RoomCell[,]> OnMapGenerated;

    public RoomCell[,] Grid         => _grid;
    public int         GridWidth    => gridWidth;
    public int         GridLength   => gridLength;
    public float       CellSize     => cellSize;
    public int         NumFloors    => numFloors;
    public float       FloorSpacing => floorSpacing;

    void Start()
    {
        if (wallMaterial  == null) wallMaterial  = CreateLitMaterial(new Color(0.04f, 0.04f, 0.05f),  0.7f, 0.3f);
        if (floorMaterial == null) floorMaterial = CreateLitMaterial(new Color(0.02f, 0.02f, 0.025f), 0.5f, 0.2f);
    }

    // ─────────────────────────────────────────────────────────────
    //  Entry point
    // ─────────────────────────────────────────────────────────────

    public void Generate(int levelSeed, Transform player)
    {
        seed = levelSeed;
        _playerTransform = player;

        foreach (Transform child in transform)
            Destroy(child.gameObject);
        _roomsList.Clear();
        _floorGrids.Clear();

        // 1. Generate each floor's maze data (topology only — no GameObjects yet)
        for (int f = 0; f < numFloors; f++)
        {
            Random.InitState(seed + f * 997);
            InitializeGrid();
            GenerateDFS(0, 0);
            ApplyMarkovRules(new System.Random(seed + f * 1337));
            _floorGrids.Add(CopyGrid(_grid));
        }

        // 2. Mark vertical connections between adjacent floors
        AssignLadderConnections();

        // 3. Build geometry for every floor
        for (int f = 0; f < numFloors; f++)
            BuildFloor(f);

        // 4. Place ladder props at vertical connections
        BuildLadders();

        // 5. Bake a single NavMesh covering all floors + NavMeshLinks
        BakeNavMesh();

        // Expose floor-0 grid for backward-compatible subscribers
        _grid = _floorGrids[0];
        OnMapGenerated?.Invoke(_grid);
    }

    // ─────────────────────────────────────────────────────────────
    //  DFS maze generation
    // ─────────────────────────────────────────────────────────────

    void InitializeGrid()
    {
        _grid = new RoomCell[gridWidth, gridLength];
        for (int x = 0; x < gridWidth; x++)
        for (int z = 0; z < gridLength; z++)
        {
            _grid[x, z] = new RoomCell
            {
                x = x, z = z, visited = false,
                wallNorth = true, wallSouth = true,
                wallEast  = true, wallWest  = true,
                type   = (RoomType)Random.Range(0, 4),
                lights = new List<Light>()
            };
        }
    }

    void GenerateDFS(int startX, int startZ)
    {
        var stack = new Stack<RoomCell>();
        _grid[startX, startZ].visited = true;
        stack.Push(_grid[startX, startZ]);

        while (stack.Count > 0)
        {
            RoomCell current   = stack.Peek();
            var      neighbors = GetUnvisitedNeighbors(current.x, current.z);
            if (neighbors.Count > 0)
            {
                RoomCell chosen = neighbors[Random.Range(0, neighbors.Count)];
                RemoveWalls(current.x, current.z, chosen.x, chosen.z);
                _grid[chosen.x, chosen.z].visited = true;
                stack.Push(_grid[chosen.x, chosen.z]);
            }
            else { stack.Pop(); }
        }
    }

    List<RoomCell> GetUnvisitedNeighbors(int x, int z)
    {
        var list = new List<RoomCell>();
        if (x > 0              && !_grid[x - 1, z].visited) list.Add(_grid[x - 1, z]);
        if (x < gridWidth  - 1 && !_grid[x + 1, z].visited) list.Add(_grid[x + 1, z]);
        if (z > 0              && !_grid[x, z - 1].visited) list.Add(_grid[x, z - 1]);
        if (z < gridLength - 1 && !_grid[x, z + 1].visited) list.Add(_grid[x, z + 1]);
        return list;
    }

    void RemoveWalls(int x1, int z1, int x2, int z2)
    {
        if (x1 == x2)
        {
            if (z1 < z2) { _grid[x1, z1].wallNorth = false; _grid[x2, z2].wallSouth = false; }
            else          { _grid[x1, z1].wallSouth = false; _grid[x2, z2].wallNorth = false; }
        }
        else if (z1 == z2)
        {
            if (x1 < x2) { _grid[x1, z1].wallEast = false; _grid[x2, z2].wallWest = false; }
            else          { _grid[x1, z1].wallWest = false; _grid[x2, z2].wallEast = false; }
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Markov rewriting — context-sensitive room tagging
    // ─────────────────────────────────────────────────────────────

    void ApplyMarkovRules(System.Random rng)
    {
        // Pass 1: single-cell patterns
        for (int x = 0; x < gridWidth; x++)
        for (int z = 0; z < gridLength; z++)
        {
            var c    = _grid[x, z];
            int open = (c.wallNorth ? 0 : 1) + (c.wallSouth ? 0 : 1)
                     + (c.wallEast  ? 0 : 1) + (c.wallWest  ? 0 : 1);

            if      (open == 1) c.tag = RoomTag.DeadEnd;
            else if (open == 4) c.tag = RoomTag.Junction;
            else if (open == 2)
            {
                bool straight = (!c.wallNorth && !c.wallSouth) || (!c.wallEast && !c.wallWest);
                if (straight) c.tag = RoomTag.CorridorStretch;
            }
            _grid[x, z] = c;
        }

        // Pass 2: 2×2 cluster → HubRoom (overrides single-cell tags inside the cluster)
        for (int x = 0; x < gridWidth  - 1; x++)
        for (int z = 0; z < gridLength - 1; z++)
        {
            var c00 = _grid[x,     z    ];  var c10 = _grid[x + 1, z    ];
            var c01 = _grid[x,     z + 1];  var c11 = _grid[x + 1, z + 1];

            bool isCluster = !c00.wallEast && !c00.wallNorth &&
                             !c10.wallWest && !c10.wallNorth &&
                             !c01.wallEast && !c01.wallSouth &&
                             !c11.wallWest && !c11.wallSouth;

            if (isCluster && rng.NextDouble() < 0.65)
            {
                c00.tag = c10.tag = c01.tag = c11.tag = RoomTag.HubRoom;
                _grid[x,     z    ] = c00;  _grid[x + 1, z    ] = c10;
                _grid[x,     z + 1] = c01;  _grid[x + 1, z + 1] = c11;
            }
        }
    }

    // Deep-copy grid — value-type fields duplicated, roomObj/lights get fresh instances
    RoomCell[,] CopyGrid(RoomCell[,] src)
    {
        int w = src.GetLength(0), l = src.GetLength(1);
        var dst = new RoomCell[w, l];
        for (int x = 0; x < w; x++)
        for (int z = 0; z < l; z++)
        {
            var s = src[x, z];
            dst[x, z] = new RoomCell
            {
                x = s.x, z = s.z, visited = s.visited,
                wallNorth = s.wallNorth, wallSouth = s.wallSouth,
                wallEast  = s.wallEast,  wallWest  = s.wallWest,
                type = s.type, tag = s.tag,
                hasLadderUp = false, hasLadderDown = false,
                roomObj = null, lights = new List<Light>()
            };
        }
        return dst;
    }

    // ─────────────────────────────────────────────────────────────
    //  Vertical connections
    // ─────────────────────────────────────────────────────────────

    void AssignLadderConnections()
    {
        if (numFloors <= 1) return;
        var rng    = new System.Random(seed + 55555);
        int target = Mathf.Clamp((gridWidth * gridLength) / 12, 1, 3);

        for (int f = 0; f < numFloors - 1; f++)
        {
            var lower = _floorGrids[f];
            var upper = _floorGrids[f + 1];
            int placed = 0, attempts = 0;

            while (placed < target && attempts < 80)
            {
                attempts++;
                int x = rng.Next(1, gridWidth  - 1);
                int z = rng.Next(1, gridLength - 1);

                var cell = lower[x, z];
                if (IsStartOrEnd(x, z) || cell.hasLadderUp || cell.tag == RoomTag.DeadEnd) continue;

                cell.hasLadderUp   = true;  lower[x, z] = cell;
                var above = upper[x, z];
                above.hasLadderDown = true; upper[x, z] = above;
                placed++;
            }
        }
    }

    bool IsStartOrEnd(int x, int z) =>
        (x == 0 && z == 0) || (x == gridWidth - 1 && z == gridLength - 1);

    // ─────────────────────────────────────────────────────────────
    //  Floor geometry
    // ─────────────────────────────────────────────────────────────

    void BuildFloor(int floorIndex)
    {
        var   grid  = _floorGrids[floorIndex];
        float yBase = floorIndex * floorSpacing;

        for (int x = 0; x < gridWidth; x++)
        for (int z = 0; z < gridLength; z++)
        {
            RoomCell cell    = grid[x, z];
            var      roomObj = new GameObject($"Room_F{floorIndex}_{x}_{z}");
            roomObj.transform.SetParent(transform);
            roomObj.transform.localPosition = new Vector3(x * cellSize, yBase, z * cellSize);
            cell.roomObj = roomObj;
            cell.lights  = new List<Light>();

            // Floor tile — always present (players and enemies walk on it)
            var floor = MakePrim("Floor", PrimitiveType.Cube, roomObj.transform,
                new Vector3(0f, -0.05f, 0f), new Vector3(cellSize, 0.1f, cellSize));
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;

            // Ceiling — skip when a ladder punches through upward (leaves an open shaft)
            if (!cell.hasLadderUp)
            {
                var ceiling = MakePrim("Ceiling", PrimitiveType.Cube, roomObj.transform,
                    new Vector3(0f, wallHeight + 0.05f, 0f), new Vector3(cellSize, 0.1f, cellSize));
                ceiling.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;
            }

            // Walls
            float half = cellSize * 0.5f;
            const float wt = 0.15f;
            if (cell.wallNorth) BuildWall("Wall_N", roomObj.transform, new Vector3(0f,   wallHeight * 0.5f,  half), new Vector3(cellSize, wallHeight, wt));
            if (cell.wallSouth) BuildWall("Wall_S", roomObj.transform, new Vector3(0f,   wallHeight * 0.5f, -half), new Vector3(cellSize, wallHeight, wt));
            if (cell.wallEast)  BuildWall("Wall_E", roomObj.transform, new Vector3( half, wallHeight * 0.5f, 0f),   new Vector3(wt, wallHeight, cellSize));
            if (cell.wallWest)  BuildWall("Wall_W", roomObj.transform, new Vector3(-half, wallHeight * 0.5f, 0f),   new Vector3(wt, wallHeight, cellSize));

            // Bioluminescent ceiling light (fog-of-war: starts at intensity 0)
            Color glow    = GetColorForRoomType(cell.type);
            var   lightGO = new GameObject("BiolumLight");
            lightGO.transform.SetParent(roomObj.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, wallHeight - 0.2f, 0f);
            var light = lightGO.AddComponent<Light>();
            light.type      = LightType.Point;
            light.color     = glow;
            light.range     = cellSize * 1.8f;
            light.intensity = 0f;
            cell.lights.Add(light);

            // Emitter disc
            var emitter = MakePrim("LightEmitter", PrimitiveType.Sphere, roomObj.transform,
                new Vector3(0f, wallHeight - 0.05f, 0f), new Vector3(0.2f, 0.08f, 0.2f));
            emitter.GetComponent<MeshRenderer>().sharedMaterial =
                CreateEmissiveMaterial(new Color(0.05f, 0.05f, 0.05f), glow * 1.5f);

            // Markov tag → accent geometry
            AddMarkovAccents(cell, roomObj.transform, glow);

            grid[x, z] = cell;
            _roomsList.Add(cell);
        }
    }

    // Accent geometry selected by Markov tag
    void AddMarkovAccents(RoomCell cell, Transform room, Color baseGlow)
    {
        switch (cell.tag)
        {
            case RoomTag.DeadEnd:
                // Amber cache crate in centre + warm fill → loot / dead-end cue
                var cache = MakePrim("LootCache", PrimitiveType.Cube, room,
                    new Vector3(0f, 0.22f, 0f), new Vector3(0.5f, 0.44f, 0.5f));
                cache.GetComponent<MeshRenderer>().sharedMaterial =
                    CreateEmissiveMaterial(new Color(0.06f, 0.04f, 0.02f), new Color(1f, 0.6f, 0.1f) * 0.9f);
                AddAccentLight(room, new Vector3(0f, 1.2f, 0f), new Color(1f, 0.6f, 0.1f), 0.9f, cellSize * 1.1f);
                break;

            case RoomTag.Junction:
                // Bright cyan-white overhead + vertical neon strips at wall joints
                AddAccentLight(room, new Vector3(0f, wallHeight - 0.1f, 0f), new Color(0.6f, 0.85f, 1f), 1.3f, cellSize * 1.6f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var strip = MakePrim("JuncStrip", PrimitiveType.Cube, room,
                        new Vector3(s * cellSize * 0.48f, wallHeight * 0.5f, 0f),
                        new Vector3(0.04f, wallHeight * 0.85f, 0.04f));
                    strip.GetComponent<MeshRenderer>().sharedMaterial =
                        CreateEmissiveMaterial(Color.black, new Color(0.3f, 0.65f, 1f) * 1.3f);
                }
                break;

            case RoomTag.HubRoom:
                // Large neon green floor panel + strong overhead fill → landmark room
                var panel = MakePrim("HubPanel", PrimitiveType.Cube, room,
                    new Vector3(0f, 0.01f, 0f), new Vector3(cellSize * 0.7f, 0.02f, cellSize * 0.7f));
                panel.GetComponent<MeshRenderer>().sharedMaterial =
                    CreateEmissiveMaterial(Color.black, new Color(0f, 1f, 0.42f) * 2.0f);
                AddAccentLight(room, new Vector3(0f, 1.5f, 0f), new Color(0f, 1f, 0.42f), 1.5f, cellSize * 2.2f);
                break;

            case RoomTag.CorridorStretch:
                // Dim red danger strips along floor edges → tension / horror corridor
                AddAccentLight(room, new Vector3(0f, 0.3f, 0f), new Color(0.75f, 0.08f, 0.08f), 0.4f, cellSize);
                for (int s = -1; s <= 1; s += 2)
                {
                    var strip = MakePrim("DangerStrip", PrimitiveType.Cube, room,
                        new Vector3(s * cellSize * 0.46f, 0.05f, 0f),
                        new Vector3(0.04f, 0.02f, cellSize * 0.85f));
                    strip.GetComponent<MeshRenderer>().sharedMaterial =
                        CreateEmissiveMaterial(Color.black, new Color(0.8f, 0.05f, 0.05f) * 1.6f);
                }
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Ladder props
    // ─────────────────────────────────────────────────────────────

    void BuildLadders()
    {
        for (int f = 0; f < numFloors - 1; f++)
        {
            var floorGrid = _floorGrids[f];
            for (int x = 0; x < gridWidth; x++)
            for (int z = 0; z < gridLength; z++)
            {
                if (!floorGrid[x, z].hasLadderUp) continue;
                Vector3 bottomLocal = new Vector3(x * cellSize, f * floorSpacing, z * cellSize);
                Vector3 bottomWorld = transform.position + bottomLocal;
                BuildLadderProp(bottomWorld, bottomLocal, f, x, z);
            }
        }
    }

    void BuildLadderProp(Vector3 bottomWorld, Vector3 bottomLocal, int fromFloor, int gridX, int gridZ)
    {
        float height = floorSpacing;

        var root = new GameObject($"Ladder_F{fromFloor}to{fromFloor + 1}");
        root.transform.SetParent(transform);
        root.transform.localPosition = bottomLocal;

        // Vertical poles — decorative only, no collider so NavMesh bake ignores them
        var poleMat = CreateEmissiveMaterial(new Color(0.04f, 0.06f, 0.05f), new Color(0f, 1f, 0.42f) * 0.7f);
        for (int s = -1; s <= 1; s += 2)
        {
            var pole = MakePrim("Pole", PrimitiveType.Cube, root.transform,
                new Vector3(s * 0.22f, height * 0.5f, 0f), new Vector3(0.06f, height, 0.06f));
            pole.GetComponent<MeshRenderer>().sharedMaterial = poleMat;
            DestroyImmediate(pole.GetComponent<Collider>());
        }

        // Horizontal rungs — decorative only
        var rungMat   = CreateLitMaterial(new Color(0.06f, 0.08f, 0.07f), 0.7f, 0.5f);
        int rungCount = Mathf.RoundToInt(height / 0.45f);
        for (int r = 0; r < rungCount; r++)
        {
            float ry = Mathf.Lerp(0.5f, height - 0.5f, (float)r / Mathf.Max(1, rungCount - 1));
            var rung = MakePrim("Rung", PrimitiveType.Cube, root.transform,
                new Vector3(0f, ry, 0f), new Vector3(0.48f, 0.05f, 0.08f));
            rung.GetComponent<MeshRenderer>().sharedMaterial = rungMat;
            DestroyImmediate(rung.GetComponent<Collider>());
        }

        // Indicator pad at base (green = ascend) and top (amber = descend)
        BuildPad(root.transform, new Vector3(0f, 0.01f,          0f), new Color(0f, 1f, 0.42f) * 2.5f);
        BuildPad(root.transform, new Vector3(0f, height - 0.01f, 0f), new Color(1f, 0.6f, 0.1f)  * 2.0f);

        // Trigger volumes for E-key interaction — positioned at eye level (1 m above each floor)
        float targetUpY   = transform.position.y + (fromFloor + 1) * floorSpacing + 0.3f;
        float targetDownY = transform.position.y +  fromFloor      * floorSpacing + 0.3f;
        float lx = bottomWorld.x, lz = bottomWorld.z;

        PlaceLadderTrigger(new Vector3(gridX * cellSize,      fromFloor       * floorSpacing + 1.0f, gridZ * cellSize), true,  targetUpY,   lx, lz);
        PlaceLadderTrigger(new Vector3(gridX * cellSize, (fromFloor + 1) * floorSpacing + 1.0f, gridZ * cellSize), false, targetDownY, lx, lz);

        // NavMeshLink — allows enemies to path between floors via this ladder
        var link = root.AddComponent<NavMeshLink>();
        link.startPoint    = new Vector3(0f, 0.1f,          0f);
        link.endPoint      = new Vector3(0f, height - 0.1f, 0f);
        link.bidirectional = true;
        link.width         = 1.0f;
    }

    void BuildPad(Transform parent, Vector3 localPos, Color emissiveColor)
    {
        var pad = MakePrim("Pad", PrimitiveType.Cylinder, parent, localPos, new Vector3(0.9f, 0.015f, 0.9f));
        pad.GetComponent<MeshRenderer>().sharedMaterial = CreateEmissiveMaterial(Color.black, emissiveColor);
        DestroyImmediate(pad.GetComponent<Collider>());
    }

    void PlaceLadderTrigger(Vector3 localPos, bool goesUp, float targetY, float ladderX, float ladderZ)
    {
        var go = new GameObject(goesUp ? "LadderUp" : "LadderDown");
        go.transform.SetParent(transform);
        go.transform.localPosition = localPos;

        // Tall trigger box centred at eye height so FPSController raycast can detect it
        var col = go.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(cellSize * 0.35f, 2.0f, cellSize * 0.35f);

        var connector = go.AddComponent<LadderConnector>();
        connector.Configure(goesUp, targetY, ladderX, ladderZ);
    }

    // ─────────────────────────────────────────────────────────────
    //  NavMesh
    // ─────────────────────────────────────────────────────────────

    void BakeNavMesh()
    {
        var surface = GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry    = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        Debug.Log($"[MapGenerator] NavMesh baked — {numFloors} floor(s).");
    }

    public void SetPlayerTransform(Transform player) => _playerTransform = player;

    // ─────────────────────────────────────────────────────────────
    //  Geometry helpers
    // ─────────────────────────────────────────────────────────────

    void BuildWall(string name, Transform parent, Vector3 localPos, Vector3 scale)
    {
        var w = MakePrim(name, PrimitiveType.Cube, parent, localPos, scale);
        w.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;
    }

    GameObject MakePrim(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale    = scale;
        return go;
    }

    void AddAccentLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject("AccentLight");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type      = LightType.Point;
        l.color     = color;
        l.intensity = intensity;
        l.range     = range;
        l.shadows   = LightShadows.None;
    }

    Color GetColorForRoomType(RoomType type) => type switch
    {
        RoomType.COMMAND => commandColor,
        RoomType.BIOTECH => biotechColor,
        RoomType.PLASMA  => plasmaColor,
        RoomType.VOID    => voidColor,
        _                => Color.white
    };

    public bool BlackoutActive { get; set; }

    // ─────────────────────────────────────────────────────────────
    //  Fog-of-war
    // ─────────────────────────────────────────────────────────────

    void Update()
    {
        if (_playerTransform == null) return;

        for (int i = 0; i < _roomsList.Count; i++)
        {
            RoomCell cell = _roomsList[i];
            float dist   = Vector3.Distance(_playerTransform.position, cell.roomObj.transform.position);
            bool  inRoom = dist < cellSize * 1.2f;

            for (int l = 0; l < cell.lights.Count; l++)
            {
                float target = (inRoom && !BlackoutActive) ? 1.5f : 0f;
                cell.lights[l].intensity = Mathf.MoveTowards(cell.lights[l].intensity, target, Time.deltaTime * 4f);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Public queries
    // ─────────────────────────────────────────────────────────────

    public RoomCell GetCellAtWorldPos(Vector3 worldPos)
    {
        if (TryGetRoomCoord(worldPos, out RoomCoord coord))
            return GetCell(coord);

        int x = Mathf.Clamp(Mathf.RoundToInt((worldPos.x - transform.position.x) / cellSize), 0, gridWidth  - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt((worldPos.z - transform.position.z) / cellSize), 0, gridLength - 1);
        return _grid[x, z];
    }

    public bool TryGetRoomCoord(Vector3 worldPos, out RoomCoord coord)
    {
        Vector3 local = worldPos - transform.position;
        int floor = Mathf.RoundToInt(local.y / Mathf.Max(0.01f, floorSpacing));
        int x = Mathf.RoundToInt(local.x / Mathf.Max(0.01f, cellSize));
        int z = Mathf.RoundToInt(local.z / Mathf.Max(0.01f, cellSize));

        if (floor < 0 || floor >= _floorGrids.Count ||
            x < 0 || x >= gridWidth ||
            z < 0 || z >= gridLength)
        {
            coord = default;
            return false;
        }

        coord = new RoomCoord(floor, x, z);
        return true;
    }

    public RoomCell GetCell(RoomCoord coord)
    {
        int floor = Mathf.Clamp(coord.floor, 0, Mathf.Max(0, _floorGrids.Count - 1));
        int x = Mathf.Clamp(coord.x, 0, gridWidth - 1);
        int z = Mathf.Clamp(coord.z, 0, gridLength - 1);
        var grid = _floorGrids.Count > 0 ? _floorGrids[floor] : _grid;
        return grid[x, z];
    }

    public Vector3 GetRoomCenterWorld(RoomCoord coord)
    {
        return transform.position + new Vector3(coord.x * cellSize, coord.floor * floorSpacing + 0.2f, coord.z * cellSize);
    }

    public Vector3 GetStartRoomPosition() => new Vector3(0f, 0.2f, 0f);

    public RoomCoord GetStartRoomCoord() => new RoomCoord(0, 0, 0);

    public RoomCoord GetEndRoomCoord() => new RoomCoord(Mathf.Max(0, numFloors - 1), gridWidth - 1, gridLength - 1);

    public Vector3 GetEndRoomPosition()
    {
        // Extraction terminal placed on the highest floor so reaching it requires ascending
        RoomCoord end = GetEndRoomCoord();
        return new Vector3(end.x * cellSize, end.floor * floorSpacing + 0.2f, end.z * cellSize);
    }

    // ─────────────────────────────────────────────────────────────
    //  Material factories
    // ─────────────────────────────────────────────────────────────

    Material CreateLitMaterial(Color albedo, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader);
        mat.color = albedo;
        mat.SetColor("_BaseColor", albedo);
        mat.SetFloat("_Metallic",   metallic);
        mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    Material CreateEmissiveMaterial(Color albedo, Color emission)
    {
        var mat = CreateLitMaterial(albedo, 0f, 0.5f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        return mat;
    }
}
