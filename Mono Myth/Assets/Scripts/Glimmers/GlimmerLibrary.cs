using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds known Glimmers: body, light, tools, growth curve. One place to add new friends.
/// </summary>
public static class GlimmerLibrary
{
    public static Glimmer Create(string name, Vector3 position)
    {
        switch (name)
        {
            case "Ember":
                return Build(name, Element.Fire, new Color(1f, 0.5f, 0.1f), position,
                    new List<GlimmerTool> { new KindleTool() },
                    new EmberSmeltHearth(), new EmberBurnBattle(),
                    levelXp: new[] { 6 },
                    perks: new[] { "Wildfire: Kindle burns a wider area." });

            case "Rill":
                return Build(name, Element.Water, new Color(0.25f, 0.6f, 1f), position,
                    new List<GlimmerTool> { new WellTool(), new DrainTool() },
                    new RillIrrigateHearth(), new RillTideBattle(),
                    levelXp: new[] { 3, 10 },
                    perks: new[] { "Deeper Wells: Rill can hold 40 cells of water.", "Torrent: Rill can hold 100 cells of water." });

            case "Loam":
                return Build(name, Element.Earth, new Color(0.8f, 0.6f, 0.35f), position,
                    new List<GlimmerTool> { new DigTool(), new HeapTool(), new TillTool(), new OutcropTool() },
                    null, null, // Hearth (ore) and Battle (walls, taunts) come later
                    levelXp: new[] { 5, 14 },
                    perks: new[] { "", "Broad Strokes: Dig and Heap shape a 3×3 area." });

            default:
                Debug.LogError($"Unknown Glimmer '{name}'");
                return null;
        }
    }

    static Glimmer Build(string name, Element element, Color color, Vector3 pos,
        List<GlimmerTool> tools, HearthAbility hearth, BattleAbility battle, int[] levelXp, string[] perks)
    {
        var go = Shapes.Make(PrimitiveType.Sphere, name, pos, Vector3.one * 0.4f, color, collider: false);

        var light = go.AddComponent<Light>();
        light.color = color;
        light.range = 4f;

        var g = go.AddComponent<Glimmer>();
        g.glimmerName = name;
        g.element = element;
        g.color = color;
        g.tools = tools;
        g.hearthAbility = hearth;
        g.battleAbility = battle;
        g.levelXp = levelXp;
        g.perks = perks;
        go.AddComponent<GlimmerFollow>();
        return g;
    }
}
