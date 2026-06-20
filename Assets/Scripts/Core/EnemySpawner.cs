using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns temporary enemies after MapGenerator finishes building the room grid.
/// Room-type profiles give later AI classes stable placement rules to replace.
/// </summary>
public sealed class EnemySpawner : MonoBehaviour
{
    struct SpawnProfile
    {
        public readonly string name;
        public readonly PrimitiveType primitive;
        public readonly Color color;
        public readonly float chance;
        public readonly int minCount;
        public readonly int maxCount;
        public readonly float health;
        public readonly float contactDamage;
        public readonly float aggroRadius;
        public readonly Vector3 scale;

        public SpawnProfile(
            string name,
            PrimitiveType primitive,
            Color color,
            float chance,
            int minCount,
            int maxCount,
            float health,
            float contactDamage,
            float aggroRadius,
            Vector3 scale)
        {
            this.name = name;
            this.primitive = primitive;
            this.color = color;
            this.chance = chance;
            this.minCount = minCount;
            this.maxCount = maxCount;
            this.health = health;
            this.contactDamage = contactDamage;
            this.aggroRadius = aggroRadius;
            this.scale = scale;
        }
    }

    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] Transform enemyRoot;
    [SerializeField] int spawnSeedOffset = 7117;
    [SerializeField] float roomJitter = 0.65f;

    readonly List<GameObject> spawnedEnemies = new List<GameObject>();
    MapGenerator.RoomCell[,] lastSpawnedGrid;

    public int SpawnedCount => spawnedEnemies.Count;

    void OnEnable()
    {
        BindMapGenerator();
    }

    void Start()
    {
        BindMapGenerator();

        if (mapGenerator != null && mapGenerator.Grid != null)
            SpawnFromGrid(mapGenerator.Grid);
    }

    void OnDisable()
    {
        if (mapGenerator != null)
            mapGenerator.OnMapGenerated -= SpawnFromGrid;
    }

    void BindMapGenerator()
    {
        if (mapGenerator == null)
            mapGenerator = FindFirstObjectByType<MapGenerator>();

        if (mapGenerator == null)
            return;

        mapGenerator.OnMapGenerated -= SpawnFromGrid;
        mapGenerator.OnMapGenerated += SpawnFromGrid;
    }

    void SpawnFromGrid(MapGenerator.RoomCell[,] grid)
    {
        if (grid == null)
            return;

        if (ReferenceEquals(grid, lastSpawnedGrid) && spawnedEnemies.Count > 0)
            return;

        lastSpawnedGrid = grid;
        ClearSpawned();
        EnsureEnemyRoot();

        int width = grid.GetLength(0);
        int length = grid.GetLength(1);
        var rng = new System.Random(mapGenerator != null ? mapGenerator.GetInstanceID() + spawnSeedOffset : spawnSeedOffset);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < length; z++)
            {
                if (IsStartOrEnd(x, z, width, length))
                    continue;

                MapGenerator.RoomCell cell = grid[x, z];
                SpawnProfile profile = GetProfile(cell.type);
                if (rng.NextDouble() > profile.chance)
                    continue;

                int count = profile.minCount == profile.maxCount
                    ? profile.minCount
                    : rng.Next(profile.minCount, profile.maxCount + 1);

                for (int i = 0; i < count; i++)
                    SpawnCybersnail(cell, profile, i, rng);
            }
        }

        Debug.Log($"[EnemySpawner] Spawned {spawnedEnemies.Count} cybersnails.");
    }

    void ClearSpawned()
    {
        for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
        {
            if (spawnedEnemies[i] == null)
                continue;

            if (Application.isPlaying)
                Destroy(spawnedEnemies[i]);
            else
                DestroyImmediate(spawnedEnemies[i]);
        }

        spawnedEnemies.Clear();
    }

    void SpawnCybersnail(
        MapGenerator.RoomCell cell,
        SpawnProfile profile,
        int index,
        System.Random rng)
    {
        Vector3 pos = GetRoomSpawnPosition(cell, index, rng);
        var enemyGO = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemyGO.name = $"Cybersnail_{cell.x}_{cell.z}_{index + 1}";
        enemyGO.transform.SetParent(enemyRoot, true);
        enemyGO.transform.position = pos;
        enemyGO.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        enemyGO.transform.localScale = profile.scale;

        var renderer = enemyGO.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = CreateEnemyMaterial(profile.color);

        AddCybersnailDorsalStrip(enemyGO.transform, profile.color);

        var lightGO = new GameObject("AggroLight");
        lightGO.transform.SetParent(enemyGO.transform, false);
        lightGO.transform.localPosition = Vector3.up * 0.55f;
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = profile.color;
        light.range = profile.aggroRadius;
        light.intensity = 0.45f;
        light.shadows = LightShadows.None;

        var enemy = enemyGO.AddComponent<CybersnailAI>();
        enemy.Configure(
            cell.x,
            cell.z,
            cell.type,
            profile.health,
            profile.contactDamage,
            profile.aggroRadius,
            profile.color);

        spawnedEnemies.Add(enemyGO);
    }

    static void AddCybersnailDorsalStrip(Transform parent, Color glowColor)
    {
        var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = "CircuitDorsalStrip";
        strip.transform.SetParent(parent, false);
        strip.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        strip.transform.localScale = new Vector3(0.12f, 0.04f, 0.9f);

        var collider = strip.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);

        var renderer = strip.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = CreateEnemyMaterial(glowColor * 1.3f);
    }

    Vector3 GetRoomSpawnPosition(MapGenerator.RoomCell cell, int index, System.Random rng)
    {
        float cellSize = mapGenerator != null ? mapGenerator.CellSize : 3f;
        float jitterLimit = Mathf.Min(roomJitter, cellSize * 0.32f);
        float jx = RandomRange(rng, -jitterLimit, jitterLimit);
        float jz = RandomRange(rng, -jitterLimit, jitterLimit);

        if (index > 0)
        {
            float angle = index * 2.4f;
            jx += Mathf.Cos(angle) * 0.45f;
            jz += Mathf.Sin(angle) * 0.45f;
        }

        Vector3 origin = mapGenerator != null ? mapGenerator.transform.position : Vector3.zero;
        return origin + new Vector3(cell.x * cellSize + jx, 0.45f, cell.z * cellSize + jz);
    }

    void EnsureEnemyRoot()
    {
        if (enemyRoot != null)
            return;

        var rootGO = new GameObject("Enemies");
        rootGO.transform.SetParent(transform, false);
        enemyRoot = rootGO.transform;
    }

    static bool IsStartOrEnd(int x, int z, int width, int length)
    {
        return (x == 0 && z == 0) || (x == width - 1 && z == length - 1);
    }

    static float RandomRange(System.Random rng, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)rng.NextDouble());
    }

    static SpawnProfile GetProfile(MapGenerator.RoomType type)
    {
        switch (type)
        {
            case MapGenerator.RoomType.BIOTECH:
                return new SpawnProfile(
                    "Cybersnail_Bio",
                    PrimitiveType.Capsule,
                    new Color(0f, 1f, 0.42f, 1f),
                    0.58f,
                    1,
                    2,
                    2f,
                    20f,
                    3.0f,
                    new Vector3(0.42f, 0.30f, 0.42f));

            case MapGenerator.RoomType.PLASMA:
                return new SpawnProfile(
                    "Cybersnail_Plasma",
                    PrimitiveType.Capsule,
                    new Color(1f, 0.55f, 0.05f, 1f),
                    0.46f,
                    1,
                    1,
                    2f,
                    20f,
                    3.2f,
                    new Vector3(0.46f, 0.32f, 0.46f));

            case MapGenerator.RoomType.VOID:
                return new SpawnProfile(
                    "Cybersnail_Void",
                    PrimitiveType.Capsule,
                    new Color(0.72f, 0f, 1f, 1f),
                    0.38f,
                    1,
                    1,
                    2f,
                    20f,
                    3.0f,
                    new Vector3(0.38f, 0.30f, 0.38f));

            default:
                return new SpawnProfile(
                    "Cybersnail_Command",
                    PrimitiveType.Capsule,
                    new Color(0f, 0.86f, 1f, 1f),
                    0.30f,
                    1,
                    1,
                    2f,
                    20f,
                    2.8f,
                    new Vector3(0.40f, 0.30f, 0.40f));
        }
    }

    static Material CreateEnemyMaterial(Color glowColor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var mat = new Material(shader);
        Color albedo = Color.Lerp(Color.black, glowColor, 0.24f);
        mat.color = albedo;
        mat.SetColor("_BaseColor", albedo);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", glowColor * 0.65f);
        mat.SetFloat("_Metallic", 0.2f);
        mat.SetFloat("_Smoothness", 0.55f);
        return mat;
    }
}
