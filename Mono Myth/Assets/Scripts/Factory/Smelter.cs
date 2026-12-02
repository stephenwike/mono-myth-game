using UnityEngine;

/// <summary>
/// The first chain (PLAYBOOK §1): Stone in, Ember's fire, Warmstone out.
/// By hand: load Stone [E], then fire it with Ember (her Hearth face) for a while.
/// Handed off: assign a kindled fire Glimmer [X] and it smelts while there's Stone.
/// A hauler at the storage chest keeps it fed and carries the Warmstone away.
/// </summary>
public class Smelter : Station
{
    public const int Capacity = 8;
    public const int OutputCap = 10;
    public float smeltSeconds = 8f;
    public float handFireSeconds = 25f;

    public int Stone { get; private set; }
    public int Warmstone { get; private set; }

    float handFireUntil;
    float handProgress;
    Light glow;

    public static Smelter Create(TerrainGrid grid, Vector2Int cell)
    {
        var go = Body(grid, cell, PrimitiveType.Cube, "Smelter", new Vector3(0.9f, 1.0f, 0.9f), new Color(0.38f, 0.34f, 0.32f));
        var mouth = Shapes.Make(PrimitiveType.Cube, "Mouth", go.transform.position + new Vector3(0f, -0.15f, -0.46f), new Vector3(0.45f, 0.35f, 0.05f), new Color(0.1f, 0.05f, 0.03f), collider: false);
        mouth.transform.SetParent(go.transform, true);
        var chimney = Shapes.Make(PrimitiveType.Cylinder, "Chimney", go.transform.position + new Vector3(0.2f, 0.75f, 0.2f), new Vector3(0.25f, 0.3f, 0.25f), new Color(0.3f, 0.27f, 0.25f), collider: false);
        chimney.transform.SetParent(go.transform, true);
        return go.AddComponent<Smelter>();
    }

    void Awake()
    {
        stationName = "Smelter";
        element = Element.Fire;
        maxWorkers = 1;
        glow = gameObject.AddComponent<Light>();
        glow.color = new Color(1f, 0.55f, 0.2f);
        glow.range = 4f;
        glow.intensity = 0f;
    }

    public bool Burning
    {
        get
        {
            if (Stone <= 0 || Warmstone >= OutputCap) return false;
            if (Time.time < handFireUntil) return true;
            foreach (var w in workers)
                if (w.Intent == "Smelting" && Combatant.FlatDistance(w.transform.position, transform.position) < 1.6f) return true;
            return false;
        }
    }

    /// <summary>Put Stone in. Returns how many fit (the rest stays with you).</summary>
    public int AddStone(int count)
    {
        int fit = Mathf.Clamp(Capacity - Stone, 0, count);
        Stone += fit;
        return fit;
    }

    public void RestoreContents(int stone, int warmstone)
    {
        Stone = Mathf.Clamp(stone, 0, Capacity);
        Warmstone = Mathf.Max(0, warmstone);
    }

    public int TakeWarmstone()
    {
        int n = Warmstone;
        Warmstone = 0;
        return n;
    }

    /// <summary>Ember's Hearth face, by hand: fires the smelter for a while.</summary>
    public void FireByHand(Glimmer ember)
    {
        handFireUntil = Time.time + handFireSeconds;
        Fx.Burst(transform.position, ember.color, 30);
        WonderHud.Toast($"{ember.glimmerName} fires the smelter.", 2f);
    }

    void SmeltOne()
    {
        if (Stone <= 0) return;
        Stone--;
        Warmstone++;
        FactoryStats.smelted++;
        Fx.Burst(transform.position + Vector3.up * 0.6f, Worker.ResourceColor(Res.Warmstone), 12);
    }

    protected override void Update()
    {
        base.Update();
        // Hand-firing smelts on its own timer; workers smelt through their work steps
        if (Time.time < handFireUntil && Stone > 0 && Warmstone < OutputCap)
        {
            handProgress += Time.deltaTime / smeltSeconds;
            if (handProgress >= 1f) { handProgress = 0f; SmeltOne(); }
        }

        bool burning = Burning;
        glow.intensity = Mathf.Lerp(glow.intensity, burning ? 2.5f + Mathf.Sin(Time.time * 9f) * 0.4f : 0f, 4f * Time.deltaTime);
        if (burning && Random.value < 0.04f)
            Fx.Burst(transform.position + new Vector3(0.2f, 1.0f, 0.2f), new Color(1f, 0.6f, 0.3f), 2);
    }

    public override void Plan(Worker w)
    {
        if (Stone > 0 && Warmstone < OutputCap)
        {
            w.Enqueue(new WorkStep
            {
                intent = "Smelting",
                where = () => WorkSpot(w),
                work = smeltSeconds,
                stillValid = () => Stone > 0,
                done = SmeltOne,
            });
        }
        else
        {
            w.Enqueue(new WorkStep
            {
                intent = Warmstone >= OutputCap ? "Output full: needs collecting" : "Waiting for Stone",
                where = () => WorkSpot(w),
                work = 2f,
                busy = false,
            });
        }
    }

    protected override string Status()
    {
        string fire = Burning ? " · burning" : "";
        return $"Stone {Stone}/{Capacity} → Warmstone {Warmstone}{fire}\n{WorkerNames()}";
    }

    protected override float LabelHeight => 1.6f;

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = true;
        int have = Inventory.Instance != null ? Inventory.Instance.Count(Res.Stone) : 0;
        if (Warmstone > 0) return $"[E] Take {Warmstone} Warmstone";
        bool ember = active != null && active.element == Element.Fire;
        if (Stone > 0 && !Burning && ember && workers.Count == 0) return $"[E] {active.glimmerName}: fire the smelter";
        if (Stone < Capacity && have > 0) return $"[E] Load Stone ({Stone}/{Capacity}, you have {have})";
        canUse = false;
        if (Stone == 0) return "Smelter: needs Stone (dig deep with Loam)";
        if (!Burning && workers.Count == 0) return "Smelter: loaded. Fire it with Ember ([Q] to switch)";
        return $"Smelting… {Stone} Stone left";
    }

    public override void Interact(Glimmer active)
    {
        if (Warmstone > 0)
        {
            Inventory.Instance?.Add(Res.Warmstone, TakeWarmstone());
            Fx.Chime(0.08f, 0.3f, 659.25f, 880f);
            return;
        }
        bool ember = active != null && active.element == Element.Fire;
        if (Stone > 0 && !Burning && ember && workers.Count == 0) { active.UseHearth(this); return; }

        var inv = Inventory.Instance;
        if (inv == null) return;
        int want = Mathf.Min(Capacity - Stone, inv.Count(Res.Stone));
        if (want > 0 && inv.TrySpend(Res.Stone, want)) AddStone(want);
    }
}
