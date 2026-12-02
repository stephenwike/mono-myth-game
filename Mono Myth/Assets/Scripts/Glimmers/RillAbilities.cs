using System.Collections.Generic;
using UnityEngine;

// Rill (Water): puts water on your land, or takes it away.
//   Lv1 Well, Drain — raise / lower a contained body of water one step (holds 16 cells)
//   Lv2 Deeper Wells — holds 40 cells
//   Lv3 Torrent      — holds 100 cells
// Water you can swim in is access: flood a sealed trench and float across, or up to a ledge.

[System.Serializable]
public class WellTool : GlimmerTool
{
    public WellTool() { name = "Well"; description = "Raise water one step. It must be contained or it spills into the Hush."; }

    static readonly List<Vector2Int> basin = new List<Vector2Int>();

    public static int Capacity(Glimmer g) => g.EffectiveLevel >= 3 ? 100 : g.EffectiveLevel == 2 ? 40 : 16;

    public override bool Check(ToolContext ctx, out string reason)
    {
        int cap = Capacity(ctx.glimmer);
        switch (ctx.grid.SimulateWell(ctx.cell, cap, basin, out _))
        {
            case TerrainGrid.WellResult.Ok: reason = null; return true;
            case TerrainGrid.WellResult.NoGround: reason = "Rill needs ground to pool water on."; return false;
            case TerrainGrid.WellResult.Spills: reason = "The water would spill into the Hush. It needs walls."; return false;
            case TerrainGrid.WellResult.TooHigh: reason = "Can't raise the water any higher."; return false;
            default:
                reason = $"Too much water for {ctx.glimmer.glimmerName} (holds {cap} cells). Rill grows by working: try the crops.";
                return false;
        }
    }

    public override void Apply(ToolContext ctx)
    {
        if (ctx.grid.SimulateWell(ctx.cell, Capacity(ctx.glimmer), basin, out int surface) != TerrainGrid.WellResult.Ok) return;
        ctx.grid.ApplyWell(basin, surface);
        Fx.Burst(ctx.grid.CellTop(ctx.cell) + Vector3.up * 0.3f, ctx.glimmer.color, 25);
    }
}

[System.Serializable]
public class DrainTool : GlimmerTool
{
    public DrainTool() { name = "Drain"; description = "Lower a body of water one step."; }

    public override bool Check(ToolContext ctx, out string reason)
    {
        bool ok = ctx.grid.HasWater(ctx.cell);
        reason = ok ? null : "No water there to drain.";
        return ok;
    }

    public override void Apply(ToolContext ctx)
    {
        ctx.grid.Drain(ctx.cell);
        Fx.Burst(ctx.grid.CellTop(ctx.cell) + Vector3.up * 0.3f, ctx.glimmer.color, 15);
    }
}

/// <summary>
/// Rill hearth ability: irrigates a crop plot so it grows on its own.
/// </summary>
[System.Serializable]
public class RillIrrigateHearth : HearthAbility
{
    public override void Execute(Glimmer owner, Component station)
    {
        if (station is CropPlot plot)
        {
            Fx.Burst(plot.transform.position + Vector3.up * 0.3f, owner.color, 25);
            plot.Irrigate();
        }
        else if (station is FarmPlot farm)
        {
            Fx.Burst(farm.transform.position + Vector3.up * 0.3f, owner.color, 25);
            farm.Water(byHand: true);
        }
    }
}

/// <summary>
/// Rill battle ability stub: heal + timeline pushback (see PITCH §5).
/// </summary>
[System.Serializable]
public class RillTideBattle : BattleAbility
{
    public override void Execute(Glimmer owner)
    {
        Debug.Log($"{owner.glimmerName} heals and pushes enemies back on the timeline");
    }
}
