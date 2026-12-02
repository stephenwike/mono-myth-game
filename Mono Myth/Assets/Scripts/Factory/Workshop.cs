using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A station that turns inputs into outputs by a Recipe (smelter, kitchen, quarry...).
/// By hand: [E] loads inputs from your storage, and a hero Glimmer of the right element
/// works it for a while (their Hearth face). Handed off: assign a kindled Glimmer with [X]
/// and it works while there are inputs. Haulers at a storage chest keep inputs stocked and
/// carry outputs home. A lit fire workshop warms the crops around it.
/// </summary>
public class Workshop : Station
{
    public const int OutputCap = 10;
    public float handWorkSeconds = 25f;

    public Recipe Recipe { get; private set; }
    readonly Dictionary<string, int> input = new Dictionary<string, int>();
    readonly Dictionary<string, int> output = new Dictionary<string, int>();

    float handUntil, handProgress;
    Light glow;

    public static readonly List<Workshop> AllWorkshops = new List<Workshop>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => AllWorkshops.Clear();

    public static Workshop Create(TerrainGrid grid, Vector2Int cell, Recipe recipe)
    {
        var go = Body(grid, cell, PrimitiveType.Cube, recipe.station, recipe.size, recipe.color);
        Decorate(go, recipe);
        var ws = go.AddComponent<Workshop>();
        ws.Setup(recipe);
        return ws;
    }

    static void Decorate(GameObject go, Recipe r)
    {
        var p = go.transform.position;
        float top = r.size.y * 0.5f;
        switch (r.id)
        {
            case Recipes.Smelter:
                Child(go, PrimitiveType.Cube, "Mouth", p + new Vector3(0f, -0.15f, -0.46f), new Vector3(0.45f, 0.35f, 0.05f), new Color(0.1f, 0.05f, 0.03f));
                Child(go, PrimitiveType.Cylinder, "Chimney", p + new Vector3(0.2f, top + 0.25f, 0.2f), new Vector3(0.25f, 0.3f, 0.25f), new Color(0.3f, 0.27f, 0.25f));
                break;
            case Recipes.Kitchen:
                Child(go, PrimitiveType.Cylinder, "Pot", p + new Vector3(0f, top + 0.12f, 0f), new Vector3(0.45f, 0.12f, 0.45f), new Color(0.2f, 0.2f, 0.22f));
                break;
            case Recipes.Quarry:
                Child(go, PrimitiveType.Cube, "Frame", p + new Vector3(0f, top + 0.35f, 0f), new Vector3(0.1f, 0.7f, 0.1f), new Color(0.45f, 0.32f, 0.2f));
                Child(go, PrimitiveType.Cube, "Beam", p + new Vector3(0f, top + 0.7f, 0.2f), new Vector3(0.08f, 0.08f, 0.5f), new Color(0.45f, 0.32f, 0.2f));
                break;
        }
    }

    static void Child(GameObject parent, PrimitiveType t, string name, Vector3 pos, Vector3 scale, Color c)
    {
        var go = Shapes.Make(t, name, pos, scale, c, collider: false);
        go.transform.SetParent(parent.transform, true);
    }

    void Setup(Recipe r)
    {
        Recipe = r;
        stationName = r.station;
        element = r.element;
        maxWorkers = 1;
        glow = gameObject.AddComponent<Light>();
        glow.color = r.element == Element.Fire ? new Color(1f, 0.55f, 0.2f) : new Color(0.9f, 0.8f, 0.6f);
        glow.range = 4f;
        glow.intensity = 0f;
    }

    protected override void OnEnable() { base.OnEnable(); AllWorkshops.Add(this); }
    protected override void OnDisable() { base.OnDisable(); AllWorkshops.Remove(this); }

    protected override float LabelHeight => Recipe != null ? Recipe.size.y + 0.6f : 1.6f;

    // ------------------------------------------------------------ contents

    public int In(string res) => input.TryGetValue(res, out int n) ? n : 0;
    public int Out(string res) => output.TryGetValue(res, out int n) ? n : 0;
    public int InputCap(string res) { foreach (var (r, n) in Recipe.inputs) if (r == res) return n * 4; return 0; }

    public int OutputTotal
    {
        get { int t = 0; foreach (var kv in output) t += kv.Value; return t; }
    }

    public bool HasInputs
    {
        get { foreach (var (r, n) in Recipe.inputs) if (In(r) < n) return false; return true; }
    }

    public bool CanRun => HasInputs && OutputTotal < OutputCap;

    /// <summary>Put some in. Returns how many fit (the rest stays with whoever brought it).</summary>
    public int AddInput(string res, int count)
    {
        int fit = Mathf.Clamp(InputCap(res) - In(res), 0, count);
        if (fit > 0) input[res] = In(res) + fit;
        return fit;
    }

    /// <summary>Take everything that's been made. Returns (resource, count) pairs.</summary>
    public List<(string res, int count)> TakeOutputs()
    {
        var list = new List<(string, int)>();
        foreach (var kv in output) if (kv.Value > 0) list.Add((kv.Key, kv.Value));
        output.Clear();
        return list;
    }

    public int TakeOutput(string res)
    {
        int n = Out(res);
        output.Remove(res);
        return n;
    }

    public IEnumerable<(string res, int count)> Outputs()
    {
        foreach (var kv in output) if (kv.Value > 0) yield return (kv.Key, kv.Value);
    }

    public List<ResCount> CaptureInputs() { var l = new List<ResCount>(); foreach (var kv in input) l.Add(new ResCount { id = kv.Key, count = kv.Value }); return l; }
    public List<ResCount> CaptureOutputs() { var l = new List<ResCount>(); foreach (var kv in output) l.Add(new ResCount { id = kv.Key, count = kv.Value }); return l; }

    public void RestoreContents(List<ResCount> ins, List<ResCount> outs)
    {
        input.Clear(); output.Clear();
        if (ins != null) foreach (var r in ins) input[r.id] = r.count;
        if (outs != null) foreach (var r in outs) output[r.id] = r.count;
    }

    void MakeOne() => MakeOne(null);

    void MakeOne(Worker by)
    {
        if (!CanRun) return;
        foreach (var (r, n) in Recipe.inputs) input[r] = In(r) - n;
        foreach (var (r, n) in Recipe.outputs) output[r] = Out(r) + n;
        if (Recipe.id == Recipes.Smelter) FactoryStats.smelted++;
        if (Recipe.id == Recipes.Kitchen) FactoryStats.cooked++;
        if (Recipe.id == Recipes.Quarry) FactoryStats.quarried++;
        Fx.Burst(transform.position + Vector3.up * (Recipe.size.y * 0.5f + 0.2f), Worker.ResourceColor(Recipe.outputs[0].res), 12);
        if (by != null && Random.value < by.BonusChance)
        {
            var (res, _) = Recipe.outputs[0];
            output[res] = Out(res) + 1;
            Fx.Burst(transform.position + Vector3.up * (Recipe.size.y + 0.3f), new Color(1f, 0.9f, 0.5f), 18);
        }
    }

    // ------------------------------------------------------------ working

    public bool Working
    {
        get
        {
            if (!CanRun) return false;
            if (Time.time < handUntil) return true;
            foreach (var w in workers)
                if (w.Intent == Recipe.verb && Combatant.FlatDistance(w.transform.position, transform.position) < 1.6f) return true;
            return false;
        }
    }

    /// <summary>A hero of the right element works it by hand for a while.</summary>
    public void WorkByHand(Glimmer g)
    {
        handUntil = Time.time + handWorkSeconds;
        Fx.Burst(transform.position, g.color, 30);
        WonderHud.Toast($"{g.glimmerName} works the {stationName.ToLower()}.", 2f);
    }

    protected override void Update()
    {
        base.Update();
        if (Time.time < handUntil && CanRun)
        {
            handProgress += Time.deltaTime / Recipe.seconds;
            if (handProgress >= 1f) { handProgress = 0f; MakeOne(); }
        }

        bool working = Working;
        glow.intensity = Mathf.Lerp(glow.intensity, working ? 2.2f + Mathf.Sin(Time.time * 9f) * 0.4f : 0f, 4f * Time.deltaTime);
        if (working && Random.value < 0.04f)
            Fx.Burst(transform.position + Vector3.up * (Recipe.size.y + 0.1f), element == Element.Fire ? new Color(1f, 0.6f, 0.3f) : new Color(0.7f, 0.65f, 0.6f), 2);
    }

    public override void Plan(Worker w)
    {
        if (CanRun)
        {
            w.Enqueue(new WorkStep
            {
                intent = Recipe.verb, where = () => WorkSpot(w), work = Recipe.seconds,
                stillValid = () => HasInputs, done = () => MakeOne(w),
            });
        }
        else
        {
            string why = OutputTotal >= OutputCap ? "Full: needs collecting" : $"Waiting for {MissingText()}";
            w.Enqueue(new WorkStep { intent = why, where = () => WorkSpot(w), work = 2f, busy = false });
        }
    }

    string MissingText()
    {
        var miss = new List<string>();
        foreach (var (r, n) in Recipe.inputs) if (In(r) < n) miss.Add(ResourceInfo.Get(r).name);
        return string.Join(", ", miss);
    }

    protected override string Status()
    {
        var parts = new List<string>();
        foreach (var (r, _) in Recipe.inputs) parts.Add($"{ResourceInfo.Get(r).name} {In(r)}/{InputCap(r)}");
        string ins = parts.Count > 0 ? string.Join(", ", parts) + " → " : "";
        var outs = new List<string>();
        foreach (var (r, _) in Recipe.outputs) outs.Add($"{ResourceInfo.Get(r).name} {Out(r)}");
        return $"{ins}{string.Join(", ", outs)}{(Working ? " · working" : "")}\n{WorkerNames()}";
    }

    // ------------------------------------------------------------ player

    bool RightHand(Glimmer g) => g != null && g.element == element;

    bool CanLoadSomething()
    {
        var inv = Inventory.Instance;
        if (inv == null) return false;
        foreach (var (r, _) in Recipe.inputs) if (In(r) < InputCap(r) && inv.Count(r) > 0) return true;
        return false;
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = true;
        if (OutputTotal > 0)
        {
            var outs = new List<string>();
            foreach (var (r, n) in Outputs()) outs.Add($"{n} {ResourceInfo.Get(r).name}");
            return $"[E] Take {string.Join(", ", outs)}";
        }
        if (CanRun && !Working && RightHand(active) && workers.Count == 0) return $"[E] {active.glimmerName}: {Recipe.handHint.ToLower()}";
        if (CanLoadSomething()) return $"[E] Load {MissingOrAll()}";
        canUse = false;
        if (Recipe.inputs.Length > 0 && !HasInputs) return $"{stationName}: needs {MissingText()} ({Recipe.Describe()})";
        if (!Working && workers.Count == 0) return $"{stationName}: ready. {Recipe.handHint} ([Q] to switch)";
        return $"{Recipe.verb}…";
    }

    string MissingOrAll()
    {
        var names = new List<string>();
        foreach (var (r, _) in Recipe.inputs) names.Add(ResourceInfo.Get(r).name);
        return string.Join(" + ", names);
    }

    public override void Interact(Glimmer active)
    {
        if (OutputTotal > 0)
        {
            foreach (var (r, n) in TakeOutputs()) Inventory.Instance?.Add(r, n);
            Fx.Chime(0.08f, 0.3f, 659.25f, 880f);
            return;
        }
        if (CanRun && !Working && RightHand(active) && workers.Count == 0)
        {
            WorkByHand(active);
            active.GainXP(2);
            return;
        }
        var inv = Inventory.Instance;
        if (inv == null) return;
        foreach (var (r, _) in Recipe.inputs)
        {
            int want = Mathf.Min(InputCap(r) - In(r), inv.Count(r));
            if (want > 0 && inv.TrySpend(r, want)) AddInput(r, want);
        }
    }
}
