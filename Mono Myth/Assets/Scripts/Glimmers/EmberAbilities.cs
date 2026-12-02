using UnityEngine;

// Ember (Fire)
//   Lv1 Kindle   — burn brambles at the target
//   Lv2 Wildfire — Kindle reaches a wider area

[System.Serializable]
public class KindleTool : GlimmerTool
{
    public KindleTool() { name = "Kindle"; description = "Burn away brambles."; }

    static float Radius(Glimmer g) => g.EffectiveLevel >= 2 ? 2.2f : 1.2f;

    public override bool Check(ToolContext ctx, out string reason)
    {
        foreach (var hit in Physics.OverlapSphere(Center(ctx), Radius(ctx.glimmer)))
            if (hit.TryGetComponent(out Burnable _)) { reason = null; return true; }
        reason = "Nothing to burn there.";
        return false;
    }

    public override void Apply(ToolContext ctx) => BurnAt(ctx.glimmer, Center(ctx), Radius(ctx.glimmer));

    static Vector3 Center(ToolContext ctx) => ctx.grid.CellTop(ctx.cell) + Vector3.up * 0.5f;

    /// <summary>Burn every Burnable within radius. Returns how many burned.</summary>
    public static int BurnAt(Glimmer owner, Vector3 center, float radius)
    {
        int burned = 0;
        foreach (var hit in Physics.OverlapSphere(center, radius))
        {
            if (hit.TryGetComponent(out Burnable b))
            {
                Fx.Burst(b.transform.position, owner.color, 30);
                b.gameObject.SetActive(false);
                burned++;
            }
        }
        if (burned > 0)
        {
            WonderSystem.Instance?.AddWonder(3 * burned, "burned brambles");
            Inventory.Instance?.Add(Res.Ash, burned);
        }
        return burned;
    }
}

/// <summary>
/// Ember hearth ability: fuels the hearth for a small trickle of Wonder.
/// </summary>
[System.Serializable]
public class EmberSmeltHearth : HearthAbility
{
    public override void Execute(Glimmer owner, Component station)
    {
        if (station is Workshop ws) { ws.WorkByHand(owner); return; }
        if (station is not Hearth) return;
        Fx.Burst(station.transform.position + Vector3.up * 0.5f, owner.color, 20);
        WonderSystem.Instance?.AddWonder(2, $"{owner.glimmerName} tended the hearth");
    }
}

/// <summary>
/// Ember battle ability stub.
/// </summary>
[System.Serializable]
public class EmberBurnBattle : BattleAbility
{
    public override void Execute(Glimmer owner)
    {
        Debug.Log($"{owner.glimmerName} uses Burn in battle");
        // Later: apply DoT, etc.
    }
}
