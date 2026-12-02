using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where everything you gather lives (it's your inventory, so every chest shares it).
/// Any kind of Glimmer can be a hauler here. Haulers keep every workshop fed (Stone to the
/// smelter, Sunroot to the kitchen), carry what they make back home, harvest ripe crops and
/// replant them. Logistics stage 1: Glimmers carry things by hand.
///
/// Wisdom shows in what they pick: wise haulers go to the bottleneck first (a starving
/// workshop) and leave hand-tended crops for you to harvest (that's how Heirlooms happen);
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

        // Workshops: feed the hungry ones, empty the full ones
        foreach (var s in Workshop.AllWorkshops)
        {
            if (Far(s.transform)) continue;
            var ws = s;
            foreach (var (r, n) in ws.Recipe.inputs)
            {
                string res = r;
                int keep = r == Res.Sunroot ? 2 : 0; // wise haulers keep a couple of Sunroot back for planting
                if (ws.In(res) < n * 2 && inv.Count(res) > (wise ? keep : 0))
                    options.Add(new Option { score = ws.In(res) < n ? 6f : 3f, plan = x => Deliver(x, ws, res) });
            }
            if (ws.OutputTotal > 0)
                options.Add(new Option { score = 2f + ws.OutputTotal * 0.4f + (ws.OutputTotal >= Workshop.OutputCap ? 3f : 0f), plan = x => Collect(x, ws) });
        }

        // Farm: harvest ripe crops, plant empty plots
        int leftForYou = 0, emptyNoSeed = 0;
        foreach (var p in FarmPlot.All)
        {
            if (Far(p.transform) || p.IsClaimed) continue;
            var plot = p;
            if (!plot.Planted && inv.Count(plot.SeedRes) == 0) emptyNoSeed++;
            if (plot.Ripe)
            {
                float score = 4f;
                if (wise && plot.HandTended) { score = -100f; leftForYou++; } // leave Heirlooms for your hands
                options.Add(new Option { score = score, plan = x => HarvestAndReplant(x, plot) });
            }
            else if (!plot.Planted && inv.Count(plot.SeedRes) > 0)
            {
                options.Add(new Option { score = 1.5f, plan = x => FetchSeedAndPlant(x, plot) });
            }
        }

        options.RemoveAll(o => o.score < 0f);
        if (options.Count == 0)
        {
            w.Enqueue(new WorkStep { intent = IdleReason(leftForYou, emptyNoSeed), where = () => WorkSpot(w), work = 2f, busy = false });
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

    /// <summary>Why there's nothing to do, in words (shown over the hauler and on the Party page).</summary>
    string IdleReason(int leftForYou, int emptyNoSeed)
    {
        if (leftForYou > 0) return $"Leaving {leftForYou} hand-tended crop{(leftForYou > 1 ? "s" : "")} for you";
        bool anyShop = Workshop.AllWorkshops.Exists(s => !Far(s.transform));
        bool anyPlot = FarmPlot.All.Exists(p => !Far(p.transform));
        if (!anyShop && !anyPlot) return $"Nothing within {reach:0} m to carry (build workshops or farm nearby)";
        if (emptyNoSeed > 0) return "Out of seeds to plant";
        if (anyPlot && !anyShop) return "Waiting for crops to ripen";
        return "All stocked: waiting for something to carry";
    }

    bool Far(Transform t) => Combatant.FlatDistance(t.position, transform.position) > reach;

    // ------------------------------------------------------------ hauling plans

    void Deliver(Worker w, Workshop ws, string res)
    {
        string name = ResourceInfo.Get(res).name;
        w.Enqueue(new WorkStep
        {
            intent = $"Fetching {name}", where = () => WorkSpot(w), work = 0.5f,
            done = () =>
            {
                int n = Mathf.Min(w.CarryMax, Inventory.Instance.Count(res));
                if (n > 0 && Inventory.Instance.TrySpend(res, n)) w.Carry(res, n);
            },
        });
        w.Enqueue(new WorkStep
        {
            intent = $"Carrying {name} to the {ws.stationName.ToLower()}",
            where = () => ws != null ? ws.WorkSpot(w) + Vector3.right * 0.5f : w.transform.position,
            work = 0.5f,
            stillValid = () => ws != null && w.CarryCount > 0,
            done = () =>
            {
                int carried = w.TakeCarry();
                int left = carried - ws.AddInput(res, carried);
                if (left > 0) Inventory.Instance.Add(res, left);
            },
        });
        // If the workshop vanished on the way, bring it back rather than lose it
        CarryHome(w, $"Bringing the {name} back");
    }

    void Collect(Worker w, Workshop ws)
    {
        string res = null;
        foreach (var (r, _) in ws.Outputs()) { res = r; break; }
        if (res == null) return;
        string name = ResourceInfo.Get(res).name;
        w.Enqueue(new WorkStep
        {
            intent = $"Collecting {name}",
            where = () => ws != null ? ws.WorkSpot(w) + Vector3.right * 0.5f : w.transform.position,
            work = 0.5f,
            stillValid = () => ws != null && ws.Out(res) > 0,
            done = () => w.Carry(res, ws.TakeOutput(res)),
        });
        CarryHome(w, $"Carrying {name} home");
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
                var (res, count, seeds) = plot.Harvest(byHand: false);
                if (count > 0) count += w.HarvestBonus;
                // Replant straight away from the harvest (a fiber seed, or one of the Sunroots);
                // the rest goes home
                if (plot.SeedRes == res) { if (count > 0 && plot.Plant(byHand: false)) count--; }
                else if (seeds > 0 && plot.Plant(byHand: false)) seeds--;
                if (seeds > 0) Inventory.Instance.Add(Res.Seed, seeds);
                if (count > 0) w.Carry(res, count);
            },
        });
        CarryHome(w, "Carrying the harvest home");
    }

    void FetchSeedAndPlant(Worker w, FarmPlot plot)
    {
        plot.Claim(w);
        w.Enqueue(new WorkStep
        {
            intent = "Fetching a seed", where = () => WorkSpot(w), work = 0.4f,
            done = () => { string seed = plot != null ? plot.SeedRes : Res.Seed; if (Inventory.Instance.TrySpend(seed, 1)) w.Carry(seed, 1); },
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

    protected override string Status() => $"Haulers: {WorkerNames()} · reach {reach:0} m";

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        return "Storage chest: everything you gather lives here";
    }

    public override void Interact(Glimmer active) { }
}
