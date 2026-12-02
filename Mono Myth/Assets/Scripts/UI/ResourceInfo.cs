using System.Collections.Generic;
using UnityEngine;

/// <summary>What each resource is, where it comes from and what it's for (inventory tooltips, Codex).</summary>
public static class ResourceInfo
{
    public struct Info
    {
        public string name;
        public Color color;
        public string what;
        public string from;
        public string usedFor;
    }

    static readonly Dictionary<string, Info> table = new Dictionary<string, Info>
    {
        { Res.Soil, new Info { name = "Soil", color = new Color(0.55f, 0.4f, 0.26f),
            what = "Loose earth from the upper ground.", from = "Loam: Dig (above the stone line)", usedFor = "Heap, Outcrop, dens, watering posts, chests" } },
        { Res.Stone, new Info { name = "Stone", color = new Color(0.6f, 0.6f, 0.64f),
            what = "Bedrock from the bottom metre of the land.", from = "Loam: Dig deep (a quarry)", usedFor = "Building (counts as earth), smelters, kitchens, Warmstone" } },
        { Res.Ash, new Info { name = "Ash", color = new Color(0.45f, 0.43f, 0.42f),
            what = "What's left when Ember burns brambles.", from = "Ember: Kindle, burning brambles", usedFor = "Nothing yet (future: fertilizer)" } },
        { Res.Seed, new Info { name = "Fiber seed", color = new Color(0.62f, 0.45f, 0.25f),
            what = "A seed for fiber plants.", from = "Harvesting crops (2 each)", usedFor = "Planting in tilled plots" } },
        { Res.Fiber, new Info { name = "Fiber", color = new Color(0.88f, 0.86f, 0.55f),
            what = "Tough plant fiber.", from = "Harvesting crops (Heirloom crops give more)", usedFor = "Smelters, kitchens, quarries, dens" } },
        { Res.Warmstone, new Info { name = "Warmstone", color = new Color(1f, 0.55f, 0.25f),
            what = "Stone that kept some of Ember's fire. Warm to the touch, forever.", from = "Smelting Stone with fire", usedFor = "Warm walls, bridges, homes for Drifters (coming)" } },
        { Res.Sunroot, new Info { name = "Sunroot", color = new Color(1f, 0.62f, 0.2f),
            what = "A round orange root that tastes like a warm afternoon. Plant one to grow more.", from = "Farm plots planted with Sunroot ([X] on an empty plot)", usedFor = "Planting, cooking Meals at a kitchen" } },
        { Res.SleepingBag, new Info { name = "Sleeping bag", color = new Color(0.45f, 0.55f, 0.75f),
            what = "A rolled-up bag of woven fiber. One night's sleep, anywhere.", from = "Crafting: 3 Fiber (build menu, Craft tab)", usedFor = "Sleep anywhere with [Z] (used up)" } },
        { Res.Meal, new Info { name = "Meal", color = new Color(0.95f, 0.8f, 0.45f),
            what = "Roasted Sunroot. A Glimmer that eats before bed works longer and sings more.", from = "A kitchen (Sunroot + fire)", usedFor = "Dens serve one to each Glimmer that sleeps there" } },
    };

    public static Info Get(string id) =>
        table.TryGetValue(id, out var i) ? i : new Info { name = id, color = Color.white, what = "", from = "?", usedFor = "?" };

    public static string Tooltip(string id)
    {
        var i = Get(id);
        return $"<b>{i.name}</b>\n{i.what}\n<color=#{UiKit.Hex(UiKit.Gold)}>From:</color> {i.from}\n<color=#{UiKit.Hex(UiKit.Gold)}>For:</color> {i.usedFor}";
    }
}
