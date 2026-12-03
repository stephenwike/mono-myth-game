using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A stable floor to build on (docs/HOMES.md, Foundations). One grid cell of level floor at a
/// floor height (a terrain level). The rules for uneven ground:
///   - Joined foundations share one floor height: a new one next to an existing floor takes
///     its height, so a house's floor is always level.
///   - A foundation can bridge ground up to MaxFill levels (one step, 0.5 m) BELOW its floor:
///     a plinth fills the gap. It stays walkable.
///   - It can't go where the ground is HIGHER than the floor, or further below it: reshape the
///     ground with Loam first (Dig / Heap now; a Smooth ability later makes this easy).
///   - A first foundation (nothing next to it) sits at the ground's level; while placing, the
///     mouse wheel / Page Up raises it one step for a raised floor.
/// Walls, doors and beds need a foundation under them; a house's floor must be foundation, all
/// at one height. Workshops, chests, dens and cots can stand on a foundation or bare ground.
/// Loam can't dig or heap under a foundation (it's in the way).
/// </summary>
public class Foundation : Interactable
{
    public static readonly List<Foundation> All = new List<Foundation>();
    static readonly Dictionary<Vector2Int, Foundation> byCell = new Dictionary<Vector2Int, Foundation>();

    public const int MaxFill = 1;
    public const float Thickness = 0.08f;
    public static readonly (string res, int count)[] Cost = { (Res.Stone, 1) };

    public Vector2Int Cell { get; private set; }
    /// <summary>The floor height, as a terrain level.</summary>
    public int Floor { get; private set; }
    public float TopY => Floor * TerrainGrid.LevelHeight + Thickness;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); byCell.Clear(); }

    public static Foundation At(Vector2Int cell) => byCell.TryGetValue(cell, out var f) && f != null ? f : null;

    /// <summary>Where things built on this cell stand: the foundation's top, or the ground.</summary>
    public static Vector3 Surface(TerrainGrid grid, Vector2Int cell)
    {
        var top = grid.CellTop(cell);
        var f = At(cell);
        if (f != null) top.y = f.TopY;
        return top;
    }

    static readonly Vector2Int[] Dirs4 = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    /// <summary>
    /// The floor height a new foundation here would have: a neighbouring floor's (the one that
    /// fits this ground best), else the ground's level plus `raise`.
    /// </summary>
    public static int FloorFor(TerrainGrid grid, Vector2Int cell, int raise)
    {
        int ground = grid.LevelOf(cell);
        int best = int.MinValue;
        foreach (var d in Dirs4)
        {
            var n = At(cell + d);
            if (n == null) continue;
            // Prefer a neighbouring floor this ground can actually take
            bool fits = ground <= n.Floor && n.Floor - ground <= MaxFill;
            if (best == int.MinValue || (fits && !Fits(ground, best))) best = n.Floor;
        }
        return best != int.MinValue ? best : ground + Mathf.Clamp(raise, 0, MaxFill);
    }

    static bool Fits(int ground, int floor) => ground <= floor && floor - ground <= MaxFill;

    /// <summary>Why a foundation at this floor height can't go here (null if it can).</summary>
    public static string Problem(TerrainGrid grid, Vector2Int cell, int floor)
    {
        if (!grid.Exists(cell)) return "No ground there.";
        if (!grid.Claimed(cell)) return "Outside your domain.";
        if (grid.HasWater(cell)) return "Can't lay a foundation in water.";
        if (At(cell) != null) return "There's already a foundation here.";
        if (HomePiece.At(cell) != null) return "Something's already built there.";
        int ground = grid.LevelOf(cell);
        if (ground > floor) return "The ground is higher than the floor: dig it down with Loam first.";
        if (floor - ground > MaxFill) return "The ground drops too far below the floor (more than one step): heap it up with Loam first.";
        return null;
    }

    // ------------------------------------------------------------ making

    public static Foundation Create(TerrainGrid grid, Vector2Int cell, int floor)
    {
        float groundY = grid.CellTop(cell).y;
        float topY = floor * TerrainGrid.LevelHeight + Thickness;
        float h = Mathf.Max(0.05f, topY - groundY);
        var p = grid.CellCenter(cell);
        bool raised = floor > grid.LevelOf(cell);
        var color = raised ? new Color(0.55f, 0.52f, 0.5f) : new Color(0.66f, 0.62f, 0.56f);
        var go = Shapes.Make(PrimitiveType.Cube, "Foundation", new Vector3(p.x, groundY + h * 0.5f, p.z), new Vector3(1f, h, 1f), color);
        var f = go.AddComponent<Foundation>();
        f.Cell = cell;
        f.Floor = floor;
        byCell[cell] = f;
        Houses.MarkDirty();
        Codex.Unlock("foundations");
        return f;
    }

    void OnEnable() => All.Add(this);
    void OnDisable()
    {
        All.Remove(this);
        if (byCell.TryGetValue(Cell, out var f) && f == this) byCell.Remove(Cell);
    }
    void OnDestroy() => Houses.MarkDirty();

    // ------------------------------------------------------------ player (only while building)

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        if (!BuildMode.Building) return null;
        return $"Foundation (floor height {Floor})";
    }

    public override void Interact(Glimmer active) { }

    public override string GetSecondaryPrompt(Glimmer active, out bool canUse)
    {
        canUse = BuildMode.Building;
        if (!canUse) return null;
        if (HomePiece.At(Cell) != null || StandsOnIt()) { canUse = false; return "Take what's on it off first"; }
        return "[X] Take the foundation up (get back 1 Stone)";
    }

    public override void InteractSecondary(Glimmer active)
    {
        if (!BuildMode.Building || HomePiece.At(Cell) != null || StandsOnIt()) return;
        Inventory.Instance?.Add(Res.Stone, 1);
        Fx.Burst(transform.position, new Color(0.7f, 0.65f, 0.6f), 16);
        Destroy(gameObject);
    }

    /// <summary>Is a station (workshop, chest, den...) standing on this cell?</summary>
    bool StandsOnIt()
    {
        var grid = TerrainGrid.Instance;
        if (grid == null) return false;
        foreach (var s in Station.All) if (s != null && grid.WorldToCell(s.transform.position) == Cell) return true;
        foreach (var d in Den.All) if (d != null && grid.WorldToCell(d.transform.position) == Cell) return true;
        return false;
    }
}
