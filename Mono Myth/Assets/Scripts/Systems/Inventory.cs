using System.Collections.Generic;
using UnityEngine;

/// <summary>Resource ids. Strings for now; promote to ScriptableObjects when there are recipes.</summary>
public static class Res
{
    public const string Soil = "Soil";   // dug from the upper ground
    public const string Stone = "Stone"; // dug from deeper down
    public const string Ash = "Ash";     // left by Ember's burning (future: fertilizer)
    public const string Seed = "Seed";   // fiber seeds: plant in tilled soil
    public const string Fiber = "Fiber"; // harvested from the farm
    public const string Warmstone = "Warmstone"; // Stone smelted with Ember's fire
    public const string Sunroot = "Sunroot"; // a crop: food, and its own seed
    public const string Meal = "Meal";       // Sunroot cooked at a kitchen: feeds Glimmers
    public const string SleepingBag = "Sleeping bag"; // crafted from fiber: one night's sleep anywhere
}

/// <summary>
/// The player's resources. Terrain is a resource: digging gives earth, building spends it.
/// </summary>
public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    readonly List<string> order = new List<string>(); // display order = first acquired

    /// <summary>Fires on every Add (pickup notes, Codex).</summary>
    public static event System.Action<string, int> Added;

    /// <summary>Free building (BuildSandbox): spending always succeeds and takes nothing.</summary>
    public static bool Unlimited;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Added = null; Unlimited = false; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public int Count(string id) => counts.TryGetValue(id, out int n) ? n : 0;

    public void Add(string id, int amount = 1)
    {
        if (amount <= 0) return;
        if (!counts.ContainsKey(id))
        {
            counts[id] = 0;
            order.Add(id);
            Codex.Unlock("res." + id);
            if (id == Res.Soil || id == Res.Stone) Codex.Unlock("terrain-resource");
        }
        counts[id] += amount;
        Added?.Invoke(id, amount);
    }

    /// <summary>Replace everything (loading a save). No pickup notes.</summary>
    public void RestoreAll(List<ResCount> items)
    {
        counts.Clear();
        order.Clear();
        foreach (var r in items) { counts[r.id] = r.count; order.Add(r.id); }
    }

    public bool TrySpend(string id, int amount)
    {
        if (Unlimited) return true;
        if (Count(id) < amount) return false;
        counts[id] -= amount;
        return true;
    }

    public IEnumerable<(string id, int count)> All()
    {
        foreach (var id in order) yield return (id, counts[id]);
    }

    // ---- "Earth": Soil or Stone, interchangeable for building (Soil spent first) ----

    public int Earth => Count(Res.Soil) + Count(Res.Stone);

    public bool TrySpendEarth(int amount)
    {
        if (Unlimited) return true;
        if (Earth < amount) return false;
        int fromSoil = Mathf.Min(amount, Count(Res.Soil));
        counts[Res.Soil] = Count(Res.Soil) - fromSoil;
        if (amount - fromSoil > 0) counts[Res.Stone] -= amount - fromSoil;
        return true;
    }
}
