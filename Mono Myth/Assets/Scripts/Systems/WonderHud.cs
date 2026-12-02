using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The main HUD (IMGUI). Layout:
///   top left      Wonder + resources
///   top center    compass (NavHud) · toasts just below it
///   top right     pip map, clock, quest box (NavHud)
///   bottom left   pickup notes ("+3 Fiber", "Codex: Wonder") above the companion card
///                 (party, active Glimmer's level/XP, tool, next unlock)
///   bottom center interaction prompt, build-mode line
///   bottom        key hints; F1 shows the full controls sheet
/// </summary>
public class WonderHud : MonoBehaviour
{
    public static bool ShowPickups = true;

    static string toast;
    static float toastUntil;

    class Note { public string key, text; public int amount; public Color color; public float time; }
    static readonly List<Note> notes = new List<Note>();

    SimpleIslandController player;
    bool showControls;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { toast = null; notes.Clear(); ShowPickups = true; }

    public static void Toast(string message, float seconds = 3f)
    {
        toast = message;
        toastUntil = Time.unscaledTime + seconds;
        Debug.Log(message);
    }

    /// <summary>A small note in the pickup feed (bottom left).</summary>
    public static void Notify(string text, Color color) => AddNote(text, text, 0, color);

    /// <summary>"+n Thing" note; repeated pickups of the same thing add up.</summary>
    public static void NotifyAmount(string thing, int amount, Color color) => AddNote(thing, thing, amount, color);

    static void AddNote(string key, string text, int amount, Color color)
    {
        float now = Time.unscaledTime;
        foreach (var n in notes)
            if (n.key == key && amount != 0 && now - n.time < 2.5f) { n.amount += amount; n.time = now; return; }
        notes.Add(new Note { key = key, text = text, amount = amount, color = color, time = now });
        if (notes.Count > 6) notes.RemoveAt(0);
    }

    void OnEnable()
    {
        Inventory.Added += OnAdded;
        Codex.Unlocked += OnCodex;
    }

    void OnDisable()
    {
        Inventory.Added -= OnAdded;
        Codex.Unlocked -= OnCodex;
    }

    static void OnAdded(string id, int amount) => NotifyAmount(ResourceInfo.Get(id).name, amount, ResourceInfo.Get(id).color);
    static void OnCodex(Codex.Entry e) => Notify($"Codex: {e.title}", UiKit.Gold);

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) showControls = !showControls;
    }

    void OnGUI()
    {
        GUI.depth = 10;
        var size = UiKit.Begin();
        float W = size.x, H = size.y;
        if (player == null) player = FindAnyObjectByType<SimpleIslandController>();
        if (GameMenu.IsOpen) return;

        DrawStatus();
        DrawToast(W);

        if (FollowCamera.IsCinematic) return;
        DrawCompanions(H);
        if (ShowPickups) DrawNotes(H);
        DrawPrompt(W, H);
        DrawHints(W, H);
        if (showControls) DrawControls(W, H);
    }

    // ------------------------------------------------------------ pieces

    void DrawStatus()
    {
        var chips = new List<(string id, int count)>();
        if (Inventory.Instance != null) chips.AddRange(Inventory.Instance.All());
        const int perRow = 3;
        int rows = Mathf.CeilToInt(chips.Count / (float)perRow);
        var r = new Rect(10, 10, 330, 44 + rows * 24);
        UiKit.Panel(r);

        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        UiKit.Icon(UiKit.Diamond, new Vector2(r.x + 18, r.y + 22), 16f, new Color(1f, 0.85f, 1f));
        GUI.Label(new Rect(r.x + 32, r.y + 4, 290, 36), $"Wonder  <b>{wonder}</b>", UiKit.Text(24));

        for (int i = 0; i < chips.Count; i++)
        {
            var (id, count) = chips[i];
            var info = ResourceInfo.Get(id);
            float x = r.x + 10 + (i % perRow) * 106, y = r.y + 44 + (i / perRow) * 24;
            UiKit.Fill(new Rect(x, y + 5, 12, 12), info.color);
            GUI.Label(new Rect(x + 16, y, 90, 22), $"{info.name} <b>{count}</b>", UiKit.Text(14));
        }
    }

    static void DrawToast(float W)
    {
        if (toast == null || Time.unscaledTime >= toastUntil) return;
        float w = Mathf.Min(W - 380f, 620f);
        var st = UiKit.Text(19, anchor: TextAnchor.MiddleCenter, wrap: true);
        float h = st.CalcHeight(new GUIContent(toast), w - 20f) + 12f;
        var r = new Rect(W / 2f - w / 2f, 62f, w, h);
        float fade = Mathf.Clamp01(toastUntil - Time.unscaledTime);
        UiKit.Panel(r, 0.45f * fade);
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.Label(new Rect(r.x + 10, r.y + 6, w - 20, h - 12), toast, st);
        GUI.color = old;
    }

    void DrawCompanions(float H)
    {
        if (player == null || player.Party.Count == 0) return;
        var a = player.Active;
        var r = new Rect(10, H - 172, 470, 112);
        UiKit.Panel(r);

        // Party chips
        float x = r.x + 10;
        foreach (var g in player.Party)
        {
            bool on = g == a;
            string lv = g.EffectiveLevel < g.level ? $"Lv{g.level}<color=#9AA6D8>→{g.EffectiveLevel} (tired)</color>" : $"Lv{g.level}";
            string text = on ? $"<b>{g.glimmerName} {lv}</b>" : $"{g.glimmerName} {lv}";
            float w = UiKit.Text(14).CalcSize(new GUIContent(text)).x + 26;
            var cr = new Rect(x, r.y + 8, w, 22);
            UiKit.Fill(cr, on ? new Color(g.color.r, g.color.g, g.color.b, 0.35f) : new Color(1f, 1f, 1f, 0.07f));
            UiKit.Icon(UiKit.Circle, new Vector2(cr.x + 10, cr.center.y), 9f, g.color);
            GUI.Label(new Rect(cr.x + 18, cr.y, w - 18, 22), text, UiKit.Text(14, anchor: TextAnchor.MiddleLeft));
            x += w + 6;
        }
        if (player.Party.Count > 1) GUI.Label(new Rect(x + 4, r.y + 8, 120, 22), "<color=#BBBBBB>[Q] switch</color>", UiKit.Text(13, anchor: TextAnchor.MiddleLeft));
        if (a == null) return;

        // Active Glimmer: XP, tool, next unlock
        float prev = a.level >= 2 ? a.levelXp[a.level - 2] : 0;
        float t = a.NextLevelXp >= 0 ? (a.xp - prev) / Mathf.Max(1f, a.NextLevelXp - prev) : 1f;
        string xp = a.NextLevelXp >= 0 ? $"XP {a.xp}/{a.NextLevelXp}" : "XP max";
        GUI.Label(new Rect(r.x + 10, r.y + 34, 120, 20), xp, UiKit.Text(13));
        UiKit.Bar(new Rect(r.x + 100, r.y + 41, 150, 6), t, a.color);

        var tool = a.SelectedTool;
        string toolLine = tool != null
            ? $"Tool: <b>{tool.name}</b>  <color=#CCCCCC>{tool.description}</color>"
            : "<color=#BBBBBB>No tools yet</color>";
        GUI.Label(new Rect(r.x + 10, r.y + 56, r.width - 20, 22), toolLine, UiKit.Text(15));
        GUI.Label(new Rect(r.x + 10, r.y + 80, r.width - 20, 22),
            $"<color=#BBBBBB><i>Next: {a.NextUnlockHint()}</i></color>   <color=#888888>[F] use · [R] next tool</color>", UiKit.Text(13));
    }

    static void DrawNotes(float H)
    {
        float now = Time.unscaledTime;
        notes.RemoveAll(n => now - n.time > 3.5f);
        float y = H - 200;
        for (int i = notes.Count - 1; i >= 0; i--)
        {
            var n = notes[i];
            float age = now - n.time;
            float alpha = Mathf.Clamp01(3.5f - age) * Mathf.Clamp01(age * 6f + 0.3f);
            string text = n.amount != 0 ? $"{(n.amount > 0 ? "+" : "")}{n.amount} {n.text}" : n.text;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float w = UiKit.Text(15).CalcSize(new GUIContent(text)).x + 30;
            UiKit.Panel(new Rect(10, y, w, 22), 0.4f);
            UiKit.Fill(new Rect(10, y, 4, 22), n.color);
            GUI.Label(new Rect(20, y, w, 22), text, UiKit.Text(15, anchor: TextAnchor.MiddleLeft));
            GUI.color = old;
            y -= 26;
        }
    }

    void DrawPrompt(float W, float H)
    {
        if (!string.IsNullOrEmpty(BuildMode.Line))
            GUI.Label(new Rect(W / 2f - 300, H - 240, 600, 30), BuildMode.Line, UiKit.Text(17, anchor: TextAnchor.MiddleCenter, wrap: true));

        if (player == null) return;
        string line = !string.IsNullOrEmpty(player.Prompt) ? player.Prompt : player.ToolProblem;
        if (string.IsNullOrEmpty(line)) return;
        var st = UiKit.Text(19, anchor: TextAnchor.MiddleCenter, wrap: true);
        float w = Mathf.Min(W - 520f, 560f);
        w = Mathf.Max(w, 320f);
        float h = st.CalcHeight(new GUIContent(line), w - 20) + 10;
        var r = new Rect(W / 2f - w / 2f, H - 200 - h / 2f, w, h);
        UiKit.Panel(r, 0.35f);
        GUI.Label(r, line, st);
    }

    static void DrawHints(float W, float H)
    {
        if (SandboxDebug.Instance != null)
            GUI.Label(new Rect(14, H - 52, W - 28, 22), UiKit.Tint(SandboxDebug.Instance.Help, UiKit.Gold), UiKit.Text(14));
        GUI.Label(new Rect(14, H - 28, W - 28, 22),
            "<color=#CCCCCC>Esc Mythbook · J journal · M map · P party · I inventory · F1 controls</color>", UiKit.Text(14));
    }

    static void DrawControls(float W, float H)
    {
        string[] lines =
        {
            "<b>Moving</b>",
            "WASD / left stick  move (swim in deep water)",
            "Backspace / Select  return to the start",
            "",
            "<b>Your Glimmers</b>",
            "Q / shoulders  switch active Glimmer",
            "F / West  use the active tool on the highlighted cell",
            "R / D-pad right  next tool",
            "E / South  interact (talk, harvest, tend...)",
            "X / North  second action (assign a worker, kindle at the hearth)",
            "B / D-pad up  build mode (where there's something to build)",
            "T  blocky / smooth terrain",
            "",
            "<b>The Mythbook</b>",
            "Esc / Start  open or close     Q·E / LB·RB  turn pages",
            "J journal · M map (click to drop a waypoint) · P party · I inventory",
            "",
            "<b>Battle</b> (combat prototype)",
            "Space  swing · C combo · G Glimmer song",
        };
        float w = 520, h = lines.Length * 21 + 50;
        var r = new Rect(W / 2f - w / 2f, H / 2f - h / 2f, w, h);
        UiKit.Fill(r, new Color(0.08f, 0.07f, 0.12f, 0.93f));
        UiKit.Outline(r, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.6f));
        GUI.Label(new Rect(r.x + 16, r.y + 8, w, 24), UiKit.Tint("<b>Controls</b>   <size=13>(F1 to close)</size>", UiKit.Gold), UiKit.Text(18));
        for (int i = 0; i < lines.Length; i++)
            GUI.Label(new Rect(r.x + 18, r.y + 38 + i * 21, w - 30, 21), lines[i], UiKit.Text(14));
    }
}
