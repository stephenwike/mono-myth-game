using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs a combat encounter: waves, the combo meter, Steam Burst, and per-wave stats
/// (so different Speed/Wisdom settings can be compared on the same wave).
/// </summary>
public class CombatDirector : MonoBehaviour
{
    public static CombatDirector Instance { get; private set; }

    public class WaveStats
    {
        public int wave;
        public float start;
        public float damageTaken;
        public int steamBursts;
        public int interrupts;
        public int released;
        public int songs;
        // Last cleared wave, for comparison
        public float lastClearSeconds = -1f, lastDamageTaken;
        public int lastSteamBursts, lastInterrupts, lastSongs;
    }

    public readonly WaveStats stats = new WaveStats();
    public const float MeterMax = 100f;
    public float Meter { get; private set; }
    public bool WaveActive { get; private set; }

    /// <summary>Spawns wave N's Doubts. Set by the level.</summary>
    public System.Action<int> spawnWave;
    public float waveDelay = 4f;

    float nextWaveAt = float.MaxValue;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Begin(float delay) => nextWaveAt = Time.time + delay;

    public void StartWaveNow()
    {
        foreach (var d in new List<Combatant>(Combatant.Living(Team.Doubt))) Destroy(d.gameObject);
        WaveActive = false;
        nextWaveAt = Time.time;
    }

    void Update()
    {
        bool anyDoubts = false;
        foreach (var _ in Combatant.Living(Team.Doubt)) { anyDoubts = true; break; }

        if (WaveActive && !anyDoubts)
        {
            WaveActive = false;
            stats.lastClearSeconds = Time.time - stats.start;
            stats.lastDamageTaken = stats.damageTaken;
            stats.lastSteamBursts = stats.steamBursts;
            stats.lastInterrupts = stats.interrupts;
            stats.lastSongs = stats.songs;
            WonderHud.Toast($"Wave {stats.wave}: every Doubt released in {stats.lastClearSeconds:0.0}s. Damage taken {stats.lastDamageTaken:0}, Steam {stats.lastSteamBursts}, songs {stats.lastSongs}, interrupts {stats.lastInterrupts}", 5f);
            Fx.Chime(0.1f, 0.5f, 523.25f, 659.25f, 783.99f);
            nextWaveAt = Time.time + waveDelay;
        }

        if (!WaveActive && Time.time >= nextWaveAt && spawnWave != null)
        {
            nextWaveAt = float.MaxValue;
            stats.wave++;
            stats.start = Time.time;
            stats.damageTaken = 0f;
            stats.steamBursts = 0;
            stats.interrupts = 0;
            stats.songs = 0;
            spawnWave(stats.wave);
            WaveActive = true;
            WonderHud.Toast($"Wave {stats.wave}: Doubts drift in from the Hush", 2.5f);
        }
    }

    public void AddMeter(float damage) => Meter = Mathf.Min(MeterMax, Meter + damage * 0.6f);

    /// <summary>
    /// A Doubt's Doubt is gone: it remembers being loved and lets go. Not a death: it
    /// brightens, rises, sighs, and leaves a little light behind.
    /// </summary>
    public void OnReleased(Combatant doubt)
    {
        stats.released++;
        Codex.Unlock("release");
        WonderSystem.Instance?.AddWonder(2, "released a Doubt");
        CombatHud.Popup(doubt.transform.position + Vector3.up * (doubt.barHeight + 0.6f), "Released", new Color(1f, 0.95f, 0.75f));
        Fx.Chime(0.18f, 0.35f, 783.99f, 659.25f, 523.25f); // a soft, falling sigh
        if (doubt.TryGetComponent(out DoubtAI ai)) ai.enabled = false;
        StartCoroutine(Release(doubt.gameObject));
    }

    IEnumerator Release(GameObject go)
    {
        var r = go.GetComponent<Renderer>();
        Vector3 start = go.transform.position, s = go.transform.localScale;
        Color from = r != null ? r.material.color : Color.gray;
        var c = go.GetComponent<Combatant>();
        if (c != null) c.enabled = false; // stop its own color logic; it's no longer a combatant

        const float duration = 1.4f;
        for (float t = 0f; t < duration && go != null; t += Time.deltaTime)
        {
            float k = t / duration;
            go.transform.position = start + Vector3.up * (k * 1.8f);
            go.transform.localScale = s * Mathf.Lerp(1f, 0.3f, k);
            if (r != null) r.material.color = Color.Lerp(from, new Color(1f, 0.97f, 0.85f), Mathf.Clamp01(k * 2f));
            yield return null;
        }
        if (go == null) yield break;
        Fx.Burst(go.transform.position, new Color(1f, 0.95f, 0.8f), 35);
        ReleaseMote.Spawn(start + Vector3.up * 0.2f);
        Destroy(go);
    }

    // ------------------------------------------------------------------ song

    public const float SongCooldown = 12f;
    public const float SongGatherSeconds = 1.2f;
    float songReadyAt;
    public float SongReadyIn => Mathf.Max(0f, songReadyAt - Time.time);

    /// <summary>
    /// Glimmers near the singer gather and sing; after a short wind-up a SongField forms
    /// around the player. Called by the player (G) or by a wise Glimmer on its own.
    /// </summary>
    public bool TrySing(Transform player, string startedBy = null)
    {
        if (Time.time < songReadyAt)
        {
            if (startedBy == null) WonderHud.Toast($"The Glimmers need {SongReadyIn:0}s before they can sing again.", 1.5f);
            return false;
        }

        var singers = new List<GlimmerFighter>();
        foreach (var f in FindObjectsByType<GlimmerFighter>())
            if (!f.GetComponent<Combatant>().IsDown && Combatant.FlatDistance(f.transform.position, player.position) <= 7f)
                singers.Add(f);
        if (singers.Count == 0)
        {
            if (startedBy == null) WonderHud.Toast("No Glimmer is close enough to sing.", 1.5f);
            return false;
        }

        songReadyAt = Time.time + SongCooldown;
        foreach (var f in singers) f.BeginSinging(player, SongGatherSeconds);
        if (startedBy != null)
            CombatHud.Popup(player.position + Vector3.up * 2.8f, $"{startedBy} starts a song!", new Color(1f, 0.9f, 0.6f));
        StartCoroutine(SongAfterGather(player, singers));
        return true;
    }

    IEnumerator SongAfterGather(Transform player, List<GlimmerFighter> singers)
    {
        yield return new WaitForSeconds(SongGatherSeconds);
        int still = 0;
        foreach (var f in singers) if (f != null && !f.GetComponent<Combatant>().IsDown) still++;
        if (still == 0 || player == null) yield break; // interrupted: everyone got knocked down
        stats.songs++;
        Codex.Unlock("song");
        SongField.Create(player.position, still, player.GetComponent<Combatant>());
    }

    /// <summary>Fire meets water: area damage and blindness. Combos (multiplier > 1) are bigger.</summary>
    public void SteamBurst(Vector3 at, Combatant source, float multiplier)
    {
        stats.steamBursts++;
        float radius = 2.5f * (multiplier > 1f ? 1.6f : 1f);
        float damage = 18f * multiplier;

        Fx.Burst(at + Vector3.up * 0.5f, Color.white, Mathf.RoundToInt(70 * multiplier));
        Fx.Chime(0.04f, 0.5f, 1568f, 2093f, 1568f);
        CombatHud.Popup(at + Vector3.up * 2.2f, multiplier > 1f ? "STEAM BURST COMBO!" : "STEAM BURST!", new Color(0.85f, 0.95f, 1f), big: true);

        // Snapshot first: damage can dispel targets mid-loop
        var hit = new List<Combatant>();
        foreach (var d in Combatant.Living(Team.Doubt))
            if (Combatant.FlatDistance(d.transform.position, at) <= radius) hit.Add(d);
        foreach (var d in hit)
        {
            d.blindUntil = Time.time + 2.5f * multiplier;
            d.Soothe(damage, source); // Steam's light is Wonder, not force
        }
    }

    /// <summary>Player-called combo: Rill soaks the target, Ember ignites it a beat later.</summary>
    public bool TryCallCombo(Transform player)
    {
        if (Meter < MeterMax)
        {
            WonderHud.Toast($"Combo meter {Meter:0}/{MeterMax:0}. Deal damage to fill it.", 1.5f);
            return false;
        }

        GlimmerFighter ember = null, rill = null;
        foreach (var f in FindObjectsByType<GlimmerFighter>())
        {
            if (f.GetComponent<Combatant>().IsDown) continue;
            var g = f.GetComponent<Glimmer>();
            if (g.element == Element.Fire) ember = f;
            if (g.element == Element.Water) rill = f;
        }
        if (ember == null || rill == null)
        {
            WonderHud.Toast("Steam Burst needs both Ember and Rill on their feet.", 2f);
            return false;
        }

        // Target: the Doubt nearest to where you're facing
        Combatant target = null;
        float best = float.MaxValue;
        foreach (var d in Combatant.Living(Team.Doubt))
        {
            Vector3 to = d.transform.position - player.position; to.y = 0f;
            float score = to.magnitude + Vector3.Angle(player.forward, to) * 0.05f;
            if (score < best) { best = score; target = d; }
        }
        if (target == null) return false;

        Meter = 0f;
        CombatHud.Popup(player.position + Vector3.up * 2.6f, "Ember! Rill! Now!", new Color(1f, 0.9f, 0.5f), big: true);
        StartCoroutine(Combo(rill, ember, target));
        return true;
    }

    IEnumerator Combo(GlimmerFighter rill, GlimmerFighter ember, Combatant target)
    {
        rill.ForceCast(target, 2f);
        yield return new WaitForSeconds(0.35f);
        ember.ForceCast(target, 2f);
    }
}
