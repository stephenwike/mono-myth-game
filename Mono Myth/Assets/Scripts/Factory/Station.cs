using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A place a kindled Glimmer can work. [X] assigns the nearest idle Glimmer of the right
/// kind (or releases one); after that the station plans the Glimmer's work (Plan) whenever
/// it's free. The station needs the right element: that's the Glimmer's Hearth face.
/// </summary>
public abstract class Station : Interactable
{
    public string stationName = "station";
    [Tooltip("Any kind of Glimmer can work here (e.g. hauling).")]
    public bool anyElement;
    public Element element = Element.Fire;
    public int maxWorkers = 1;

    public readonly List<Worker> workers = new List<Worker>();
    protected WorldLabel label;

    public static readonly List<Station> All = new List<Station>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    protected virtual void OnEnable() => All.Add(this);
    protected virtual void OnDisable() => All.Remove(this);

    protected virtual void Start()
    {
        label = WorldLabel.Create(transform, Vector3.up * LabelHeight, 0.03f, new Color(1f, 0.95f, 0.8f));
        MapMarker.Add(gameObject, MarkerKind.Station, stationName, onCompass: false);
    }

    protected virtual float LabelHeight => 1.3f;

    /// <summary>Queue up the worker's next steps (Worker.Enqueue). Leave it empty to idle.</summary>
    public abstract void Plan(Worker w);

    /// <summary>Short status for the floating label.</summary>
    protected abstract string Status();

    protected virtual void Update()
    {
        if (label != null) label.Set($"{stationName}\n<size=36>{Status()}</size>");
    }

    /// <summary>Where a worker stands to work here (spread around the station).</summary>
    public Vector3 WorkSpot(Worker w)
    {
        int i = Mathf.Max(0, workers.IndexOf(w));
        float angle = 200f + i * 70f;
        return transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 1f;
    }

    public bool Accepts(Worker w) => anyElement || w.element == element;

    public string NeedsText => anyElement ? "any" : element.ToString();

    // ---------------------------------------------------------- assigning (X)

    public override string GetSecondaryPrompt(Glimmer active, out bool canUse)
    {
        var idle = NearestIdle();
        if (workers.Count < maxWorkers && idle != null)
        {
            canUse = true;
            return $"[X] Assign {idle.workerName} ({idle.kind}, {Worker.TraitText(idle.trait)})";
        }
        if (workers.Count > 0)
        {
            canUse = true;
            return $"[X] Release {workers[workers.Count - 1].workerName}";
        }
        canUse = false;
        return $"(needs a{(anyElement ? "ny" : " " + element)} Glimmer: kindle one at the hearth with [X])";
    }

    public override void InteractSecondary(Glimmer active)
    {
        var idle = NearestIdle();
        if (workers.Count < maxWorkers && idle != null) Assign(idle);
        else if (workers.Count > 0) Release(workers[workers.Count - 1]);
    }

    public void Assign(Worker w, bool quiet = false)
    {
        if (w.Job != null) w.Job.Release(w);
        workers.Add(w);
        w.SetJob(this, quiet);
        if (quiet) return;
        Codex.Unlock("jobs");
        Fx.Burst(w.transform.position, w.color, 15);
        Fx.Chime(0.08f, 0.3f, 523.25f, 659.25f);
    }

    public void Release(Worker w)
    {
        if (!workers.Remove(w)) return;
        if (w != null && w.Job == this) w.SetJob(null);
    }

    Worker NearestIdle()
    {
        Worker best = null;
        float bestD = float.MaxValue;
        foreach (var w in Worker.All)
        {
            if (w.Job != null || !Accepts(w)) continue;
            float d = Combatant.FlatDistance(w.transform.position, transform.position);
            if (d < bestD) { bestD = d; best = w; }
        }
        return best;
    }

    protected virtual void OnDestroy()
    {
        foreach (var w in workers.ToArray()) Release(w);
    }

    // ---------------------------------------------------------- helpers

    protected string WorkerNames()
    {
        if (workers.Count == 0) return "no one assigned";
        var names = new List<string>();
        foreach (var w in workers) names.Add(w.workerName);
        return string.Join(", ", names);
    }

    /// <summary>Make a station body standing on a grid cell.</summary>
    protected static GameObject Body(TerrainGrid grid, Vector2Int cell, PrimitiveType type, string name, Vector3 scale, Color color)
    {
        var top = Foundation.Surface(grid, cell);
        var go = Shapes.Make(type, name, top + Vector3.up * scale.y * (type == PrimitiveType.Cylinder ? 1f : 0.5f), scale, color);
        return go;
    }
}
