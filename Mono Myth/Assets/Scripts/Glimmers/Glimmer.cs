using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Core Glimmer. One friend, three faces:
///   Field  — tools that shape the world (Dig, Well, Kindle...), usable anywhere you've claimed
///   Hearth — work at stations (fuel the hearth, irrigate crops...)
///   Battle — tactical combat (stubbed for now)
/// Glimmers grow by being used: XP → levels → new tools and stronger versions of old ones.
/// </summary>
public class Glimmer : MonoBehaviour
{
    public string glimmerName = "Ember";
    public Element element = Element.Fire;
    public Color color = Color.white;

    [Header("Three Faces")]
    [SerializeReference] public List<GlimmerTool> tools = new List<GlimmerTool>();
    [SerializeReference] public HearthAbility hearthAbility;
    [SerializeReference] public BattleAbility battleAbility;

    [Header("Growth")]
    public int level = 1;
    public int xp;
    [Tooltip("Total XP needed to reach Lv2, Lv3, ...")]
    public int[] levelXp = { 5 };
    [Tooltip("Extra text announced on reaching Lv2, Lv3, ... (besides newly unlocked tools)")]
    public string[] perks = { };
    public int selectedTool;

    [Header("State")]
    public float bond = 0f;
    [Tooltip("0..1: drains with work and time awake; sleep restores it (Tiredness).")]
    [Range(0f, 1f)] public float energy = 1f;
    public Instinct currentInstinct;

    readonly List<GlimmerTool> available = new List<GlimmerTool>();

    /// <summary>
    /// The level it works at right now. Tiredness never stops a Glimmer, but a worn-out one
    /// works like a beginner: below 30% energy it slips back toward level 1 (at 0%: level 1).
    /// </summary>
    public int EffectiveLevel => Tiredness.EffectiveLevel(level, energy);

    /// <summary>XP total needed for the next level, or -1 at max level.</summary>
    public int NextLevelXp => level - 1 < levelXp.Length ? levelXp[level - 1] : -1;

    public List<GlimmerTool> AvailableTools()
    {
        available.Clear();
        foreach (var t in tools)
            if (t != null && t.unlockLevel <= EffectiveLevel) available.Add(t);
        return available;
    }

    public GlimmerTool SelectedTool
    {
        get
        {
            var a = AvailableTools();
            if (a.Count == 0) return null;
            selectedTool = ((selectedTool % a.Count) + a.Count) % a.Count;
            return a[selectedTool];
        }
    }

    public void CycleTool(int dir) => selectedTool += dir;

    /// <summary>Hearth face: work a station (fuel a hearth, irrigate a plot...).</summary>
    public void UseHearth(Component station)
    {
        if (hearthAbility == null) return;
        hearthAbility.Execute(this, station);
        Tiredness.Spend(this, Tiredness.HearthCost);
        GainXP(2);
    }

    /// <summary>Battle face.</summary>
    public void UseBattle() => battleAbility?.Execute(this);

    public void GainXP(int amount)
    {
        xp += amount;
        while (NextLevelXp >= 0 && xp >= NextLevelXp)
        {
            level++;
            AnnounceLevelUp();
        }
    }

    /// <summary>Debug: jump straight to a level (XP set to that level's threshold).</summary>
    public void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(newLevel, 1, levelXp.Length + 1);
        xp = level >= 2 ? levelXp[level - 2] : 0;
    }

    public int MaxLevel => levelXp.Length + 1;

    void AnnounceLevelUp()
    {
        Codex.Unlock("levels");
        var learned = new List<string>();
        foreach (var t in tools)
            if (t != null && t.unlockLevel == level) learned.Add(t.name);

        string msg = $"{glimmerName} reached Lv{level}!";
        if (learned.Count > 0) msg += $"  Learned {string.Join(", ", learned)}.";
        string perk = PerkFor(level);
        if (perk != null) msg += "  " + perk;

        WonderHud.Toast(msg, 5f);
        Fx.Burst(transform.position, color, 60);
        Fx.Chime(0.1f, 0.6f, 659.25f, 783.99f, 987.77f, 1318.5f);
    }

    string PerkFor(int lv)
    {
        int idx = lv - 2;
        return perks != null && idx >= 0 && idx < perks.Length && !string.IsNullOrEmpty(perks[idx]) ? perks[idx] : null;
    }

    /// <summary>What the next level brings, for the HUD.</summary>
    public string NextUnlockHint()
    {
        if (NextLevelXp < 0) return "Max level (for now)";
        var parts = new List<string>();
        foreach (var t in tools)
            if (t != null && t.unlockLevel == level + 1) parts.Add($"learns {t.name}");
        string perk = PerkFor(level + 1);
        if (perk != null) parts.Add(perk);
        return $"Lv{level + 1}: " + (parts.Count > 0 ? string.Join("; ", parts) : "grows stronger");
    }
}

public enum Element { Fire, Water, Earth, Wind, Lightning, Ice, Life, Light, Crystal, Sound, Time, Shadow }

[System.Serializable]
public abstract class HearthAbility
{
    public abstract void Execute(Glimmer owner, Component station);
}

[System.Serializable]
public abstract class BattleAbility
{
    public abstract void Execute(Glimmer owner);
}

public enum Instinct { None, Guardian, Opportunist }
