using UnityEngine;

// Loam (Earth): shapes the land itself. Terrain is a resource:
// Dig gives you what you remove (Soil near the surface, Stone deeper down);
// Heap and Outcrop spend it.
//   Lv1 Dig, Heap     — lower / raise one cell
//   Lv1 Till          — loosen a grass cell into a farm plot
//   Lv2 Outcrop       — build new ground out into the Hush (within your claim)
//   Lv3 Broad Strokes — Dig and Heap shape a 3×3 area

[System.Serializable]
public class DigTool : GlimmerTool
{
    public DigTool() { name = "Dig"; description = "Lower the ground one step. Keeps what you dig."; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        reason = "Nothing to dig there.";
        foreach (var c in Area(ctx.cell, LoamReach(ctx.glimmer)))
            if (CanReshape(ctx.grid, c, -1, ref reason)) { reason = null; return true; }
        return false;
    }

    public override void Apply(ToolContext ctx)
    {
        string ignored = null;
        foreach (var c in Area(ctx.cell, LoamReach(ctx.glimmer)))
        {
            if (!CanReshape(ctx.grid, c, -1, ref ignored)) continue;
            int level = ctx.grid.LevelOf(c);
            Inventory.Instance?.Add(TerrainGrid.MaterialOfLayer(level));
            ctx.grid.SetLevel(c, level - 1);
        }
        Fx.Burst(ctx.grid.CellTop(ctx.cell), ctx.glimmer.color, 15);
    }

    public static int LoamReach(Glimmer g) => g.EffectiveLevel >= 3 ? 1 : 0;
}

[System.Serializable]
public class HeapTool : GlimmerTool
{
    public HeapTool() { name = "Heap"; description = "Raise the ground one step (1 earth per cell)."; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        if (!HasEarth(1)) { reason = "Loam needs earth to heap. Dig some first."; return false; }
        reason = "Nothing to heap there.";
        foreach (var c in Area(ctx.cell, DigTool.LoamReach(ctx.glimmer)))
            if (CanReshape(ctx.grid, c, +1, ref reason)) { reason = null; return true; }
        return false;
    }

    public override void Apply(ToolContext ctx)
    {
        string ignored = null;
        foreach (var c in Area(ctx.cell, DigTool.LoamReach(ctx.glimmer)))
        {
            if (!CanReshape(ctx.grid, c, +1, ref ignored)) continue;
            if (!SpendEarth(1)) break; // ran out mid-area: shape what we could
            ctx.grid.SetLevel(c, ctx.grid.LevelOf(c) + 1);
        }
        Fx.Burst(ctx.grid.CellTop(ctx.cell) + Vector3.up * 0.5f, ctx.glimmer.color, 15);
    }
}

[System.Serializable]
public class OutcropTool : GlimmerTool
{
    public const int Cost = 2;

    public OutcropTool() { name = "Outcrop"; description = $"Grow new ground out into the Hush ({Cost} earth)."; unlockLevel = 2; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        var g = ctx.grid;
        if (g.Exists(ctx.cell)) { reason = "There's already ground there. Outcrop builds out into the Hush."; return false; }
        if (!g.Claimed(ctx.cell)) { reason = "Beyond your claim. Manifest more of the world first."; return false; }
        if (SourceLevel(ctx) < 0) { reason = "Outcrop has to grow from existing ground."; return false; }
        if (!HasEarth(Cost)) { reason = $"Outcrop needs {Cost} earth (Soil or Stone). Dig some first."; return false; }
        reason = null;
        return true;
    }

    public override void Apply(ToolContext ctx)
    {
        if (!SpendEarth(Cost)) return;
        ctx.grid.AddLand(ctx.cell, SourceLevel(ctx));
        Fx.Burst(ctx.grid.CellTop(ctx.cell), ctx.glimmer.color, 25);
    }

    /// <summary>New ground matches the level you're standing on (or the highest neighbor).</summary>
    static int SourceLevel(ToolContext ctx)
    {
        var g = ctx.grid;
        int best = -1;
        foreach (var dir in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
        {
            var n = ctx.cell + dir;
            if (g.Exists(n)) best = Mathf.Max(best, g.LevelOf(n));
        }
        if (best >= 0 && g.Exists(ctx.playerCell)) return g.LevelOf(ctx.playerCell);
        return best;
    }
}

/// <summary>Turn a grass cell into a farm plot (plant it with [E]). Free: Loam just loosens the soil.</summary>
[System.Serializable]
public class TillTool : GlimmerTool
{
    public TillTool() { name = "Till"; description = "Loosen the ground into a farm plot."; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        var g = ctx.grid;
        var c = ctx.cell;
        if (!g.Exists(c)) { reason = "No ground there."; return false; }
        if (!g.Claimed(c)) { reason = "Beyond your claim. Manifest more of the world first."; return false; }
        if (g.HasWater(c)) { reason = "Too wet to till."; return false; }
        if (g.LevelOf(c) <= TerrainGrid.StoneLine) { reason = "That's bare stone. Crops need soil."; return false; }
        if (g.IsBlocked(c, out string blocked)) { reason = blocked; return false; }
        reason = null;
        return true;
    }

    public override void Apply(ToolContext ctx)
    {
        var plot = FarmPlot.Create(ctx.grid, ctx.cell);
        Object.FindAnyObjectByType<SimpleIslandController>()?.StepOutOf(plot);
        Fx.Burst(ctx.grid.CellTop(ctx.cell), ctx.glimmer.color, 12);
    }
}
