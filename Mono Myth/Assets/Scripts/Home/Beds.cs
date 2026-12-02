using System.Collections.Generic;
using UnityEngine;

/// <summary>Somewhere a kindled worker can sleep (a den, a bed in a house).</summary>
public interface IBed
{
    bool HasRoom { get; }
    /// <summary>Energy regained per second while asleep here.</summary>
    float Regen { get; }
    Vector3 Position { get; }
    void Reserve(Worker w);
    void Leave(Worker w);
    Vector3 SleepSpot(Worker w);
    bool IsValid { get; }
}

/// <summary>All the worker beds there are. Workers take the nearest free one; house beds first.</summary>
public static class Beds
{
    public static readonly List<IBed> All = new List<IBed>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public static IBed Find(Worker w)
    {
        IBed best = null;
        float bestScore = float.MaxValue;
        foreach (var b in All)
        {
            if (b == null || !b.IsValid || !b.HasRoom) continue;
            // Prefer restful beds a little (a real bed is worth a short walk)
            float score = Combatant.FlatDistance(b.Position, w.transform.position) - b.Regen * 200f;
            if (score < bestScore) { bestScore = score; best = b; }
        }
        best?.Reserve(w);
        return best;
    }
}
