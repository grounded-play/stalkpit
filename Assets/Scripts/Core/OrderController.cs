using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Manages the commander's click-flow: select crew token → click tile → token moves.
/// Uses center-screen Physics.Raycast (compatible with cursor-free desktop mode).
/// </summary>
public sealed class OrderController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] TacticalMapDisplay tacticalDisplay;
    [SerializeField] TextMeshProUGUI    statusText;
    [SerializeField] Camera             commandCamera;

    [Header("Interaction")]
    [SerializeField] float  rayDistance = 8f;
    [SerializeField] LayerMask interactMask = ~0;

    enum State { Idle, TokenSelected }

    private State      _state;
    private CrewToken  _selected;
    private CrewToken[] _allTokens;
    private int        _highlightX = -1, _highlightZ = -1;

    void Start()
    {
        _allTokens = GetComponentsInChildren<CrewToken>(true);
        if (commandCamera == null)
            commandCamera = Camera.main;

        SetStatus("SELECT OPERATIVE");
    }

    void Update()
    {
        if (commandCamera == null) return;

        // Ray from camera center (works with both locked and free cursor)
        bool useCenterRay = (Cursor.lockState == CursorLockMode.Locked);
        Ray ray = useCenterRay
            ? new Ray(commandCamera.transform.position, commandCamera.transform.forward)
            : commandCamera.ScreenPointToRay(Mouse.current.position.ReadValue());

        // Clear previous hover highlight
        if (_highlightX >= 0)
        {
            tacticalDisplay?.HighlightCell(_highlightX, _highlightZ, false);
            _highlightX = -1;
        }

        if (!Physics.Raycast(ray, out RaycastHit hit, rayDistance, interactMask)) return;

        // Hover over tile in TokenSelected state
        if (_state == State.TokenSelected)
        {
            var tile = hit.collider.GetComponent<MapTile>();
            if (tile != null)
            {
                _highlightX = tile.GridX;
                _highlightZ = tile.GridZ;
                tacticalDisplay?.HighlightCell(_highlightX, _highlightZ, true);
            }
        }

        if (!WasClicked()) return;

        // Click on crew token
        var token = hit.collider.GetComponentInParent<CrewToken>();
        if (token != null)
        {
            SelectToken(token);
            return;
        }

        // Click on map tile (with a token selected)
        if (_state == State.TokenSelected)
        {
            var mapTile = hit.collider.GetComponent<MapTile>();
            if (mapTile != null)
            {
                IssueOrder(mapTile.GridX, mapTile.GridZ);
            }
        }
    }

    // ── Interaction handlers ──────────────────────────────────────────────────

    void SelectToken(CrewToken token)
    {
        if (_selected != null && _selected != token)
            _selected.Deselect();

        _selected = token;
        _selected.Select();
        _state = State.TokenSelected;
        SetStatus($"OPERATIVE: {token.Type.ToString().ToUpper()}\nSELECT TARGET TILE");

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIClick();
    }

    void IssueOrder(int gridX, int gridZ)
    {
        if (_selected == null || tacticalDisplay == null) return;

        _selected.GridX = gridX;
        _selected.GridZ = gridZ;

        Vector3 worldPos = tacticalDisplay.GetWorldPosForCell(gridX, gridZ);
        _selected.OrderMoveTo(worldPos);

        tacticalDisplay.RevealCell(gridX, gridZ);

        SetStatus($"ORDER ISSUED → {_selected.Type.ToString().ToUpper()}\nMOVING TO [{gridX},{gridZ}]");

        _selected.Deselect();
        _selected = null;
        _state    = State.Idle;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIClick();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    void SetStatus(string msg)
    {
        if (statusText != null)
            statusText.text = msg;
    }

    static bool WasClicked()
    {
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

        // Keyboard E as alternate interact key
        var kb = Keyboard.current;
        return kb != null && kb.eKey.wasPressedThisFrame;
    }
}
