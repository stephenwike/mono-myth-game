using System.Collections.Generic;
using UnityEngine;

public enum PieceKind { EarthWall, StoneWall, Door, Bed, Cot }

/// <summary>
/// One piece of a home, on one grid cell (docs/HOMES.md). Walls and doors make houses (Houses
/// finds closed rooms); beds work only inside a finished house; cots work anywhere but wear out
/// after three nights. Everything can be taken down again ([X]) for part of its cost back.
/// A bed is also a worker bed: kindled Glimmers sleep in house beds before dens.
/// </summary>
public class HomePiece : Interactable, IBed
{
    public static readonly List<HomePiece> All = new List<HomePiece>();

    public const float WallHeight = 1.6f;
    public const int CotNights = 3;

    public PieceKind Kind { get; private set; }
    public Vector2Int Cell { get; private set; }
    public int UsesLeft { get; set; }

    public bool IsStructure => Kind == PieceKind.EarthWall || Kind == PieceKind.StoneWall || Kind == PieceKind.Door;

    Worker sleeper;
    Transform[] doorPosts;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public static string NameOf(PieceKind k)
    {
        switch (k)
        {
            case PieceKind.EarthWall: return "Earth wall";
            case PieceKind.StoneWall: return "Stone wall";
            case PieceKind.Door: return "Door";
            case PieceKind.Bed: return "Bed";
            default: return "Cot";
        }
    }

    public static (string res, int count)[] CostOf(PieceKind k)
    {
        switch (k)
        {
            case PieceKind.EarthWall: return new[] { (Res.Soil, 2) };
            case PieceKind.StoneWall: return new[] { (Res.Stone, 2) };
            case PieceKind.Door: return new[] { (Res.Fiber, 2), (Res.Soil, 1) };
            case PieceKind.Bed: return new[] { (Res.Fiber, 4), (Res.Soil, 2) };
            default: return new[] { (Res.Fiber, 3), (Res.Soil, 1) };
        }
    }

    /// <summary>What you get back for taking it down: about half (a worn cot: a little fiber).</summary>
    public (string res, int count)[] Refund()
    {
        if (Kind == PieceKind.Cot) return new[] { (Res.Fiber, 1) };
        var cost = CostOf(Kind);
        var back = new List<(string, int)>();
        foreach (var (r, n) in cost) if (n / 2 > 0) back.Add((r, n / 2));
        if (back.Count == 0) back.Add((cost[0].res, 1));
        return back.ToArray();
    }

    public static HomePiece At(Vector2Int cell) => All.Find(p => p != null && p.Cell == cell);

    // ------------------------------------------------------------ making

    public static HomePiece Create(TerrainGrid grid, Vector2Int cell, PieceKind kind)
    {
        var top = Foundation.Surface(grid, cell);
        GameObject go;
        switch (kind)
        {
            case PieceKind.EarthWall:
            case PieceKind.StoneWall:
            {
                var c = kind == PieceKind.EarthWall ? new Color(0.58f, 0.44f, 0.3f) : new Color(0.62f, 0.62f, 0.65f);
                go = Shapes.Make(PrimitiveType.Cube, NameOf(kind), top + Vector3.up * WallHeight * 0.5f, new Vector3(1f, WallHeight, 1f), c);
                break;
            }
            case PieceKind.Door:
            {
                // An open doorway: the cell holds a trigger (so you can reach it); the frame is visual
                go = Shapes.Make(PrimitiveType.Cube, "Door", top + Vector3.up * WallHeight * 0.5f, new Vector3(1f, WallHeight, 1f), Color.white);
                go.GetComponent<Renderer>().enabled = false;
                go.GetComponent<Collider>().isTrigger = true;
                break;
            }
            case PieceKind.Bed:
            {
                go = Shapes.Make(PrimitiveType.Cube, "Bed", top + Vector3.up * 0.18f, new Vector3(0.8f, 0.36f, 0.95f), new Color(0.5f, 0.35f, 0.22f));
                Child(go, PrimitiveType.Cube, "Blanket", top + new Vector3(0f, 0.38f, -0.1f), new Vector3(0.78f, 0.06f, 0.7f), new Color(0.55f, 0.65f, 0.85f));
                Child(go, PrimitiveType.Cube, "Pillow", top + new Vector3(0f, 0.4f, 0.33f), new Vector3(0.55f, 0.1f, 0.22f), new Color(0.95f, 0.93f, 0.85f));
                break;
            }
            default:
            {
                go = Shapes.Make(PrimitiveType.Cube, "Cot", top + Vector3.up * 0.22f, new Vector3(0.7f, 0.08f, 0.95f), new Color(0.75f, 0.68f, 0.5f));
                foreach (var (x, z) in new[] { (-0.3f, -0.4f), (0.3f, -0.4f), (-0.3f, 0.4f), (0.3f, 0.4f) })
                    Child(go, PrimitiveType.Cube, "Leg", top + new Vector3(x, 0.1f, z), new Vector3(0.05f, 0.2f, 0.05f), new Color(0.45f, 0.32f, 0.2f));
                break;
            }
        }
        var piece = go.AddComponent<HomePiece>();
        piece.Kind = kind;
        piece.Cell = cell;
        piece.UsesLeft = kind == PieceKind.Cot ? CotNights : 0;
        if (kind == PieceKind.Door) piece.BuildDoorFrame(top);
        Houses.MarkDirty();
        return piece;
    }

    static GameObject Child(GameObject parent, PrimitiveType t, string name, Vector3 pos, Vector3 scale, Color c)
    {
        var go = Shapes.Make(t, name, pos, scale, c, collider: false);
        go.transform.SetParent(parent.transform, true);
        return go;
    }

    void BuildDoorFrame(Vector3 top)
    {
        var wood = new Color(0.48f, 0.33f, 0.2f);
        var a = Child(gameObject, PrimitiveType.Cube, "Post", top, new Vector3(0.12f, WallHeight, 0.3f), wood);
        var b = Child(gameObject, PrimitiveType.Cube, "Post", top, new Vector3(0.12f, WallHeight, 0.3f), wood);
        var lintel = Child(gameObject, PrimitiveType.Cube, "Lintel", top, new Vector3(1f, 0.2f, 0.3f), wood);
        doorPosts = new[] { a.transform, b.transform, lintel.transform };
        Orient(alongX: true);
    }

    /// <summary>Line the door frame up with the walls on either side of it.</summary>
    public void Orient(bool alongX)
    {
        if (doorPosts == null) return;
        var c = transform.position - Vector3.up * WallHeight * 0.5f; // cell top
        var side = alongX ? Vector3.right : Vector3.forward;
        var rot = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
        doorPosts[0].SetPositionAndRotation(c + side * 0.44f + Vector3.up * WallHeight * 0.5f, rot);
        doorPosts[1].SetPositionAndRotation(c - side * 0.44f + Vector3.up * WallHeight * 0.5f, rot);
        doorPosts[2].SetPositionAndRotation(c + Vector3.up * (WallHeight - 0.1f), rot);
    }

    void OnEnable() => All.Add(this);
    void Start() { if (Kind == PieceKind.Bed && !Beds.All.Contains(this)) Beds.All.Add(this); }
    void OnDisable() { All.Remove(this); Beds.All.Remove(this); }
    void OnDestroy() => Houses.MarkDirty();

    public bool InHouse => Houses.RoomOf(Cell) != null;

    // ------------------------------------------------------------ IBed (house beds, for workers)

    public bool HasRoom => sleeper == null;
    public float Regen => 1f / 16f;
    public Vector3 Position => transform.position;
    public bool IsValid => this != null && Kind == PieceKind.Bed && InHouse;
    public void Reserve(Worker w) => sleeper = w;
    public void Leave(Worker w) { if (sleeper == w) sleeper = null; }
    public Vector3 SleepSpot(Worker w) => transform.position + Vector3.up * 0.35f;

    // ------------------------------------------------------------ player

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        switch (Kind)
        {
            case PieceKind.Bed:
                if (!InHouse) return "Bed: it only works inside a finished house (walls all round, a door)";
                if (!Tiredness.Enabled) return "Bed (in a house)";
                if (sleeper != null) return $"Bed: {sleeper.workerName} is asleep in it";
                canUse = true;
                return "[E] Sleep in your bed (rest fully, wake well rested)";
            case PieceKind.Cot:
                if (!Tiredness.Enabled) return $"Cot ({UsesLeft} nights left)";
                canUse = true;
                return $"[E] Sleep on the cot ({UsesLeft} night{(UsesLeft == 1 ? "" : "s")} left)";
            case PieceKind.Door:
                if (!BuildMode.Building) return null; // walls and doors only speak up while you're building
                return InHouse || Houses.TouchesRoom(Cell) ? "Door (part of a house)" : "Door: close the walls around it to make a house";
            default:
                if (!BuildMode.Building) return null;
                return Houses.TouchesRoom(Cell) ? $"{NameOf(Kind)} (part of a house)" : NameOf(Kind);
        }
    }

    public override void Interact(Glimmer active)
    {
        var t = Tiredness.Instance;
        if (t == null || !Tiredness.Enabled) return;
        if (Kind == PieceKind.Bed && InHouse && sleeper == null)
        {
            Tiredness.NightsInBed++;
            Codex.Unlock("sleep");
            t.Sleep(Tiredness.BedRest, "in your own bed", restful: true);
        }
        else if (Kind == PieceKind.Cot)
        {
            Tiredness.NightsOnCot++;
            Codex.Unlock("sleep");
            t.Sleep(Tiredness.CotRest, "on a cot", restful: false);
            UsesLeft--;
            if (UsesLeft <= 0)
            {
                WonderHud.Toast("The cot wore out.", 2.5f);
                Destroy(gameObject);
            }
        }
    }

    public override string GetSecondaryPrompt(Glimmer active, out bool canUse)
    {
        canUse = BuildMode.Building;
        if (!canUse) return null; // taking things down is a build-mode action
        var parts = new List<string>();
        foreach (var (r, n) in Refund()) parts.Add($"{n} {ResourceInfo.Get(r).name}");
        return $"[X] Take it down (get back {string.Join(", ", parts)})";
    }

    public override void InteractSecondary(Glimmer active)
    {
        if (!BuildMode.Building) return;
        foreach (var (r, n) in Refund()) Inventory.Instance?.Add(r, n);
        Fx.Burst(transform.position, new Color(0.7f, 0.6f, 0.45f), 20);
        Destroy(gameObject);
    }
}
