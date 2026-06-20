using UnityEngine;

/// <summary>
/// Marker component placed on each tile quad by TacticalMapDisplay.
/// Lets OrderController identify which grid cell was clicked via Physics.Raycast.
/// </summary>
public sealed class MapTile : MonoBehaviour
{
    public int GridX { get; set; }
    public int GridZ { get; set; }
}
