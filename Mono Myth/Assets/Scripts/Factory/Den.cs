using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A cozy burrow where tired Glimmers sleep. Beds recover energy fast, and a Glimmer that
/// slept in a bed is happy enough to sing at work (which makes Wonder). Without a free bed
/// they rest on the ground: slower, and no songs next shift. Care is the efficient choice.
/// </summary>
public class Den : Interactable
{
    public static readonly List<Den> All = new List<Den>();
    public int beds = 3;

    readonly List<Worker> sleepers = new List<Worker>();
    WorldLabel label;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public static Den Create(TerrainGrid grid, Vector2Int cell)
    {
        var top = grid.CellTop(cell);
        var go = Shapes.Make(PrimitiveType.Sphere, "Den", top + Vector3.up * 0.25f, new Vector3(1.0f, 0.7f, 1.0f), new Color(0.45f, 0.36f, 0.25f));
        var door = Shapes.Make(PrimitiveType.Sphere, "Door", top + new Vector3(0f, 0.2f, -0.42f), new Vector3(0.35f, 0.35f, 0.2f), new Color(0.12f, 0.08f, 0.05f), collider: false);
        door.transform.SetParent(go.transform, true);
        var den = go.AddComponent<Den>();
        GameSetup.AddGlow(go, new Color(1f, 0.8f, 0.5f));
        go.GetComponent<Light>().intensity = 0.6f;
        go.GetComponent<Light>().range = 3f;
        return den;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        MapMarker.Add(gameObject, MarkerKind.Den, "Den", onCompass: false);
        Codex.Unlock("mood");
        label = WorldLabel.Create(transform, Vector3.up * 0.9f, 0.03f, new Color(1f, 0.95f, 0.8f));
    }

    void Update()
    {
        sleepers.RemoveAll(w => w == null);
        if (label != null) label.Set($"Den\n<size=36>{sleepers.Count}/{beds} sleeping</size>");
    }

    /// <summary>Nearest den with a free bed (reserves it), or null.</summary>
    public static Den FindBed(Worker w)
    {
        Den best = null;
        float bestD = float.MaxValue;
        foreach (var d in All)
        {
            d.sleepers.RemoveAll(s => s == null);
            if (d.sleepers.Count >= d.beds) continue;
            float dist = Combatant.FlatDistance(d.transform.position, w.transform.position);
            if (dist < bestD) { bestD = dist; best = d; }
        }
        if (best != null) best.sleepers.Add(w);
        return best;
    }

    public void Leave(Worker w) => sleepers.Remove(w);

    public Vector3 SleepSpot(Worker w)
    {
        int i = Mathf.Max(0, sleepers.IndexOf(w));
        return transform.position + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.55f;
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        return $"Den: {sleepers.Count}/{beds} beds in use. Glimmers that sleep here sing at work.";
    }

    public override void Interact(Glimmer active) { }
}
