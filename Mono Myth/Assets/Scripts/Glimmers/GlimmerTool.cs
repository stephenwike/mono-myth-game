using System.Collections.Generic;
using UnityEngine;

/// <summary>Everything a tool needs to know about where it's being used.</summary>
public struct ToolContext
{
    public Glimmer glimmer;
    public TerrainGrid grid;
    public Vector2Int cell;       // the targeted cell (in front of the player)
    public Vector2Int playerCell; // the cell the player stands on
}

/// <summary>
/// A Glimmer's Field face: a world-shaping tool usable anywhere in claimed land.
/// Check() is called every frame to color the target cursor, so keep it side-effect free.
/// </summary>
[System.Serializable]
public abstract class GlimmerTool
{
    public string name;
    public string description;
    public int unlockLevel = 1;

    /// <summary>Can the tool be used here? If not, `reason` says why (shown to the player).</summary>
    public abstract bool Check(ToolContext ctx, out string reason);
    public abstract void Apply(ToolContext ctx);

    // ---- shared helpers for terrain-shaping tools ----

    protected static IEnumerable<Vector2Int> Area(Vector2Int center, int radius)
    {
        for (int dx = -radius; dx <= radius; dx++)
            for (int dz = -radius; dz <= radius; dz++)
                yield return center + new Vector2Int(dx, dz);
    }

    // ---- resources (no Inventory in the scene = building is free) ----

    protected static bool HasEarth(int amount) => Inventory.Instance == null || Inventory.Instance.Earth >= amount;
    protected static bool SpendEarth(int amount) => Inventory.Instance == null || Inventory.Instance.TrySpendEarth(amount);

    protected static bool CanReshape(TerrainGrid grid, Vector2Int c, int delta, ref string reason)
    {
        if (!grid.Exists(c)) { reason = "No ground there."; return false; }
        if (!grid.Claimed(c)) { reason = "Beyond your claim. Manifest more of the world first."; return false; }
        int next = grid.LevelOf(c) + delta;
        if (next < TerrainGrid.MinLevel) { reason = "Bedrock. Can't dig any deeper."; return false; }
        if (next > TerrainGrid.MaxLevel) { reason = "Can't heap any higher."; return false; }
        if (grid.IsBlocked(c, out string blocked)) { reason = blocked; return false; }
        return true;
    }
}
