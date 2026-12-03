using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds houses (docs/HOMES.md). A house is a room: floor cells closed in on every side
/// (north, south, east, west) by walls or doors, with at least one door, every floor cell a
/// foundation at one floor height, and no bigger than MaxRoomCells. When a room closes, it gets a roof (hidden while you're
/// inside, so you can see in). Beds only work inside a room.
///
/// Templates (a Hut, a Cottage) are just a batch of the same pieces, so a house built from a
/// template can be changed piece by piece afterwards.
/// </summary>
public static class Houses
{
    public const int MaxRoomCells = 40;

    public class Room
    {
        public HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
        public GameObject roof;
    }

    public static readonly List<Room> Rooms = new List<Room>();
    static bool dirty;
    static int knownRooms;
    /// <summary>Set while loading a save: rebuilt houses don't announce themselves.</summary>
    public static bool Quiet;
    /// <summary>A closed-in space that isn't a house yet, and why (for prompts). Null if none.</summary>
    public static string AlmostProblem { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Rooms.Clear(); dirty = false; knownRooms = 0; }

    public static void MarkDirty()
    {
        dirty = true;
        HouseWatcher.Ensure();
    }

    public static Room RoomOf(Vector2Int cell)
    {
        Refresh();
        foreach (var r in Rooms) if (r.cells.Contains(cell)) return r;
        return null;
    }

    /// <summary>Is this (wall) cell next to a room's floor?</summary>
    public static bool TouchesRoom(Vector2Int cell)
    {
        Refresh();
        foreach (var r in Rooms)
            foreach (var d in Dirs4)
                if (r.cells.Contains(cell + d)) return true;
        return false;
    }

    /// <summary>A new level: forget the last one's rooms.</summary>
    public static void Reset()
    {
        Rooms.Clear();
        knownRooms = 0;
        dirty = true;
    }

    static readonly Vector2Int[] Dirs4 = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    // ------------------------------------------------------------ finding rooms

    public static void Refresh()
    {
        if (!dirty) return;
        dirty = false;
        var grid = TerrainGrid.Instance;

        foreach (var r in Rooms) if (r.roof != null) Object.Destroy(r.roof);
        Rooms.Clear();
        if (grid == null) return;

        var structure = new HashSet<Vector2Int>();
        var doors = new List<HomePiece>();
        foreach (var p in HomePiece.All)
        {
            if (p == null || !p.IsStructure) continue;
            structure.Add(p.Cell);
            if (p.Kind == PieceKind.Door) doors.Add(p);
        }

        var seen = new HashSet<Vector2Int>();
        string almost = null;
        foreach (var door in doors)
        {
            // Line the frame up with its walls
            bool wallsEW = structure.Contains(door.Cell + Vector2Int.right) || structure.Contains(door.Cell + Vector2Int.left);
            door.Orient(alongX: wallsEW);

            foreach (var d in Dirs4)
            {
                var start = door.Cell + d;
                if (structure.Contains(start) || seen.Contains(start)) continue;
                var cells = Flood(grid, start, structure, seen);
                if (cells == null) continue;
                string floor = FloorProblem(cells);
                if (floor == null) Rooms.Add(new Room { cells = cells });
                else almost = floor;
            }
        }

        foreach (var r in Rooms) r.roof = MakeRoof(grid, r, structure);
        if (Rooms.Count > knownRooms && !Quiet)
        {
            Codex.Unlock("houses");
            WonderHud.Toast("A house! Walls all round and a door: it has a roof now, and beds inside it will work.", 4f);
            Fx.Chime(0.1f, 0.5f, 392f, 523.25f, 659.25f, 783.99f);
        }
        knownRooms = Rooms.Count;

        if (almost != null && almost != AlmostProblem && !Quiet) WonderHud.Toast($"Almost a house: {almost}", 3.5f);
        AlmostProblem = almost;
    }

    /// <summary>Every floor cell needs a foundation, all at one height. Null if the floor is good.</summary>
    static string FloorProblem(HashSet<Vector2Int> cells)
    {
        int floor = int.MinValue;
        foreach (var c in cells)
        {
            var f = Foundation.At(c);
            if (f == null) return "the floor needs a foundation under every cell.";
            if (floor == int.MinValue) floor = f.Floor;
            else if (f.Floor != floor) return "the floor isn't level (its foundations are at different heights).";
        }
        return null;
    }

    /// <summary>Flood the floor from `start`. Null if it leaks (open side, edge of the land, too big).</summary>
    static HashSet<Vector2Int> Flood(TerrainGrid grid, Vector2Int start, HashSet<Vector2Int> structure, HashSet<Vector2Int> seen)
    {
        var cells = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        cells.Add(start);
        bool leaks = false;
        while (queue.Count > 0)
        {
            var c = queue.Dequeue();
            seen.Add(c);
            if (!grid.Exists(c) || grid.HasWater(c)) { leaks = true; break; }
            if (cells.Count > MaxRoomCells) { leaks = true; break; }
            foreach (var d in Dirs4)
            {
                var n = c + d;
                if (structure.Contains(n) || cells.Contains(n)) continue;
                cells.Add(n);
                queue.Enqueue(n);
            }
        }
        foreach (var c in cells) seen.Add(c);
        return leaks ? null : cells;
    }

    static GameObject MakeRoof(TerrainGrid grid, Room r, HashSet<Vector2Int> structure)
    {
        var roof = new GameObject("Roof");
        float y = float.MinValue;
        foreach (var c in r.cells) y = Mathf.Max(y, Foundation.Surface(grid, c).y);
        y += HomePiece.WallHeight + 0.06f;

        // Cover the floor and the walls around it
        var covered = new HashSet<Vector2Int>(r.cells);
        foreach (var c in r.cells)
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (structure.Contains(c + new Vector2Int(dx, dz))) covered.Add(c + new Vector2Int(dx, dz));

        var thatch = new Color(0.78f, 0.62f, 0.32f);
        foreach (var c in covered)
        {
            var center = grid.CellCenter(c);
            bool inner = r.cells.Contains(c);
            var tile = Shapes.Make(PrimitiveType.Cube, "Thatch", new Vector3(center.x, y + (inner ? 0.12f : 0f), center.z),
                new Vector3(1.04f, 0.14f, 1.04f), inner ? thatch : thatch * 0.85f, collider: false);
            tile.transform.SetParent(roof.transform, true);
        }
        return roof;
    }

    /// <summary>Hide the roof of the house you're in, so you can see inside.</summary>
    public static void UpdateRoofs(Vector3 playerPos)
    {
        Refresh();
        var grid = TerrainGrid.Instance;
        if (grid == null) return;
        var cell = grid.WorldToCell(playerPos);
        foreach (var r in Rooms)
        {
            if (r.roof == null) continue;
            bool inside = r.cells.Contains(cell);
            if (r.roof.activeSelf == inside) r.roof.SetActive(!inside);
        }
    }

    // ------------------------------------------------------------ templates

    /// <summary>
    /// A square room of `inner`×`inner` floor cells around `center`: a foundation under the
    /// whole footprint (at the highest ground's level), walls round it, a door on the side facing
    /// `toward`. Returns the door. The footprint must already be checked (TemplateProblem).
    /// </summary>
    public static HomePiece BuildTemplate(TerrainGrid grid, Vector2Int center, int inner, Vector3 toward)
    {
        int r = inner / 2 + 1; // ring distance from the center
        int floor = TemplateFloor(grid, center, inner);
        for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
                Foundation.Create(grid, center + new Vector2Int(dx, dz), floor);
        Vector3 to = toward - grid.CellCenter(center);
        Vector2Int doorCell = Mathf.Abs(to.x) > Mathf.Abs(to.z)
            ? center + new Vector2Int(to.x > 0 ? r : -r, 0)
            : center + new Vector2Int(0, to.z > 0 ? r : -r);

        HomePiece door = null;
        var player = Object.FindAnyObjectByType<SimpleIslandController>();
        for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
            {
                if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue; // only the ring
                var c = center + new Vector2Int(dx, dz);
                var piece = HomePiece.Create(grid, c, c == doorCell ? PieceKind.Door : PieceKind.EarthWall);
                if (c == doorCell) door = piece;
                else if (player != null) player.StepOutOf(piece, 0.05f);
            }
        return door;
    }

    /// <summary>A template's floor height: the highest ground under its footprint.</summary>
    public static int TemplateFloor(TerrainGrid grid, Vector2Int center, int inner)
    {
        int r = inner / 2 + 1, floor = int.MinValue;
        for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
            {
                var c = center + new Vector2Int(dx, dz);
                if (grid.Exists(c)) floor = Mathf.Max(floor, grid.LevelOf(c));
            }
        return floor;
    }

    /// <summary>Why a template can't go here (null if it can). Same ground rules as foundations.</summary>
    public static string TemplateProblem(TerrainGrid grid, Vector2Int center, int inner)
    {
        int r = inner / 2 + 1;
        int floor = TemplateFloor(grid, center, inner);
        for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
            {
                var c = center + new Vector2Int(dx, dz);
                if (!grid.Exists(c)) return "Not enough ground: the whole footprint needs land.";
                string p = Foundation.Problem(grid, c, floor);
                if (p != null) return p.StartsWith("The ground drops") ? "The ground is too uneven here (more than one step): level it with Loam first." : p;
                if (grid.IsBlocked(c, out string why)) return why;
            }
        return null;
    }

    /// <summary>Wall cells (and the door) a template uses: for its cost.</summary>
    public static int RingCells(int inner) => (inner + 2) * 4 - 4;
}

/// <summary>Keeps house roofs up to date (created on demand by the first house piece).</summary>
public class HouseWatcher : MonoBehaviour
{
    static HouseWatcher instance;
    SimpleIslandController player;

    public static void Ensure()
    {
        if (instance != null) return;
        instance = new GameObject("Houses").AddComponent<HouseWatcher>();
    }

    void LateUpdate()
    {
        if (player == null) player = FindAnyObjectByType<SimpleIslandController>();
        if (player != null) Houses.UpdateRoofs(player.transform.position);
    }

    void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        Houses.Reset();
    }
}
