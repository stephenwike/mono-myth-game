using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One tilled cell of farmland (made by Loam's Till tool). docs/FACTORY_AND_FARMING.md §5:
///   Empty → [E] plant a fiber seed → water it (Rill, by hand, or a Rill at a watering post)
///   → it grows during the day while watered → Ripe → harvest fiber + seeds + a little Wonder.
/// Water lasts about half a day. A plot left dry wilts and grays (growth stops), but nothing is
/// lost: water it and it recovers. Crops you tend entirely by hand become Heirloom (more fiber,
/// more Wonder). Automation is good; your own hands are special.
/// </summary>
public class FarmPlot : Interactable
{
    public static readonly List<FarmPlot> All = new List<FarmPlot>();

    [Tooltip("In-game days of watered daylight to ripen.")]
    public float growDays = 0.35f;
    [Tooltip("How long one watering lasts, in in-game days.")]
    public float waterDays = 0.5f;
    [Tooltip("Dry this long (in-game days) and a planted crop wilts.")]
    public float wiltAfterDays = 0.25f;

    public bool Planted { get; private set; }
    public bool Ripe { get; private set; }
    public bool Wilted { get; private set; }
    public bool HandTended { get; private set; }
    public float Growth { get; private set; }
    public float WaterLeft { get; private set; }
    public float DryDays { get; private set; }
    public bool NeedsWater => Planted && !Ripe && WaterLeft <= 0.05f;

    // A worker that's on its way here (claims expire, so a dropped plan never locks a plot)
    Worker claimedBy;
    float claimedAt;

    Renderer soil;
    Transform crop;
    Renderer cropRenderer;

    static readonly Color Tilled = new Color(0.47f, 0.33f, 0.21f);
    static readonly Color Wet = new Color(0.27f, 0.18f, 0.11f);
    static readonly Color Sprout = new Color(0.35f, 0.75f, 0.3f);
    static readonly Color RipeColor = new Color(0.95f, 0.9f, 0.6f);
    static readonly Color HeirloomColor = new Color(1f, 0.78f, 0.2f);
    static readonly Color Gray = new Color(0.5f, 0.5f, 0.5f);
    static float lastWiltToast = -99f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); lastWiltToast = -99f; }

    public static FarmPlot Create(TerrainGrid grid, Vector2Int cell)
    {
        var top = grid.CellTop(cell);
        var go = Shapes.Make(PrimitiveType.Cube, "Farm plot", top + Vector3.up * 0.06f, new Vector3(0.92f, 0.12f, 0.92f), Tilled);
        var plot = go.AddComponent<FarmPlot>();
        Codex.Unlock("farming");
        plot.StartCoroutine(Fx.PopIn(go.transform, 0.3f));
        return plot;
    }

    void Awake()
    {
        soil = GetComponent<Renderer>();
        crop = Shapes.Make(PrimitiveType.Sphere, "Crop", transform.position, Vector3.one * 0.1f, Sprout, collider: false).transform;
        cropRenderer = crop.GetComponent<Renderer>();
        crop.gameObject.SetActive(false);
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);
    void OnDestroy() { if (crop != null) Destroy(crop.gameObject); }

    // ------------------------------------------------------------ claims

    public bool IsClaimed => claimedBy != null && Time.time - claimedAt < 20f;
    public void Claim(Worker w) { claimedBy = w; claimedAt = Time.time; }
    public void Unclaim() => claimedBy = null;

    public void RestoreState(PlotState s)
    {
        Planted = s.planted; Ripe = s.ripe; Wilted = s.wilted; HandTended = s.handTended;
        Growth = s.growth; WaterLeft = s.waterLeft; DryDays = s.dryDays;
    }

    // ------------------------------------------------------------ actions

    public bool Plant(bool byHand)
    {
        if (Planted) return false;
        Planted = true;
        Ripe = Wilted = false;
        Growth = 0f;
        WaterLeft = 0f;
        DryDays = 0f;
        HandTended = byHand;
        FactoryStats.planted++;
        Fx.Burst(transform.position + Vector3.up * 0.1f, Sprout, 8);
        return true;
    }

    public void Water(bool byHand)
    {
        if (!Planted || Ripe) return;
        WaterLeft = waterDays;
        DryDays = 0f;
        if (!byHand) HandTended = false;
        if (Wilted)
        {
            Wilted = false;
            Fx.Burst(transform.position + Vector3.up * 0.3f, Sprout, 20);
        }
        FactoryStats.watered++;
        Unclaim();
    }

    /// <summary>Pick the crop. Returns fiber and seeds; Wonder is added right away.</summary>
    public (int fiber, int seeds) Harvest(bool byHand)
    {
        if (!Ripe) return (0, 0);
        bool heirloom = HandTended && byHand;
        int fiber = heirloom ? 5 : 3;
        int seeds = 2;
        WonderSystem.Instance?.AddWonder(heirloom ? 3 : 1, heirloom ? "an Heirloom harvest" : "harvest");
        Fx.Burst(crop.position, heirloom ? HeirloomColor : RipeColor, heirloom ? 40 : 20);
        if (heirloom)
        {
            FactoryStats.heirlooms++;
            Codex.Unlock("heirloom");
            WonderHud.Toast("Heirloom fiber! Tended by your own hands.", 2.5f);
        }
        FactoryStats.harvested++;

        Planted = Ripe = Wilted = false;
        Growth = 0f;
        crop.gameObject.SetActive(false);
        Unclaim();
        return (fiber, seeds);
    }

    // ------------------------------------------------------------ growing

    void Update()
    {
        if (Planted && !Ripe)
        {
            float days = DayClock.Days(Time.deltaTime);
            if (WaterLeft > 0f)
            {
                WaterLeft -= days;
                if (DayClock.IsDay && !Wilted) Growth = Mathf.Min(1f, Growth + days / growDays);
            }
            else
            {
                DryDays += days;
                if (!Wilted && DryDays > wiltAfterDays)
                {
                    Wilted = true;
                    Codex.Unlock("neglect");
                    if (Time.time - lastWiltToast > 20f)
                    {
                        lastWiltToast = Time.time;
                        WonderHud.Toast("A crop is wilting. It's not lost: water it and it'll recover.", 3f);
                    }
                }
            }
            if (Growth >= 1f)
            {
                Ripe = true;
                Fx.Burst(crop.position, HandTended ? HeirloomColor : RipeColor, 15);
            }
        }
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        Color ground = Planted && WaterLeft > 0f ? Wet : Tilled;
        if (Wilted) ground = Color.Lerp(ground, Gray, 0.6f);
        soil.material.color = ground;

        crop.gameObject.SetActive(Planted);
        if (!Planted) return;
        float size = Ripe ? 0.5f : Mathf.Lerp(0.12f, 0.42f, Growth);
        crop.localScale = new Vector3(size * 0.8f, size, size * 0.8f);
        crop.position = transform.position + Vector3.up * (0.06f + size * 0.5f);
        Color c = Ripe ? (HandTended ? HeirloomColor : RipeColor) : Sprout;
        if (Wilted) c = Gray;
        cropRenderer.material.color = c;
    }

    // ------------------------------------------------------------ player

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = true;
        if (!Planted)
        {
            int seeds = Inventory.Instance != null ? Inventory.Instance.Count(Res.Seed) : 0;
            if (seeds > 0) return $"[E] Plant a fiber seed ({seeds} left)";
            canUse = false;
            return "Tilled plot (no seeds: harvest a crop for more)";
        }
        if (Ripe) return HandTended ? "[E] Harvest (Heirloom!)" : "[E] Harvest fiber";
        if (NeedsWater || Wilted)
        {
            string what = Wilted ? "Wilting! " : "Thirsty. ";
            return active != null && active.element == Element.Water
                ? $"{what}[E] {active.glimmerName}: water it"
                : $"{what}[E] Water it by hand";
        }
        canUse = false;
        string tended = HandTended ? " · hand-tended" : "";
        string sleep = DayClock.IsDay ? "" : " · resting till morning";
        return $"Growing {Mathf.RoundToInt(Growth * 100f)}% · watered{tended}{sleep}";
    }

    public override void Interact(Glimmer active)
    {
        if (!Planted)
        {
            if (Inventory.Instance != null && Inventory.Instance.TrySpend(Res.Seed, 1)) Plant(byHand: true);
            return;
        }
        if (Ripe)
        {
            var (fiber, seeds) = Harvest(byHand: true);
            Inventory.Instance?.Add(Res.Fiber, fiber);
            Inventory.Instance?.Add(Res.Seed, seeds);
            return;
        }
        if (active != null && active.element == Element.Water) active.UseHearth(this);
        else
        {
            Water(byHand: true);
            Fx.Burst(transform.position + Vector3.up * 0.3f, new Color(0.4f, 0.7f, 1f), 15);
        }
    }
}
