using UnityEngine;

/// <summary>
/// A water Glimmer's job post: it keeps the crops around it watered.
/// Wise Glimmers go to the wilting and thirstiest plots first; others just take the nearest.
/// </summary>
public class WateringPost : Station
{
    public float radius = 12f;

    public static WateringPost Create(TerrainGrid grid, Vector2Int cell)
    {
        var go = Body(grid, cell, PrimitiveType.Cylinder, "Watering post", new Vector3(0.6f, 0.4f, 0.6f), new Color(0.35f, 0.5f, 0.7f));
        var cap = Shapes.Make(PrimitiveType.Sphere, "Water", go.transform.position + Vector3.up * 0.4f, new Vector3(0.5f, 0.15f, 0.5f), GameSetup.Water, collider: false);
        cap.transform.SetParent(go.transform, true);
        return go.AddComponent<WateringPost>();
    }

    void Awake()
    {
        stationName = "Watering post";
        element = Element.Water;
        maxWorkers = 2;
    }

    public override void Plan(Worker w)
    {
        FarmPlot pick = null;
        float best = float.MinValue;
        bool wise = Random.value < w.Wis01;
        foreach (var p in FarmPlot.All)
        {
            if (!(p.NeedsWater || p.Wilted) || p.IsClaimed) continue;
            float d = Combatant.FlatDistance(p.transform.position, transform.position);
            if (d > radius) continue;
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
            work = 1.2f,
            stillValid = () => plot != null && plot.Planted && !plot.Ripe,
            done = () =>
            {
                plot.Water(byHand: false);
                Fx.Burst(plot.transform.position + Vector3.up * 0.3f, w.color, 12);
            },
        });
    }

    protected override string Status()
    {
        int thirsty = 0;
        foreach (var p in FarmPlot.All)
            if ((p.NeedsWater || p.Wilted) && Combatant.FlatDistance(p.transform.position, transform.position) <= radius) thirsty++;
        return $"{WorkerNames()}" + (thirsty > 0 ? $" · {thirsty} thirsty" : "");
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        return $"Watering post: a water Glimmer here keeps crops within {radius:0} m watered";
    }

    public override void Interact(Glimmer active) { }
}
