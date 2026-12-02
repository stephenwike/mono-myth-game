using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Team { Party, Doubt }

/// <summary>
/// Anything that fights: health, team, elemental statuses, hit flash, going down and getting back up.
///
/// Element reactions (the seed of the combo system):
///   Water hit → Wet (and douses Burning)
///   Fire hit  → Burning (damage over time), or if Wet → STEAM BURST (area damage + blind)
/// </summary>
public class Combatant : MonoBehaviour
{
    public static readonly List<Combatant> All = new List<Combatant>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public string displayName = "?";
    public Team team;
    public float maxHp = 100f;
    public float hp;
    [Tooltip("Height above the pivot where projectiles aim")] public float aimHeight;
    [Tooltip("Height above the pivot where the HUD draws the health bar")] public float barHeight = 1f;
    [Tooltip("Party members get back up after this long. Doubts never do.")] public float reviveSeconds = 6f;

    public float wetUntil, burnUntil, blindUntil;
    public bool IsWet => Time.time < wetUntil;
    public bool IsBurning => Time.time < burnUntil;
    public bool IsBlind => Time.time < blindUntil;
    public bool IsDown { get; private set; }
    public float Hp01 => maxHp > 0 ? hp / maxHp : 0f;
    public Vector3 AimPoint => transform.position + Vector3.up * aimHeight;

    /// <summary>Damage taken since the owner last reset it (DoubtAI uses this for interrupts).</summary>
    [System.NonSerialized] public float staggerDamage;

    Renderer[] renderers;
    Color[] baseColors;
    float flashUntil, nextBurnTick;
    Combatant burnSource;

    public void Init(string name, Team team, float maxHp, float aimHeight, float barHeight)
    {
        displayName = name;
        this.team = team;
        this.maxHp = hp = maxHp;
        this.aimHeight = aimHeight;
        this.barHeight = barHeight;
    }

    void Awake()
    {
        hp = maxHp;
        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].material.color;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public static IEnumerable<Combatant> Living(Team team)
    {
        foreach (var c in All)
            if (c.team == team && !c.IsDown) yield return c;
    }

    public static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    public void Damage(float amount, Combatant source, Element? element = null, float comboMultiplier = 1f)
    {
        if (IsDown || amount <= 0f) return;
        hp = Mathf.Max(0f, hp - amount);
        staggerDamage += amount;
        flashUntil = Time.time + 0.1f;
        CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.3f), Mathf.RoundToInt(amount).ToString(),
            team == Team.Doubt ? Color.white : new Color(1f, 0.45f, 0.45f));

        var director = CombatDirector.Instance;
        if (director != null)
        {
            if (team == Team.Doubt && source != null && source.team == Team.Party) director.AddMeter(amount);
            if (team == Team.Party) director.stats.damageTaken += amount;
        }

        if (element == Element.Water)
        {
            if (IsBurning) { burnUntil = 0f; CombatHud.Popup(transform.position + Vector3.up * barHeight, "Doused", new Color(0.6f, 0.8f, 1f)); }
            wetUntil = Time.time + 5f;
        }
        else if (element == Element.Fire)
        {
            if (IsWet)
            {
                wetUntil = 0f;
                director?.SteamBurst(transform.position, source, comboMultiplier);
            }
            else
            {
                burnUntil = Time.time + 3f;
                burnSource = source;
            }
        }

        if (hp <= 0f) GoDown();
    }

    /// <summary>
    /// Wonder, not force: calm a Doubt (song, Steam's light, kindness). Empties the Doubt bar
    /// faster than damage and doesn't stagger. Shown in gold.
    /// </summary>
    public void Soothe(float amount, Combatant source)
    {
        if (IsDown || amount <= 0f) return;
        amount *= WonderMultiplier;
        hp = Mathf.Max(0f, hp - amount);
        CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.3f), Mathf.RoundToInt(amount).ToString(), new Color(1f, 0.85f, 0.4f));
        if (team == Team.Doubt && source != null && source.team == Team.Party) CombatDirector.Instance?.AddMeter(amount);
        if (hp <= 0f) GoDown();
    }

    /// <summary>How much more effective Wonder is than force against Doubts.</summary>
    public const float WonderMultiplier = 1.5f;

    /// <summary>Soothe that arrives in small per-frame amounts (songs); popups are batched.</summary>
    public void SootheOverTime(float amount, Combatant source)
    {
        if (IsDown || amount <= 0f) return;
        amount *= WonderMultiplier;
        hp = Mathf.Max(0f, hp - amount);
        pendingSoothePopup += amount;
        if (Time.time >= nextSoothePopup && pendingSoothePopup >= 1f)
        {
            CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.3f), Mathf.RoundToInt(pendingSoothePopup).ToString(), new Color(1f, 0.85f, 0.4f));
            pendingSoothePopup = 0f;
            nextSoothePopup = Time.time + 0.4f;
        }
        if (team == Team.Doubt && source != null && source.team == Team.Party) CombatDirector.Instance?.AddMeter(amount);
        if (hp <= 0f) GoDown();
    }

    float pendingSoothePopup, nextSoothePopup;

    public void Heal(float amount)
    {
        if (IsDown || amount <= 0f) return;
        float before = hp;
        hp = Mathf.Min(maxHp, hp + amount);
        CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.3f), "+" + Mathf.RoundToInt(hp - before), new Color(0.5f, 1f, 0.6f));
    }

    void GoDown()
    {
        if (IsDown) return;
        IsDown = true;
        burnUntil = wetUntil = 0f;
        if (team == Team.Doubt)
        {
            CombatDirector.Instance?.OnReleased(this);
        }
        else
        {
            CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.6f), $"{displayName} is down!", new Color(1f, 0.6f, 0.4f));
            StartCoroutine(GetBackUp());
        }
    }

    IEnumerator GetBackUp()
    {
        yield return new WaitForSeconds(reviveSeconds);
        hp = maxHp * 0.5f;
        IsDown = false;
        CombatHud.Popup(transform.position + Vector3.up * (barHeight + 0.6f), $"{displayName} gets back up", new Color(0.7f, 1f, 0.7f));
    }

    void Update()
    {
        if (IsBurning && Time.time >= nextBurnTick)
        {
            nextBurnTick = Time.time + 1f;
            Damage(3f, burnSource);
        }

        // Color = state at a glance: flash on hit, gray when down, blue tint wet, orange tint burning
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Color c = baseColors[i];
            if (IsDown) c = Color.Lerp(c, Color.gray, 0.7f);
            else if (Time.time < flashUntil) c = Color.white;
            else if (IsWet) c = Color.Lerp(c, new Color(0.3f, 0.6f, 1f), 0.5f);
            else if (IsBurning) c = Color.Lerp(c, new Color(1f, 0.45f, 0.1f), 0.5f);
            renderers[i].material.color = c;
        }
    }
}
