using UnityEngine;

// Loam (Earth): shapes the land itself.
//   Lv1 Dig, Heap     — lower / raise one cell
//   Lv2 Outcrop       — build new ground out into the Hush (within your claim)
//   Lv3 Broad Strokes — Dig and Heap shape a 3×3 area

[System.Serializable]
public class DigTool : GlimmerTool
{
    public DigTool() { name = "Dig"; description = "Lower the ground one step."; }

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
            if (CanReshape(ctx.grid, c, -1, ref ignored)) ctx.grid.SetLevel(c, ctx.grid.LevelOf(c) - 1);
        Fx.Burst(ctx.grid.CellTop(ctx.cell), ctx.glimmer.color, 15);
    }

    public static int LoamReach(Glimmer g) => g.level >= 3 ? 1 : 0;
}

[System.Serializable]
public class HeapTool : GlimmerTool
{
    public HeapTool() { name = "Heap"; description = "Raise the ground one step."; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        reason = "Nothing to heap there.";
        foreach (var c in Area(ctx.cell, DigTool.LoamReach(ctx.glimmer)))
            if (CanReshape(ctx.grid, c, +1, ref reason)) { reason = null; return true; }
        return false;
    }

    public override void Apply(ToolContext ctx)
    {
        string ignored = null;
        foreach (var c in Area(ctx.cell, DigTool.LoamReach(ctx.glimmer)))
            if (CanReshape(ctx.grid, c, +1, ref ignored)) ctx.grid.SetLevel(c, ctx.grid.LevelOf(c) + 1);
        Fx.Burst(ctx.grid.CellTop(ctx.cell) + Vector3.up * 0.5f, ctx.glimmer.color, 15);
    }
}

[System.Serializable]
public class OutcropTool : GlimmerTool
{
    public OutcropTool() { name = "Outcrop"; description = "Grow new ground out into the Hush."; unlockLevel = 2; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        var g = ctx.grid;
        if (g.Exists(ctx.cell)) { reason = "There's already ground there. Outcrop builds out into the Hush."; return false; }
        if (!g.Claimed(ctx.cell)) { reason = "Beyond your claim. Manifest more of the world first."; return false; }
        if (SourceLevel(ctx) < 0) { reason = "Outcrop has to grow from existing ground."; return false; }
        reason = null;
        return true;
    }

    public override void Apply(ToolContext ctx)
    {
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
