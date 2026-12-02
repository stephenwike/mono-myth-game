using System.Collections.Generic;
using UnityEngine;

/// <summary>One thing you can build: what it costs, what it is, how it's made, where it may go.</summary>
public class Blueprint
{
    public string name;
    public string category;
    public string what;
    public (string res, int count)[] cost = new (string, int)[0];
    public System.Func<TerrainGrid, Vector2Int, Component> build;
    public Color ghostColor;
    public Vector3 ghostScale;
    /// <summary>Which kind of Glimmer works it (null = nobody / anyone). Shown in the menu.</summary>
    public string worker;
    /// <summary>Extra placement rule: returns a problem, or null if it's fine here.</summary>
    public System.Func<TerrainGrid, Vector2Int, string> rule;
    /// <summary>Set for a job nobody can do yet: the kind of Glimmer it needs.</summary>
    public string lockedFor;
    /// <summary>Not available yet (null = always). unlockHint says how to get it.</summary>
    public System.Func<bool> unlocked;
    public string unlockHint;

    public bool IsFuture => lockedFor != null;
    public bool IsUnlocked => lockedFor == null && (unlocked == null || unlocked());

    public bool Affordable
    {
        get
        {
            var inv = Inventory.Instance;
            if (inv == null) return true;
            foreach (var (res, n) in cost) if (inv.Count(res) < n) return false;
            return true;
        }
    }
}

/// <summary>
/// Everything that can be built, by category. Adding an offering is one line here (a workshop
/// is a Recipe plus a Shop(...) line); the build menu lays itself out from this list.
/// </summary>
public static class BuildCatalog
{
    public const string Workshops = "Workshops", Water = "Water", Home = "Home", Future = "New friends";
    public static readonly string[] Categories = { Workshops, Water, Home, Future };

    public static readonly List<Blueprint> All = new List<Blueprint>
    {
        // ---- Workshops (recipes)
        Shop(Recipes.Smelter, new[] { (Res.Stone, 6), (Res.Fiber, 3) }),
        Shop(Recipes.Kitchen, new[] { (Res.Stone, 4), (Res.Fiber, 2) }),
        Shop(Recipes.Quarry, new[] { (Res.Soil, 4), (Res.Fiber, 2) },
            (g, c) => g.LevelOf(c) <= TerrainGrid.StoneLine ? null : "A quarry goes on bare stone: dig down to the stone line first."),

        // ---- Water (each reaches further, or needs less work)
        WaterStation(WaterKind.Barrel, new[] { (Res.Soil, 3), (Res.Fiber, 2) }),
        WaterStation(WaterKind.Sprinkler, new[] { (Res.Warmstone, 3), (Res.Stone, 2) },
            () => Codex.IsUnlocked("sprinkler"), "A water Glimmer must become Skilled (level 3) at its work first."),
        WaterStation(WaterKind.Post, new[] { (Res.Stone, 4), (Res.Warmstone, 2) },
            () => FactoryStats.smelted > 0, "Smelt your first Warmstone first."),

        // ---- Home
        new Blueprint { name = "Den", category = Home, what = "3 beds for tired Glimmers. Those who sleep in a bed sing at work; it serves Meals at bedtime.",
            cost = new[] { (Res.Soil, 6), (Res.Fiber, 2) },
            build = (g, c) => Den.Create(g, c), ghostColor = new Color(0.6f, 0.5f, 0.35f), ghostScale = new Vector3(1f, 0.6f, 1f) },
        new Blueprint { name = "Storage chest", category = Home, what = "A base for haulers: they feed workshops, carry things home, harvest and replant within 25 m.",
            cost = new[] { (Res.Soil, 4) }, worker = "any",
            build = (g, c) => StorageChest.Create(g, c), ghostColor = new Color(0.7f, 0.5f, 0.3f), ghostScale = new Vector3(0.9f, 0.55f, 0.6f) },

        // ---- Jobs nobody can do yet
        Locked("Windmill", "Grinds grain and pumps water uphill.", "Wind", new Color(0.8f, 0.85f, 0.9f), new Vector3(0.7f, 1.8f, 0.7f)),
        Locked("Conveyor vine", "A living belt that carries things on its own.", "Life", new Color(0.4f, 0.75f, 0.35f), new Vector3(0.9f, 0.15f, 0.9f)),
        Locked("Lamp post", "Keeps workers going (and crops growing) after dark.", "Lightning", new Color(0.95f, 0.95f, 0.5f), new Vector3(0.25f, 2f, 0.25f)),
    };

    public static List<Blueprint> In(string category) => All.FindAll(b => b.category == category);

    // ------------------------------------------------------------ builders

    static Blueprint Shop(string recipeId, (string, int)[] cost, System.Func<TerrainGrid, Vector2Int, string> rule = null)
    {
        var r = Recipes.Get(recipeId);
        return new Blueprint
        {
            name = r.station, category = Workshops, what = $"{r.Describe()}, {r.seconds:0} s a batch.", cost = cost, rule = rule,
            worker = r.element.ToString(),
            build = (g, c) => Workshop.Create(g, c, r), ghostColor = Color.Lerp(r.color, Color.white, 0.2f), ghostScale = r.size,
        };
    }

    static Blueprint WaterStation(string id, (string, int)[] cost, System.Func<bool> unlocked = null, string hint = null)
    {
        var k = WaterKind.Get(id);
        return new Blueprint
        {
            name = k.name, category = Water, what = char.ToUpper(k.what[0]) + k.what.Substring(1) + ".", cost = cost,
            unlocked = unlocked, unlockHint = hint, worker = k.workers > 0 ? "Water" : null,
            build = (g, c) => WateringPost.Create(g, c, k), ghostColor = Color.Lerp(k.color, new Color(0.4f, 0.6f, 0.9f), 0.4f), ghostScale = k.size,
            rule = k.needsWaterBeside ? (g, c) => WaterBeside(g, c) ? null : "Needs water beside it (a channel or pond)." : (System.Func<TerrainGrid, Vector2Int, string>)null,
        };
    }

    static Blueprint Locked(string name, string what, string needs, Color color, Vector3 scale) =>
        new Blueprint { name = name, category = Future, what = what, lockedFor = needs, worker = needs, ghostColor = color, ghostScale = scale };

    public static bool WaterBeside(TerrainGrid g, Vector2Int c)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if ((dx != 0 || dz != 0) && g.HasWater(c + new Vector2Int(dx, dz))) return true;
        return false;
    }
}
