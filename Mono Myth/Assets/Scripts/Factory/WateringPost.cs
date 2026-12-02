using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One way of watering crops, and how far it reaches. Watering grows up with you:
///   by hand / Rill         one plot at a time
///   irrigation channel     plots touching standing water (FarmPlot)
///   Rain barrel            a water Glimmer waters within 5 m (from the start)
///   Sprinkler              waters within 3.5 m on its own, but must stand beside water
///                          (unlocks when a water Glimmer becomes Skilled)
///   Watering post          a water Glimmer (or two) waters within 12 m (after your first Warmstone)
/// </summary>
public class WaterKind
{
    public string id, name, what;
    public float radius;
    public int workers;          // 0 = runs on its own
    public float workSeconds = 1.2f;
    public bool needsWaterBeside;
    public Vector3 size;
    public Color color;

    public const string Barrel = "barrel", Sprinkler = "sprinkler", Post = "post";

    public static readonly List<WaterKind> All = new List<WaterKind>
    {
        new WaterKind { id = Barrel, name = "Rain barrel", radius = 5f, workers = 1, workSeconds = 1.8f,
            what = "a water Glimmer here waters crops within 5 m",
            size = new Vector3(0.55f, 0.7f, 0.55f), color = new Color(0.5f, 0.38f, 0.25f) },
        new WaterKind { id = Sprinkler, name = "Sprinkler", radius = 3.5f, workers = 0, needsWaterBeside = true,
            what = "waters crops within 3.5 m on its own; place it beside water",
            size = new Vector3(0.35f, 0.5f, 0.35f), color = new Color(0.75f, 0.5f, 0.3f) },
        new WaterKind { id = Post, name = "Watering post", radius = 12f, workers = 2, workSeconds = 1.2f,
            what = "up to 2 water Glimmers water crops within 12 m",
            size = new Vector3(0.6f, 0.8f, 0.6f), color = new Color(0.35f, 0.5f, 0.7f) },
    };

    public static WaterKind Get(string id) => All.Find(k => k.id == id) ?? All.Find(k => k.id == Post);
}

/// <summary>
/// A water Glimmer's job post (or, for a sprinkler, a machine): keeps the crops around it watered.
/// Wise Glimmers go to the wilting and thirstiest plots first; others just take the nearest.
/// </summary>
public class WateringPost : Station
{
    public WaterKind Kind { get; private set; }
    public float Radius => Kind.radius;
    public bool Automatic => Kind.workers == 0;

    float nextSprinkle;
    Vector2Int cell;

    public static WateringPost Create(TerrainGrid grid, Vector2Int cell, WaterKind kind)
    {
        var go = Body(grid, cell, PrimitiveType.Cylinder, kind.name, new Vector3(kind.size.x, kind.size.y * 0.5f, kind.size.z), kind.color);
        float top = kind.size.y;
        var cap = Shapes.Make(PrimitiveType.Sphere, "Water", go.transform.position + Vector3.up * top * 0.5f, new Vector3(kind.size.x * 0.8f, 0.12f, kind.size.z * 0.8f), GameSetup.Water, collider: false);
        cap.transform.SetParent(go.transform, true);
        var wp = go.AddComponent<WateringPost>();
        wp.Kind = kind;
        wp.cell = cell;
        wp.stationName = kind.name;
        wp.maxWorkers = kind.workers;
        return wp;
    }

    void Awake()
    {
        element = Element.Water;
        Kind = WaterKind.Get(WaterKind.Post); // replaced by Create
    }

    protected override float LabelHeight => Kind != null ? Kind.size.y + 0.7f : 1.3f;

    bool WaterBeside()
    {
        var grid = TerrainGrid.Instance;
        if (grid == null) return false;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if ((dx != 0 || dz != 0) && grid.HasWater(cell + new Vector2Int(dx, dz))) return true;
        return false;
    }

    bool InReach(FarmPlot p) => Combatant.FlatDistance(p.transform.position, transform.position) <= Radius;

    protected override void Update()
    {
        base.Update();
        if (!Automatic || Time.time < nextSprinkle) return;
        nextSprinkle = Time.time + 2f;
        if (!WaterBeside()) return;
        bool any = false;
        foreach (var p in FarmPlot.All)
        {
            if (!(p.NeedsWater || p.Wilted) || !InReach(p)) continue;
            p.Water(byHand: false);
            Fx.Burst(p.transform.position + Vector3.up * 0.4f, new Color(0.5f, 0.75f, 1f), 6);
            any = true;
        }
        if (any) Fx.Burst(transform.position + Vector3.up * Kind.size.y, new Color(0.5f, 0.75f, 1f), 14);
    }

    public override void Plan(Worker w)
    {
        FarmPlot pick = null;
        float best = float.MinValue;
        bool wise = Random.value < w.Wis01;
        foreach (var p in FarmPlot.All)
        {
            if (!(p.NeedsWater || p.Wilted) || p.IsClaimed || !InReach(p)) continue;
            float score = -Combatant.FlatDistance(p.transform.position, w.transform.position);
            if (wise) score += (p.Wilted ? 20f : 0f) + p.DryDays * 40f;
            if (score > best) { best = score; pick = p; }
        }

        if (pick == null)
        {
            w.Enqueue(new WorkStep { intent = "Watching the crops", where = () => WorkSpot(w), work = 2f, busy = false });
            return;
        }

        var plot = pick;
        plot.Claim(w);
        w.Enqueue(new WorkStep
        {
            intent = plot.Wilted ? "Saving a wilting crop!" : "Watering",
            where = () => plot != null ? plot.transform.position : w.transform.position,
            work = Kind.workSeconds,
            stillValid = () => plot != null && plot.Planted && !plot.Ripe,
            done = () =>
            {
                plot.Water(byHand: false, lasts: w.WaterLasts);
                Fx.Burst(plot.transform.position + Vector3.up * 0.3f, w.color, 12);
            },
        });
    }

    protected override string Status()
    {
        int thirsty = 0;
        foreach (var p in FarmPlot.All)
            if ((p.NeedsWater || p.Wilted) && InReach(p)) thirsty++;
        string who = Automatic ? (WaterBeside() ? "running" : "dry: needs water beside it") : WorkerNames();
        return $"reach {Radius:0.#} m · {who}" + (thirsty > 0 ? $" · {thirsty} thirsty" : "");
    }

    public override string GetSecondaryPrompt(Glimmer active, out bool canUse)
    {
        if (Automatic) { canUse = false; return null; }
        return base.GetSecondaryPrompt(active, out canUse);
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        if (Automatic && !WaterBeside()) return $"{Kind.name}: dry. Dig a channel beside it and fill it with Rill.";
        return $"{Kind.name}: {Kind.what}";
    }

    public override void Interact(Glimmer active) { }
}
