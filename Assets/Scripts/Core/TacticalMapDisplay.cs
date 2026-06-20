using UnityEngine;

/// <summary>
/// Renders a 2D holographic minimap on the command table surface.
/// Subscribes to MapGenerator.OnMapGenerated and creates one colored Quad per cell.
/// Supports fog-of-war reveal and targeting highlight.
/// </summary>
public sealed class TacticalMapDisplay : MonoBehaviour
{
    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] Vector2 displaySize = new Vector2(0.76f, 0.76f);
    [SerializeField] float   tilePadding = 0.0015f;

    static readonly Color CommandColor = new Color(0f,    0.86f, 1f);
    static readonly Color BiotechColor = new Color(0f,    1f,    0.42f);
    static readonly Color PlasmaColor  = new Color(1f,    0.55f, 0.05f);
    static readonly Color VoidColor    = new Color(0.72f, 0f,    1f);
    static readonly Color GridLine     = new Color(0f,    1f,    0.53f, 0.06f);

    private MeshRenderer[,] _tiles;
    private MapGenerator.RoomCell[,] _grid;
    private int _w, _l;

    void Awake()
    {
        if (mapGenerator != null)
            mapGenerator.OnMapGenerated += BuildDisplay;
    }

    void OnDestroy()
    {
        if (mapGenerator != null)
            mapGenerator.OnMapGenerated -= BuildDisplay;
    }

    void BuildDisplay(MapGenerator.RoomCell[,] grid)
    {
        // Tear down previous display
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        _grid = grid;
        _w    = grid.GetLength(0);
        _l    = grid.GetLength(1);
        _tiles = new MeshRenderer[_w, _l];

        float tileW = displaySize.x / _w;
        float tileH = displaySize.y / _l;

        for (int x = 0; x < _w; x++)
        {
            for (int z = 0; z < _l; z++)
            {
                var tile = GameObject.CreatePrimitive(PrimitiveType.Quad);
                tile.name = $"Tile_{x}_{z}";
                Destroy(tile.GetComponent<Collider>());
                tile.transform.SetParent(transform, false);
                tile.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tile.transform.localPosition = new Vector3(
                    (x - _w * 0.5f + 0.5f) * tileW,
                    0.002f,
                    (z - _l * 0.5f + 0.5f) * tileH);
                tile.transform.localScale = new Vector3(tileW - tilePadding, tileH - tilePadding, 1f);

                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = Color.black;
                tile.GetComponent<MeshRenderer>().sharedMaterial = mat;
                _tiles[x, z] = tile.GetComponent<MeshRenderer>();

                // Tag tiles with a TileCollider so OrderController can raycast them
                var col = tile.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 0.05f, 1f);
                var tag = tile.AddComponent<MapTile>();
                tag.GridX = x;
                tag.GridZ = z;
            }
        }

        // Always reveal the start room (0,0)
        RevealCell(0, 0);

        // Spawn mini holographic terminal at cell (0,0)
        Vector3 startWorldPos = GetWorldPosForCell(0, 0);
        var holoTerminal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        holoTerminal.name = "HoloExtractionTerminal";
        Destroy(holoTerminal.GetComponent<Collider>());
        holoTerminal.transform.SetParent(transform, true);
        holoTerminal.transform.position = startWorldPos + Vector3.up * 0.02f;
        holoTerminal.transform.localScale = new Vector3(0.018f, 0.015f, 0.018f);

        var holoMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        holoMat.color = new Color(0f, 1f, 0.53f, 0.8f);
        holoTerminal.GetComponent<MeshRenderer>().sharedMaterial = holoMat;

        var lightGO = new GameObject("TerminalLight");
        lightGO.transform.SetParent(holoTerminal.transform, false);
        lightGO.transform.localPosition = Vector3.up * 0.5f;
        var tLight = lightGO.AddComponent<Light>();
        tLight.type = LightType.Point;
        tLight.color = new Color(0f, 1f, 0.53f);
        tLight.intensity = 0.5f;
        tLight.range = 0.15f;

        // Border glow quad around the whole display
        var border = GameObject.CreatePrimitive(PrimitiveType.Quad);
        border.name = "DisplayBorder";
        Destroy(border.GetComponent<Collider>());
        border.transform.SetParent(transform, false);
        border.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        border.transform.localPosition = new Vector3(0f, 0.001f, 0f);
        border.transform.localScale    = new Vector3(displaySize.x + 0.01f, displaySize.y + 0.01f, 1f);
        var borderMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        borderMat.color = GridLine;
        border.GetComponent<MeshRenderer>().sharedMaterial = borderMat;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void RevealCell(int x, int z)
    {
        if (!IsValid(x, z)) return;
        if (GameSceneManager.Instance != null)
        {
            GameSceneManager.Instance.ReportRoomExplored(x, z);
        }
        var mat  = _tiles[x, z].sharedMaterial;
        Color c  = RoomColor(_grid[x, z].type);
        mat.color = c * 0.55f;

        // Reveal neighbours at half brightness (explored-adjacency)
        RevealNeighbour(x + 1, z); RevealNeighbour(x - 1, z);
        RevealNeighbour(x, z + 1); RevealNeighbour(x, z - 1);
    }

    void RevealNeighbour(int x, int z)
    {
        if (!IsValid(x, z)) return;
        var mat = _tiles[x, z].sharedMaterial;
        if (mat.color == Color.black)
            mat.color = RoomColor(_grid[x, z].type) * 0.18f;
    }

    public void HighlightCell(int x, int z, bool on)
    {
        if (!IsValid(x, z)) return;
        var mat = _tiles[x, z].sharedMaterial;
        if (on)
            mat.color = Color.white * 0.75f;
        else
            mat.color = RoomColor(_grid[x, z].type) * 0.55f;
    }

    public Vector3 GetWorldPosForCell(int x, int z)
    {
        if (_grid == null) return transform.position;
        float tileW = displaySize.x / _w;
        float tileH = displaySize.y / _l;
        return transform.TransformPoint(new Vector3(
            (x - _w * 0.5f + 0.5f) * tileW,
            0.05f,
            (z - _l * 0.5f + 0.5f) * tileH));
    }

    // ── Internal helpers ─────────────────────────────────────────────────────

    bool IsValid(int x, int z) => _tiles != null && x >= 0 && x < _w && z >= 0 && z < _l;

    static Color RoomColor(MapGenerator.RoomType type)
    {
        switch (type)
        {
            case MapGenerator.RoomType.COMMAND: return CommandColor;
            case MapGenerator.RoomType.BIOTECH:  return BiotechColor;
            case MapGenerator.RoomType.PLASMA:   return PlasmaColor;
            case MapGenerator.RoomType.VOID:     return VoidColor;
            default:                             return Color.white;
        }
    }
}
