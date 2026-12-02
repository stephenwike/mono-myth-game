using System.Collections.Generic;
using UnityEngine;

public enum Trait { Diligent, Sleepy, ShowOff, Anxious, Curious }

/// <summary>One step of a job: go somewhere, work there a while, then do something.</summary>
public class WorkStep
{
    public string intent;
    public System.Func<Vector3> where;   // null = work where you are
    public float work;                   // seconds at a work rate of 1
    public bool busy = true;             // real work: tires the Glimmer, can make it sing
    public System.Func<bool> stillValid; // checked on arrival; false = drop the rest of the plan
    public System.Action done;
}

/// <summary>
/// A kindled Glimmer that works (docs/FACTORY_AND_FARMING.md §2). Jobs, not programming:
/// assign it to a station ([X] there) and the station tells it what to do next.
/// The same stats as in combat decide HOW it works:
///   Speed  → flying speed, work rate
///   Wisdom → smarter choices (the station asks), resting before it's exhausted
///   Trait  → Diligent works longer, Sleepy naps, Show-off works hard when you watch,
///            Anxious slows down alone, Curious wanders off but sings more
/// Mood: tired Glimmers rest (a den bed is better than the ground), sleep at night,
/// and rested Glimmers sing while they work, which makes Wonder.
/// Growth: real work earns experience (a point per second of work, at least 3 per task). Each level makes it a
/// little faster at flying and working; Skilled (3) and Master (5) add a perk for its job.
/// </summary>
public class Worker : MonoBehaviour
{
    public static readonly List<Worker> All = new List<Worker>();

    public string workerName;
    public string kind;        // "Ember", "Rill", "Loam": which hero it was kindled from
    public Element element;
    public Color color;
    public Trait trait;
    [Range(1, 10)] public int speed = 5;
    [Range(1, 10)] public int wisdom = 5;
    [Range(0f, 1f)] public float energy = 1f;
    [Range(1, MaxLevel)] public int level = 1;
    public float xp;

    public const int MaxLevel = 5;
    static readonly float[] LevelXp = { 0f, 60f, 180f, 400f, 750f }; // total xp to reach level 1..5
    static readonly string[] Ranks = { "New", "Handy", "Skilled", "Expert", "Master" };

    public Station Job { get; private set; }
    public string Intent { get; private set; } = "";
    public bool Resting => resting;
    public bool SleptInBed { get; private set; } = true;
    /// <summary>Ate a Meal at the den before its last sleep: tires slower, sings more.</summary>
    public bool Fed { get; set; }

    // What it's carrying (shown as a little block)
    public string Carrying { get; private set; }
    public int CarryCount { get; private set; }

    readonly Queue<WorkStep> plan = new Queue<WorkStep>();
    WorkStep step;
    bool arrived;
    float workLeft;
    bool resting;
    IBed bed;
    float pauseUntil;
    string pauseIntent;
    float nextSing, nextWander, nextCuriosity;
    Vector3 home, wanderGoal;
    Transform carryBlock;
    WorldLabel label;

    float Spd01 => (speed - 1) / 9f;
    public float Wis01 => (wisdom - 1) / 9f;
    public float MoveSpeed => Mathf.Lerp(2f, 6f, Spd01) * LevelBoost * (energy <= 0f ? 0.7f : 1f);

    // ------------------------------------------------------------ growth

    /// <summary>The level it works at now: a worn-out worker works like a level-1 one (never stops).</summary>
    public int Lv => energy >= 0.3f || level <= 1 ? level : 1 + Mathf.FloorToInt((level - 1) * Mathf.Clamp01(energy / 0.3f));

    /// <summary>+8% flying and working speed per level past the first.</summary>
    public float LevelBoost => 1f + 0.08f * (Lv - 1);
    public string Rank => Ranks[Mathf.Clamp(level, 1, MaxLevel) - 1];
    public static string RankOf(int lv) => Ranks[Mathf.Clamp(lv, 1, MaxLevel) - 1];
    /// <summary>0..1 progress toward the next level (1 at Master).</summary>
    public float LevelProgress => level >= MaxLevel ? 1f : Mathf.InverseLerp(LevelXp[level - 1], LevelXp[level], xp);
    public float XpToNext => level >= MaxLevel ? 0f : LevelXp[level] - xp;

    /// <summary>Chance a workshop batch makes one extra.</summary>
    public float BonusChance => Lv >= 5 ? 0.4f : Lv >= 3 ? 0.2f : 0f;
    /// <summary>How long its watering lasts (× a normal watering).</summary>
    public float WaterLasts => Lv >= 5 ? 2f : Lv >= 3 ? 1.5f : 1f;
    /// <summary>How much a hauler carries per trip.</summary>
    public int CarryMax => Lv >= 5 ? 8 : Lv >= 3 ? 6 : 4;
    /// <summary>Extra produce when a hauler harvests.</summary>
    public int HarvestBonus => Lv >= 5 ? 2 : Lv >= 3 ? 1 : 0;

    /// <summary>What a level gives (Party page). Perks depend on the job.</summary>
    public static string PerkText(int lv, Station job)
    {
        if (lv != 3 && lv != 5) return "+8% faster at flying and working";
        bool master = lv == 5;
        switch (job)
        {
            case Workshop _: return master ? "40% chance of an extra product" : "20% chance of an extra product";
            case WateringPost _: return master ? "its watering lasts twice as long" : "its watering lasts 1.5× as long";
            case StorageChest _: return master ? "carries 8, +2 from every harvest" : "carries 6, +1 from every harvest";
            default: return master ? "Master of its job (perk depends on the job)" : "Skilled at its job (perk depends on the job)";
        }
    }

    void GainXp(float amount)
    {
        if (level >= MaxLevel || amount <= 0f) return;
        xp += amount;
        while (level < MaxLevel && xp >= LevelXp[level])
        {
            level++;
            OnLevelUp();
        }
    }

    void OnLevelUp()
    {
        Fx.Burst(transform.position, Color.Lerp(color, Color.white, 0.5f), 35);
        Fx.Chime(0.08f, 0.45f, 523.25f, 659.25f, 783.99f);
        string where = Job != null ? $" at the {Job.stationName.ToLower()}" : "";
        string perk = level == 3 || level == 5 ? $": {PerkText(level, Job)}" : "";
        WonderHud.Toast($"{workerName} is now {Rank}{where} (level {level}){perk}.", 3.5f);
        WonderSystem.Instance?.AddWonder(level, $"{workerName} grew");
        Codex.Unlock("growth");
        if (level >= 3 && element == Element.Water) Codex.Unlock("sprinkler");
    }

    /// <summary>Restore growth (loading a save).</summary>
    public void SetGrowth(int lv, float total)
    {
        level = Mathf.Clamp(lv, 1, MaxLevel);
        xp = Mathf.Max(total, LevelXp[level - 1]);
    }

    static readonly Dictionary<Element, string[]> Names = new Dictionary<Element, string[]>
    {
        { Element.Fire,  new[] { "Flick", "Cinder", "Tinder", "Soot", "Spark", "Ashling", "Glow", "Kettle" } },
        { Element.Water, new[] { "Drip", "Brook", "Puddle", "Mist", "Dew", "Ripple", "Splash", "Fen" } },
        { Element.Earth, new[] { "Pebble", "Clod", "Moss", "Burrow", "Grit", "Tumble", "Crag", "Dune" } },
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    // ------------------------------------------------------------ kindling

    /// <summary>Kindle a new Glimmer of the same kind as `hero`, with its own name, stats and trait.</summary>
    public static Worker Kindle(Glimmer hero, Vector3 at)
    {
        var go = Shapes.Make(PrimitiveType.Sphere, hero.glimmerName + " (kindled)", at, Vector3.one * 0.28f, hero.color, collider: false);
        var light = go.AddComponent<Light>();
        light.color = hero.color;
        light.range = 2.5f;
        light.intensity = 1.2f;

        var w = go.AddComponent<Worker>();
        w.kind = hero.glimmerName;
        w.element = hero.element;
        w.color = hero.color;
        w.workerName = PickName(hero.element);
        w.trait = (Trait)Random.Range(0, 5);
        w.speed = Random.Range(2, 10);
        w.wisdom = Random.Range(2, 10);
        go.name = w.workerName;
        return w;
    }

    /// <summary>Recreate a known Glimmer (loading a save).</summary>
    public static Worker Create(string kind, Element element, Color color, string name, Trait trait, int speed, int wisdom, Vector3 at)
    {
        var go = Shapes.Make(PrimitiveType.Sphere, name, at, Vector3.one * 0.28f, color, collider: false);
        var light = go.AddComponent<Light>();
        light.color = color;
        light.range = 2.5f;
        light.intensity = 1.2f;
        var w = go.AddComponent<Worker>();
        w.kind = kind; w.element = element; w.color = color; w.workerName = name;
        w.trait = trait; w.speed = speed; w.wisdom = wisdom;
        return w;
    }

    static string PickName(Element e)
    {
        var pool = Names.TryGetValue(e, out var n) ? n : new[] { "Glim" };
        for (int tries = 0; tries < 20; tries++)
        {
            string name = pool[Random.Range(0, pool.Length)];
            if (All.TrueForAll(w => w.workerName != name)) return name;
        }
        return pool[Random.Range(0, pool.Length)] + " " + (All.Count + 1);
    }

    public static string TraitText(Trait t) => t == Trait.ShowOff ? "Show-off" : t.ToString();

    // ------------------------------------------------------------ lifecycle

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        if (Job == null) home = transform.position;
        wanderGoal = home;
        nextSing = Time.time + Random.Range(8f, 20f);
        nextCuriosity = Time.time + Random.Range(15f, 30f);
        label = WorldLabel.Create(transform, Vector3.up * 0.35f, 0.022f);
        StartCoroutine(Fx.PopIn(transform, 0.5f));
    }

    void OnDestroy()
    {
        if (Job != null) Job.Release(this);
        if (bed != null && bed.IsValid) bed.Leave(this);
    }

    /// <summary>Called by Station.Assign / Release. Drops whatever it was doing.</summary>
    public void SetJob(Station station, bool quiet = false)
    {
        Job = station;
        ClearPlan();
        if (station != null) home = station.transform.position;
        if (!quiet) WonderHud.Toast(station != null
            ? $"{workerName} ({TraitText(trait)}) takes the {station.stationName}."
            : $"{workerName} is free again.", 2.5f);
    }

    public void Enqueue(WorkStep s) => plan.Enqueue(s);

    void ClearPlan()
    {
        plan.Clear();
        step = null;
        ReturnCarry();
    }

    // ------------------------------------------------------------ carrying

    public void Carry(string resource, int count)
    {
        ReturnCarry();
        if (count <= 0) return;
        Carrying = resource;
        CarryCount = count;
        var block = Shapes.Make(PrimitiveType.Cube, "Carry", transform.position, Vector3.one * 0.18f, ResourceColor(resource), collider: false);
        carryBlock = block.transform;
    }

    /// <summary>Hand over what it's carrying (returns the count) and stop carrying.</summary>
    public int TakeCarry()
    {
        int n = CarryCount;
        Carrying = null;
        CarryCount = 0;
        if (carryBlock != null) Destroy(carryBlock.gameObject);
        return n;
    }

    /// <summary>Dropped plans put carried things back in storage (nothing is ever lost).</summary>
    void ReturnCarry()
    {
        if (CarryCount > 0 && Carrying != null) Inventory.Instance?.Add(Carrying, CarryCount);
        TakeCarry();
    }

    public static Color ResourceColor(string res)
    {
        switch (res)
        {
            case Res.Stone: return new Color(0.55f, 0.55f, 0.58f);
            case Res.Warmstone: return new Color(1f, 0.55f, 0.25f);
            case Res.Fiber: return new Color(0.85f, 0.85f, 0.55f);
            case Res.Seed: return new Color(0.5f, 0.35f, 0.2f);
            default: return ResourceInfo.Get(res).color;
        }
    }

    // ------------------------------------------------------------ the day

    void Update()
    {
        if (resting) { Rest(); UpdateVisuals(); return; }

        if (Time.time < pauseUntil)
        {
            Intent = pauseIntent;
            Hover(transform.position, 0f);
        }
        else if (step == null && plan.Count == 0)
        {
            if (ShouldRest()) { StartRest(); UpdateVisuals(); return; }
            if (TryCuriosity()) { UpdateVisuals(); return; }
            if (Job != null) Job.Plan(this);
            if (plan.Count == 0) Idle();
        }

        if (Time.time >= pauseUntil && (step != null || plan.Count > 0)) Work();
        UpdateVisuals();
    }

    void Work()
    {
        if (step == null)
        {
            step = plan.Dequeue();
            arrived = step.where == null;
            workLeft = step.work;
        }

        Intent = step.intent;
        if (!arrived)
        {
            if (Hover(step.where(), MoveSpeed)) arrived = true;
            Drain(Time.deltaTime * 0.4f);
            if (!arrived) return;
            if (step.stillValid != null && !step.stillValid()) { ClearPlan(); return; }
        }
        else if (step.where != null)
        {
            Hover(step.where(), MoveSpeed);
        }

        if (workLeft > 0f)
        {
            float rate = WorkRate();
            workLeft -= Time.deltaTime * rate;
            if (step.busy)
            {
                Drain(Time.deltaTime);
                MaybeSing();
                MaybeNap();
            }
            if (workLeft > 0f) return;
        }

        if (step.stillValid != null && !step.stillValid()) { ClearPlan(); return; }
        var finished = step;
        step = null;
        if (finished.busy) GainXp(Mathf.Max(finished.work, 3f)); // every finished task counts a little
        finished.done?.Invoke();
    }

    /// <summary>How fast it works right now, from Speed, energy and trait.</summary>
    public float WorkRate()
    {
        float rate = Mathf.Lerp(0.6f, 1.5f, Spd01) * LevelBoost;
        if (energy <= 0f) rate *= 0.6f; // worn out: slow, never stopped
        switch (trait)
        {
            case Trait.ShowOff:
                rate *= PlayerNear(7f) ? 1.6f : 0.8f;
                break;
            case Trait.Anxious:
                if (!FriendNear(6f)) rate *= 0.7f;
                break;
        }
        return rate;
    }

    void Drain(float seconds)
    {
        float perSecond = 1f / 110f;
        if (trait == Trait.Diligent) perSecond *= 0.6f;
        if (trait == Trait.Sleepy) perSecond *= 1.5f;
        if (Fed) perSecond *= 0.6f; // a Meal before bed: a longer shift
        energy = Mathf.Max(0f, energy - seconds * perSecond);
    }

    // ------------------------------------------------------------ mood

    bool ShouldRest()
    {
        // Wise Glimmers rest before they're exhausted; foolish ones run themselves down
        float threshold = Mathf.Lerp(0.05f, 0.35f, Wis01);
        if (energy <= threshold) return true;
        if (!DayClock.IsDay)
            return !(trait == Trait.Diligent && energy > 0.5f); // Diligent works into the night
        return false;
    }

    void StartRest()
    {
        resting = true;
        bed = Beds.Find(this);
        SleptInBed = bed != null;
        // The den serves supper if there's a Meal in storage
        Fed = bed != null && Inventory.Instance != null && Inventory.Instance.TrySpend(Res.Meal, 1);
        if (Fed)
        {
            FactoryStats.meals++;
            Codex.Unlock("meals");
        }
        Intent = bed != null ? "Going to bed" : "Resting on the ground (no free bed)";
    }

    void Rest()
    {
        if (bed != null && !bed.IsValid) bed = null;
        Vector3 spot = bed != null ? bed.SleepSpot(this) : transform.position;
        bool there = Hover(spot, MoveSpeed, low: true);
        if (!there) { Intent = "Going to bed"; return; }

        float regen = bed != null ? bed.Regen : 1f / 60f;
        energy = Mathf.Min(1f, energy + regen * Time.deltaTime);
        Intent = bed != null ? "Zzz… (in bed)" : "Zzz… (on the ground)";
        if (Random.value < 0.01f) Fx.Burst(transform.position + Vector3.up * 0.3f, new Color(0.7f, 0.75f, 1f), 1);

        bool nightHold = !DayClock.IsDay && !(trait == Trait.Diligent);
        if (energy >= 1f && !nightHold)
        {
            resting = false;
            if (bed != null && bed.IsValid) bed.Leave(this);
            bed = null;
            Intent = "Up and ready";
        }
    }

    void MaybeSing()
    {
        if (Time.time < nextSing) return;
        float interval = trait == Trait.Curious ? 18f : 28f;
        if (Fed) interval *= 0.65f;
        if (level >= MaxLevel) interval *= 0.8f; // Masters love their work
        if (trait == Trait.Anxious && !FriendNear(6f)) interval *= 1.6f;
        nextSing = Time.time + interval * Random.Range(0.8f, 1.2f);

        // Only happy Glimmers sing: rested, and they slept in a real bed
        if (energy < 0.5f || !SleptInBed) return;
        Fx.Burst(transform.position + Vector3.up * 0.4f, new Color(1f, 0.9f, 0.55f), 8);
        WonderSystem.Instance?.AddWonder(1, $"{workerName} sang while working");
        pauseIntent = "~ singing ~";
        pauseUntil = Time.time + 1.2f;
        FactoryStats.songs++;
    }

    void MaybeNap()
    {
        if (trait != Trait.Sleepy || Random.value > 0.002f) return;
        pauseIntent = "Napping on the job…";
        pauseUntil = Time.time + 4f;
    }

    bool TryCuriosity()
    {
        if (trait != Trait.Curious || Time.time < nextCuriosity) return false;
        nextCuriosity = Time.time + Random.Range(25f, 45f);
        if (Random.value > 0.5f) return false;

        Vector3 look = transform.position + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
        Enqueue(new WorkStep { intent = "Ooh, what's that?", where = () => look, work = 3f, busy = false });
        return true;
    }

    void Idle()
    {
        if (Time.time >= nextWander)
        {
            nextWander = Time.time + Random.Range(3f, 6f);
            wanderGoal = home + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
        }
        Intent = Job != null ? "Nothing to do right now" : "Idle: give me a job ([X] at a station)";
        Hover(wanderGoal, MoveSpeed * 0.4f);
    }

    // ------------------------------------------------------------ helpers

    /// <summary>Fly toward `goal` at hover height. Returns true when there (flat distance).</summary>
    bool Hover(Vector3 goal, float speed, bool low = false)
    {
        var grid = TerrainGrid.Instance;
        Vector3 p = transform.position;
        Vector3 flatGoal = new Vector3(goal.x, p.y, goal.z);
        p = Vector3.MoveTowards(p, flatGoal, speed * Time.deltaTime);
        float ground = grid != null ? grid.SurfaceY(p) : 0f;
        float height = low ? 0.35f : 1.0f;
        p.y = Mathf.Lerp(p.y, ground + height + Mathf.Sin(Time.time * 3f + workerName.Length) * 0.08f, 5f * Time.deltaTime);
        transform.position = p;
        return Combatant.FlatDistance(p, goal) < 0.35f;
    }

    bool PlayerNear(float radius)
    {
        var player = GameObject.FindWithTag("Player");
        return player != null && Combatant.FlatDistance(player.transform.position, transform.position) < radius;
    }

    bool FriendNear(float radius)
    {
        foreach (var w in All)
            if (w != this && Combatant.FlatDistance(w.transform.position, transform.position) < radius) return true;
        return false;
    }

    void UpdateVisuals()
    {
        if (carryBlock != null)
            carryBlock.position = transform.position + Vector3.down * 0.25f;
        if (label != null)
        {
            string tired = energy < 0.2f && !resting ? " (tired)" : "";
            string fed = Fed ? " ♥" : "";
            string lv = level > 1 ? $" <size=30>Lv{level}</size>" : "";
            label.Set($"{workerName}{lv}{fed}{tired}\n<size=36>{Intent}</size>");
        }
    }
}

/// <summary>Counters for the sandbox's goal list and HUD.</summary>
public static class FactoryStats
{
    public static int planted, watered, harvested, heirlooms, smelted, kindled, songs;
    public static int cooked, meals, quarried, sunroots;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        planted = watered = harvested = heirlooms = smelted = kindled = songs = 0;
        cooked = meals = quarried = sunroots = 0;
    }

    public static int[] Capture() => new[] { planted, watered, harvested, heirlooms, smelted, kindled, songs, cooked, meals, quarried, sunroots };

    public static void Restore(int[] a)
    {
        if (a == null || a.Length < 7) return;
        Reset();
        planted = a[0]; watered = a[1]; harvested = a[2]; heirlooms = a[3]; smelted = a[4]; kindled = a[5]; songs = a[6];
        if (a.Length >= 11) { cooked = a[7]; meals = a[8]; quarried = a[9]; sunroots = a[10]; }
    }
}
