using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Everyone gets tired (docs/HOMES.md). You and your hero Glimmers have energy, 0..1:
///   - it drains slowly while you're awake (a full day and a bit), and with every tool use;
///   - low energy shows, rather than being a number: you slow down and slump, Glimmers dim,
///     sink and bob lazily. Nobody is ever too tired to act: a worn-out character works like a
///     level-1 one (below 30% its level slips back, at 0% it's level 1: fewer tools, smaller
///     reach, slower kindled workers, no job perks);
///   - sleep restores it: a sleeping bag (one use, anywhere) restores a little, a cot (three
///     uses) more, a bed in a finished house all of it and you wake "well rested".
/// The gauges are a development aid (Options: "Tiredness gauges"); the final game shows only
/// the hints. Kindled workers already have their own energy and beds (Worker, Beds).
///
/// Off unless the level turns it on (Tiredness.Enabled), until every level has places to sleep.
/// Sleep with a sleeping bag: Z / D-pad down. Cots and beds: [E] on them.
/// </summary>
public class Tiredness : MonoBehaviour
{
    public static Tiredness Instance { get; private set; }
    public static bool Enabled;
    public static bool ShowGauges = true;
    /// <summary>Asleep (fading out, time passing): the player can't act.</summary>
    public static bool Sleeping { get; private set; }

    [Range(0f, 1f)] public float playerEnergy = 1f;
    public bool wellRested;

    [Tooltip("Energy lost per in-game day awake (you and your Glimmers).")]
    public float drainPerDay = 0.75f;
    public const float ToolCost = 0.015f, HearthCost = 0.03f;

    // Sleep quality: how much energy each place restores
    public const float BagRest = 0.6f, CotRest = 0.85f, BedRest = 1f;

    SimpleIslandController player;
    Transform body;
    Vector3 bodyScale;
    float fade;          // 0..1 black
    string fadeText = "";
    int lastYawnBand = 3;
    readonly System.Collections.Generic.Dictionary<Glimmer, int> shownLevel = new System.Collections.Generic.Dictionary<Glimmer, int>();

    public static int NightsInBag, NightsOnCot, NightsInBed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; Enabled = false; Sleeping = false; NightsInBag = NightsOnCot = NightsInBed = 0; }

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) { Instance = null; Sleeping = false; } }

    SimpleIslandController Player
    {
        get
        {
            if (player == null)
            {
                player = FindAnyObjectByType<SimpleIslandController>();
                if (player != null)
                {
                    body = player.transform.Find("Body");
                    if (body != null) bodyScale = body.localScale;
                }
            }
            return player;
        }
    }

    // ------------------------------------------------------------ effects other systems ask about

    /// <summary>Your walking speed multiplier (slower when you're worn out).</summary>
    public static float SpeedFactor
    {
        get
        {
            if (!Enabled || Instance == null) return 1f;
            float e = Instance.playerEnergy;
            return e >= 0.3f ? 1f : Mathf.Lerp(0.55f, 1f, e / 0.3f);
        }
    }

    public const float TiredBelow = 0.3f;

    /// <summary>
    /// The level a character works at, given its energy: its real level down to 30%, then
    /// slipping back to level 1 at 0%. Never lower than 1: tired, never helpless.
    /// </summary>
    public static int EffectiveLevel(int level, float energy)
    {
        if (!Enabled || level <= 1 || energy >= TiredBelow) return level;
        return 1 + Mathf.FloorToInt((level - 1) * Mathf.Clamp01(energy / TiredBelow));
    }

    public static void Spend(Glimmer g, float amount)
    {
        if (!Enabled || g == null) return;
        float factor = Instance != null && Instance.wellRested ? 0.7f : 1f;
        g.energy = Mathf.Max(0f, g.energy - amount * factor);
        if (Instance != null) Instance.playerEnergy = Mathf.Max(0f, Instance.playerEnergy - amount * 0.35f * factor);
    }

    // ------------------------------------------------------------ the day

    void Update()
    {
        var p = Player;
        if (!Enabled || p == null) return;

        if (!Sleeping)
        {
            float days = DayClock.Days(Time.deltaTime) * (wellRested ? 0.7f : 1f);
            playerEnergy = Mathf.Max(0f, playerEnergy - days * drainPerDay);
            foreach (var g in p.Party) g.energy = Mathf.Max(0f, g.energy - days * drainPerDay * 0.8f);
            if (playerEnergy < 0.5f) wellRested = false;

            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool sleepKey = (kb != null && kb.zKey.wasPressedThisFrame) || (pad != null && pad.dpad.down.wasPressedThisFrame);
            if (sleepKey && !GameMenu.IsOpen && !BuildMode.MenuOpen && !FollowCamera.IsCinematic) UseSleepingBag();
        }

        Hints(p);
    }

    /// <summary>Show tiredness without numbers: slump, sway, yawns; dim, sinking Glimmers.</summary>
    void Hints(SimpleIslandController p)
    {
        float e = playerEnergy;
        if (body != null)
        {
            float slump = Mathf.Clamp01((0.35f - e) / 0.35f); // 0 above 35%, 1 when empty
            body.localScale = new Vector3(bodyScale.x, bodyScale.y * (1f - 0.12f * slump), bodyScale.z);
            body.localPosition = new Vector3(Mathf.Sin(Time.time * 1.3f) * 0.06f * slump, 0.9f - 0.1f * slump, 0f);
        }

        int band = e < 0.1f ? 0 : e < 0.25f ? 1 : e < 0.45f ? 2 : 3;
        if (band < lastYawnBand && !Sleeping)
        {
            string msg = band == 2 ? "*yawn* Getting tired." : band == 1 ? "*big yawn* You're worn out: you'll slow down soon." : "You can barely keep your eyes open. Find somewhere to sleep.";
            WonderHud.Toast(msg, 3f);
            if (p.Active != null) Fx.Burst(p.transform.position + Vector3.up * 1.9f, new Color(0.75f, 0.8f, 1f), 6);
        }
        lastYawnBand = band;
        if (e < 0.25f && Random.value < 0.004f) Fx.Burst(p.transform.position + Vector3.up * 1.9f, new Color(0.75f, 0.8f, 1f), 3);

        foreach (var g in p.Party)
        {
            if (g.TryGetComponent(out Light l)) l.intensity = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(g.energy / 0.5f));
            // Say so when a Glimmer slips back a level (and when it's itself again)
            int eff = g.EffectiveLevel;
            if (!shownLevel.TryGetValue(g, out int was)) was = eff;
            if (eff < was && !Sleeping) WonderHud.Toast(eff == 1 && g.level > 1
                ? $"{g.glimmerName} is worn out: working like a beginner (Lv1) until it rests."
                : $"{g.glimmerName} is tiring: working at Lv{eff}.", 3f);
            shownLevel[g] = eff;
        }
    }

    // ------------------------------------------------------------ sleeping

    public void UseSleepingBag()
    {
        var inv = Inventory.Instance;
        if (inv == null || inv.Count(Res.SleepingBag) == 0)
        {
            WonderHud.Toast("No sleeping bag. Craft one in the build menu ([B], Craft tab): 3 Fiber.", 3f);
            return;
        }
        if (playerEnergy > 0.9f && AllGlimmersFresh()) { WonderHud.Toast("You're not tired yet.", 2f); return; }
        inv.TrySpend(Res.SleepingBag, 1);
        NightsInBag++;
        Codex.Unlock("sleep");
        Sleep(BagRest, "on a sleeping bag", false);
    }

    bool AllGlimmersFresh()
    {
        var p = Player;
        if (p == null) return true;
        foreach (var g in p.Party) if (g.energy < 0.9f) return false;
        return true;
    }

    /// <summary>Go to sleep: fade out, let time pass, wake up restored by `rest`.</summary>
    public void Sleep(float rest, string where, bool restful)
    {
        if (Sleeping) return;
        StartCoroutine(SleepRoutine(rest, where, restful));
    }

    IEnumerator SleepRoutine(float rest, string where, bool restful)
    {
        Sleeping = true;
        fadeText = "Zzz…";
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f) { fade = t; yield return null; }
        fade = 1f;

        // Night: sleep till dawn. Day: a nap (a few hours)
        var clock = DayClock.Instance;
        string slept = "a nap";
        if (clock != null)
        {
            bool night = !DayClock.IsDay || clock.timeOfDay > 0.7f;
            slept = night ? "the night" : "a nap";
            clock.SkipTo(night ? 0.27f : clock.timeOfDay + 0.15f);
        }

        playerEnergy = Mathf.Min(1f, playerEnergy + rest);
        var p = Player;
        if (p != null) foreach (var g in p.Party) g.energy = Mathf.Min(1f, g.energy + rest);
        wellRested = restful;
        lastYawnBand = 3;
        yield return new WaitForSecondsRealtime(0.6f);

        fadeText = "";
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.8f) { fade = t; yield return null; }
        fade = 0f;
        Sleeping = false;
        string bonus = restful ? " You feel <b>well rested</b> (you'll tire slower today)." : "";
        WonderHud.Toast($"You slept {slept} {where}.{bonus}", 3.5f);
        SaveSystem.Instance?.RequestAutosave();
    }

    // ------------------------------------------------------------ drawing

    void OnGUI()
    {
        if (!Enabled) return;
        GUI.depth = 2;
        var size = UiKit.Begin();
        if (fade > 0f)
        {
            UiKit.Fill(new Rect(0, 0, size.x, size.y), new Color(0.02f, 0.02f, 0.06f, fade));
            if (fadeText != "") GUI.Label(new Rect(0, size.y / 2f - 20, size.x, 40), $"<color=#C8CCFF>{fadeText}</color>", UiKit.Text(26, anchor: TextAnchor.MiddleCenter));
        }
        if (!ShowGauges || GameMenu.IsOpen || Player == null) return;

        // Development gauges (left side, under the resources)
        float x = 14f, y = size.y * 0.42f;
        UiKit.Panel(new Rect(x - 6, y - 4, 190, 26 + 18 * (player.Party.Count + 1)), 0.3f);
        GUI.Label(new Rect(x, y, 180, 18), "<color=#999999>Energy (dev)</color>", UiKit.Text(12)); y += 18;
        Gauge(x, ref y, wellRested ? "You (rested)" : "You", playerEnergy);
        foreach (var g in player.Party) Gauge(x, ref y, g.glimmerName, g.energy);
    }

    static void Gauge(float x, ref float y, string name, float e)
    {
        GUI.Label(new Rect(x, y, 70, 18), name, UiKit.Text(13));
        UiKit.Bar(new Rect(x + 72, y + 6, 100, 7), e, Color.Lerp(new Color(0.9f, 0.4f, 0.3f), new Color(0.5f, 0.9f, 0.5f), e));
        y += 18;
    }
}
