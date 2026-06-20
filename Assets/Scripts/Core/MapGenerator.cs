using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public sealed class MapGenerator : MonoBehaviour
{
    public enum RoomType
    {
        COMMAND,  // Cyan
        BIOTECH,  // Green
        PLASMA,   // Orange
        VOID      // Purple
    }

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
        public GameObject roomObj;
        public List<Light> lights;
    }

    [Header("Generator Settings")]
    [SerializeField] int gridWidth = 9;
    [SerializeField] int gridLength = 9;
    [SerializeField] float cellSize = 6f;
    [SerializeField] float wallHeight = 3.5f;
    [SerializeField] int seed = 42;

    [Header("Bioluminescent Colors")]
    [SerializeField] Color commandColor = new Color(0f, 0.86f, 1f);
    [SerializeField] Color biotechColor = new Color(0f, 1f, 0.42f);
    [SerializeField] Color plasmaColor = new Color(1f, 0.55f, 0.05f);
    [SerializeField] Color voidColor = new Color(0.72f, 0f, 1f);

    [Header("Materials")]
    [SerializeField] Material wallMaterial;
    [SerializeField] Material floorMaterial;

    private RoomCell[,] _grid;
    private Transform _playerTransform;
    private List<RoomCell> _roomsList = new List<RoomCell>();

    public event System.Action<RoomCell[,]> OnMapGenerated;
    public RoomCell[,] Grid      => _grid;
    public int         GridWidth  => gridWidth;
    public int         GridLength => gridLength;
    public float       CellSize   => cellSize;

    void Start()
    {
        // Fallbacks for materials if not assigned
        if (wallMaterial == null)
            wallMaterial = CreateLitMaterial(new Color(0.04f, 0.04f, 0.05f), 0.7f, 0.3f);
        if (floorMaterial == null)
            floorMaterial = CreateLitMaterial(new Color(0.02f, 0.02f, 0.025f), 0.5f, 0.2f);
    }

    public void Generate(int levelSeed, Transform player)
    {
        seed = levelSeed;
        _playerTransform = player;
        Random.InitState(seed);

        // Clear existing generated rooms if any
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
        _roomsList.Clear();

        InitializeGrid();
        GenerateDFS(0, 0);
        Build3DRepresentation();
    }

    void InitializeGrid()
    {
        _grid = new RoomCell[gridWidth, gridLength];
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridLength; z++)
            {
                _grid[x, z] = new RoomCell
                {
                    x = x,
                    z = z,
                    visited = false,
                    wallNorth = true,
                    wallSouth = true,
                    wallEast = true,
                    wallWest = true,
                    type = (RoomType)Random.Range(0, 4),
                    lights = new List<Light>()
                };
            }
        }
    }

    void GenerateDFS(int startX, int startZ)
    {
        Stack<RoomCell> stack = new Stack<RoomCell>();
        _grid[startX, startZ].visited = true;
        stack.Push(_grid[startX, startZ]);

        while (stack.Count > 0)
        {
            RoomCell current = stack.Peek();
            List<RoomCell> neighbors = GetUnvisitedNeighbors(current.x, current.z);

            if (neighbors.Count > 0)
            {
                RoomCell chosen = neighbors[Random.Range(0, neighbors.Count)];
                RemoveWalls(current.x, current.z, chosen.x, chosen.z);
                _grid[chosen.x, chosen.z].visited = true;
                stack.Push(_grid[chosen.x, chosen.z]);
            }
            else
            {
                stack.Pop();
            }
        }
    }

    List<RoomCell> GetUnvisitedNeighbors(int x, int z)
    {
        List<RoomCell> list = new List<RoomCell>();
        if (x > 0 && !_grid[x - 1, z].visited) list.Add(_grid[x - 1, z]);
        if (x < gridWidth - 1 && !_grid[x + 1, z].visited) list.Add(_grid[x + 1, z]);
        if (z > 0 && !_grid[x, z - 1].visited) list.Add(_grid[x, z - 1]);
        if (z < gridLength - 1 && !_grid[x, z + 1].visited) list.Add(_grid[x, z + 1]);
        return list;
    }

    void RemoveWalls(int x1, int z1, int x2, int z2)
    {
        if (x1 == x2)
        {
            if (z1 < z2)
            {
                _grid[x1, z1].wallNorth = false;
                _grid[x2, z2].wallSouth = false;
            }
            else
            {
                _grid[x1, z1].wallSouth = false;
                _grid[x2, z2].wallNorth = false;
            }
        }
        else if (z1 == z2)
        {
            if (x1 < x2)
            {
                _grid[x1, z1].wallEast = false;
                _grid[x2, z2].wallWest = false;
            }
            else
            {
                _grid[x1, z1].wallWest = false;
                _grid[x2, z2].wallEast = false;
            }
        }
    }

    void Build3DRepresentation()
    {
        for (int x = 0; x < gridWidth; x++)
        {
            for (int z = 0; z < gridLength; z++)
            {
                RoomCell cell = _grid[x, z];
                GameObject roomObj = new GameObject($"Room_{x}_{z}");
                roomObj.transform.SetParent(transform);
                roomObj.transform.localPosition = new Vector3(x * cellSize, 0f, z * cellSize);
                cell.roomObj = roomObj;

                // Build floor
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "Floor";
                floor.transform.SetParent(roomObj.transform, false);
                floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(cellSize, 0.1f, cellSize);
                floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;

                // Build ceiling
                GameObject ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ceiling.name = "Ceiling";
                ceiling.transform.SetParent(roomObj.transform, false);
                ceiling.transform.localPosition = new Vector3(0f, wallHeight + 0.05f, 0f);
                ceiling.transform.localScale = new Vector3(cellSize, 0.1f, cellSize);
                ceiling.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;

                // Build walls
                float halfSize = cellSize * 0.5f;
                float wallThickness = 0.15f;

                if (cell.wallNorth)
                {
                    BuildWall("Wall_North", roomObj.transform, new Vector3(0f, wallHeight * 0.5f, halfSize), new Vector3(cellSize, wallHeight, wallThickness));
                }
                if (cell.wallSouth)
                {
                    BuildWall("Wall_South", roomObj.transform, new Vector3(0f, wallHeight * 0.5f, -halfSize), new Vector3(cellSize, wallHeight, wallThickness));
                }
                if (cell.wallEast)
                {
                    BuildWall("Wall_East", roomObj.transform, new Vector3(halfSize, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, cellSize));
                }
                if (cell.wallWest)
                {
                    BuildWall("Wall_West", roomObj.transform, new Vector3(-halfSize, wallHeight * 0.5f, 0f), new Vector3(wallThickness, wallHeight, cellSize));
                }

                // Add bioluminescent light and glowing decals
                Color glowColor = GetColorForRoomType(cell.type);
                GameObject lightGO = new GameObject("BiolumLight");
                lightGO.transform.SetParent(roomObj.transform, false);
                lightGO.transform.localPosition = new Vector3(0f, wallHeight - 0.2f, 0f);
                
                Light light = lightGO.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = glowColor;
                light.range = cellSize * 1.8f;
                light.intensity = 0f; // Start off for fog-of-war
                cell.lights.Add(light);

                // Add visual light bulb/emitter source
                GameObject emitter = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                emitter.name = "LightEmitter";
                emitter.transform.SetParent(roomObj.transform, false);
                emitter.transform.localPosition = new Vector3(0f, wallHeight - 0.05f, 0f);
                emitter.transform.localScale = new Vector3(0.2f, 0.08f, 0.2f);
                
                Material emitterMat = CreateEmissiveMaterial(new Color(0.05f, 0.05f, 0.05f), glowColor * 1.5f);
                emitter.GetComponent<MeshRenderer>().sharedMaterial = emitterMat;

                _grid[x, z] = cell;
                _roomsList.Add(cell);
            }
        }

        BakeNavMesh();
        OnMapGenerated?.Invoke(_grid);
    }

    void BakeNavMesh()
    {
        var surface = GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = gameObject.AddComponent<NavMeshSurface>();

        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry    = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        Debug.Log("[MapGenerator] NavMesh baked over dungeon geometry.");
    }

    public void SetPlayerTransform(Transform player) => _playerTransform = player;

    void BuildWall(string name, Transform parent, Vector3 localPos, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.GetComponent<MeshRenderer>().sharedMaterial = wallMaterial;
    }

    Color GetColorForRoomType(RoomType type)
    {
        switch (type)
        {
            case RoomType.COMMAND: return commandColor;
            case RoomType.BIOTECH: return biotechColor;
            case RoomType.PLASMA:  return plasmaColor;
            case RoomType.VOID:    return voidColor;
            default:               return Color.white;
        }
    }

    void Update()
    {
        if (_playerTransform == null) return;

        // Perform Fog-of-War updates based on player distance to room centers
        for (int i = 0; i < _roomsList.Count; i++)
        {
            RoomCell cell = _roomsList[i];
            float dist = Vector3.Distance(_playerTransform.position, cell.roomObj.transform.position);

            // Turn lights on if player is close, else fade/turn off
            bool inRoom = dist < (cellSize * 1.2f);
            for (int l = 0; l < cell.lights.Count; l++)
            {
                float targetIntensity = inRoom ? 1.5f : 0f;
                cell.lights[l].intensity = Mathf.MoveTowards(cell.lights[l].intensity, targetIntensity, Time.deltaTime * 4f);
            }
        }
    }

    public RoomCell GetCellAtWorldPos(Vector3 worldPos)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt(worldPos.x / cellSize), 0, gridWidth - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt(worldPos.z / cellSize), 0, gridLength - 1);
        return _grid[x, z];
    }

    public Vector3 GetStartRoomPosition()
    {
        return new Vector3(0f, 0.2f, 0f);
    }

    public Vector3 GetEndRoomPosition()
    {
        return new Vector3((gridWidth - 1) * cellSize, 0.2f, (gridLength - 1) * cellSize);
    }

    Material CreateLitMaterial(Color albedo, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = albedo;
        mat.SetColor("_BaseColor", albedo);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        return mat;
    }

    Material CreateEmissiveMaterial(Color albedo, Color emission)
    {
        Material mat = CreateLitMaterial(albedo, 0f, 0.5f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        return mat;
    }
}
