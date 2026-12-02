using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where everything you gather lives (it's your inventory, so every chest shares it).
/// Any kind of Glimmer can be a hauler here. Haulers keep the smelters fed, carry Warmstone
/// back, harvest ripe crops and replant them. Logistics stage 1: Glimmers carry things by hand.
///
/// Wisdom shows in what they pick: wise haulers go to the bottleneck first (a starving
/// smelter) and leave hand-tended crops for you to harvest (that's how Heirlooms happen);
/// foolish ones take whatever is closest, Heirlooms and all.
/// </summary>
public class StorageChest : Station
{
    public float reach = 25f;

    public static StorageChest Create(TerrainGrid grid, Vector2Int cell)
    {
        var go = Body(grid, cell, PrimitiveType.Cube, "Storage chest", new Vector3(0.9f, 0.55f, 0.6f), new Color(0.55f, 0.38f, 0.2f));
        var lid = Shapes.Make(PrimitiveType.Cube, "Lid", go.transform.position + Vector3.up * 0.3f, new Vector3(0.95f, 0.08f, 0.65f), new Color(0.42f, 0.28f, 0.15f), collider: false);
        lid.transform.SetParent(go.transform, true);
        return go.AddComponent<StorageChest>();
    }

    void Awake()
    {
        stationName = "Storage chest";
        anyElement = true;
        maxWorkers = 3;
    }

    protected override float LabelHeight => 1.0f;

    struct Option
    {
        public float score;
        public System.Action<Worker> plan;
    }

    public override void Plan(Worker w)
    {
        var inv = Inventory.Instance;
        if (inv == null) return;
        var options = new List<Option>();
        bool wise = Random.value < w.Wis01;

        // Smelters: feed the hungry ones, empty the full ones
        foreach (var s in FindObjectsByType<Smelter>())
        {
            if (Far(s.transform)) continue;
            var smelter = s;
            if (smelter.Stone < 3 && inv.Count(Res.Stone) > 0)
                options.Add(new Option { score = smelter.Stone == 0 ? 6f : 3f, plan = x => DeliverStone(x, smelter) });
            if (smelter.Warmstone > 0)
                options.Add(new Option { score = 2f + smelter.Warmstone * 0.4f, plan = x => CollectWarmstone(x, smelter) });
        }

        // Farm: harvest ripe crops, plant empty plots
        foreach (var p in FarmPlot.All)
        {
            if (Far(p.transform) || p.IsClaimed) continue;
            var plot = p;
            if (plot.Ripe)
            {
                float score = 4f;
                if (wise && plot.HandTended) score = -100f; // leave Heirlooms for your hands
                options.Add(new Option { score = score, plan = x => HarvestAndReplant(x, plot) });
            }
            else if (!plot.Planted && inv.Count(Res.Seed) > 0)
            {
                options.Add(new Option { score = 1.5f, plan = x => FetchSeedAndPlant(x, plot) });
            }
        }

        options.RemoveAll(o => o.score < 0f);
        if (options.Count == 0)
        {
            w.Enqueue(new WorkStep { intent = "Waiting for something to carry", where = () => WorkSpot(w), work = 2f, busy = false });
            return;
        }

        Option pick = options[Random.Range(0, options.Count)];
        if (wise)
        {
            // Bottleneck first; nearer jobs break ties
            foreach (var o in options) if (o.score > pick.score) pick = o;
        }
        pick.plan(w);
    }

    bool Far(Transform t) => Combatant.FlatDistance(t.position, transform.position) > reach;

    // ------------------------------------------------------------ hauling plans

    void DeliverStone(Worker w, Smelter smelter)
    {
        w.Enqueue(new WorkStep
        {
            intent = "Fetching Stone", where = () => WorkSpot(w), work = 0.5f,
            done = () =>
            {
                int n = Mathf.Min(4, Inventory.Instance.Count(Res.Stone));
                if (n > 0 && Inventory.Instance.TrySpend(Res.Stone, n)) w.Carry(Res.Stone, n);
            },
        });
        w.Enqueue(new WorkStep
        {
            intent = "Carrying Stone to the smelter",
            where = () => smelter != null ? smelter.WorkSpot(w) + Vector3.right * 0.5f : w.transform.position,
            work = 0.5f,
            stillValid = () => smelter != null && w.CarryCount > 0,
            done = () =>
            {
                int carried = w.TakeCarry();
                int left = carried - smelter.AddStone(carried);
                if (left > 0) Inventory.Instance.Add(Res.Stone, left);
            },
        });
    }

    void CollectWarmstone(Worker w, Smelter smelter)
    {
        w.Enqueue(new WorkStep
        {
            intent = "Collecting Warmstone",
            where = () => smelter != null ? smelter.WorkSpot(w) + Vector3.right * 0.5f : w.transform.position,
            work = 0.5f,
            stillValid = () => smelter != null && smelter.Warmstone > 0,
            done = () => w.Carry(Res.Warmstone, smelter.TakeWarmstone()),
        });
        CarryHome(w, "Carrying Warmstone home");
    }

    void HarvestAndReplant(Worker w, FarmPlot plot)
    {
        plot.Claim(w);
        w.Enqueue(new WorkStep
        {
            intent = "Harvesting",
            where = () => plot != null ? plot.transform.position : w.transform.position,
            work = 1.5f,
            stillValid = () => plot != null && plot.Ripe,
            done = () =>
            {
                var (fiber, seeds) = plot.Harvest(byHand: false);
                // Replant straight away with one of the new seeds; the rest go home with the fiber
                if (seeds > 0 && plot.Plant(byHand: false)) seeds--;
                if (seeds > 0) Inventory.Instance.Add(Res.Seed, seeds);
                w.Carry(Res.Fiber, fiber);
            },
        });
        CarryHome(w, "Carrying fiber home");
    }

    void FetchSeedAndPlant(Worker w, FarmPlot plot)
    {
        plot.Claim(w);
        w.Enqueue(new WorkStep
        {
            intent = "Fetching a seed", where = () => WorkSpot(w), work = 0.4f,
            done = () => { if (Inventory.Instance.TrySpend(Res.Seed, 1)) w.Carry(Res.Seed, 1); },
        });
        w.Enqueue(new WorkStep
        {
            intent = "Planting",
            where = () => plot != null ? plot.transform.position : w.transform.position,
            work = 1f,
            stillValid = () => plot != null && !plot.Planted && w.CarryCount > 0,
            done = () => { w.TakeCarry(); plot.Plant(byHand: false); plot.Unclaim(); },
        });
    }

    void CarryHome(Worker w, string intent)
    {
        w.Enqueue(new WorkStep
        {
            intent = intent, where = () => WorkSpot(w), work = 0.4f,
            done = () =>
            {
                string res = w.Carrying;
                int n = w.TakeCarry();
                if (n > 0 && res != null) Inventory.Instance.Add(res, n);
            },
        });
    }

    // ------------------------------------------------------------ player

    protected override string Status() => $"Haulers: {WorkerNames()}";

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        return "Storage chest: everything you gather lives here";
    }

    public override void Interact(Glimmer active) { }
}
