using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The Mythbook: the pause menu, written like the myth you're living.
///   Esc / Start   open (last page) / close        Q·E or LB·RB   turn pages
///   J Journal · M Map · P Party · I Inventory     W·S or D-pad   pick in a list
/// The game pauses while it's open. Pages:
///   Journal   quests, steps, hints; choose which quest to track
///   Map       the whole domain with markers; click to drop a waypoint
///   Party     heroes: level path (their skill tree), battle stats, equipment slots;
///             kindled Glimmers: trait, stats, job, energy
///   Inventory resources with where they come from and what they're for (hover)
///   Codex     everything you've met, by category; new entries are marked
///   Saves     autosave + 3 slots: save, load, delete (thumbnails, play time)
///   Options   UI size, terrain look, which HUD pieces to show (kept between sessions)
/// </summary>
public class GameMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    enum Page { Journal, Map, Party, Inventory, Codex, Saves, Options }
    static readonly string[] PageNames = { "Journal", "Map", "Party", "Inventory", "Codex", "Saves", "Options" };

    Page page = Page.Journal;
    float savedTimeScale = 1f;
    int selected;          // list selection on the current page
    string codexCategory = Codex.Categories[0];
    Vector2 scroll, scroll2;
    string confirmKey;     // "load:2", "delete:1"... a second click within a few seconds confirms
    float confirmUntil;

    void Awake() => Settings.Load();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => IsOpen = false;

    void OnDestroy()
    {
        if (IsOpen) Time.timeScale = savedTimeScale;
        IsOpen = false;
    }

    // ------------------------------------------------------------ input

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        if (FollowCamera.IsCinematic && !IsOpen) return;

        bool toggle = (kb != null && kb.escapeKey.wasPressedThisFrame && !BuildMode.ClaimsEscape) || (pad != null && pad.startButton.wasPressedThisFrame);
        bool closePad = IsOpen && pad != null && pad.buttonEast.wasPressedThisFrame;
        if (toggle || closePad) { SetOpen(!IsOpen); return; }

        if (kb != null && kb.f6Key.wasPressedThisFrame && SaveSystem.Instance != null)
            SaveSystem.Instance.Save("auto");

        if (kb != null && !BuildMode.MenuOpen)
        {
            if (kb.jKey.wasPressedThisFrame) Hotkey(Page.Journal);
            else if (kb.mKey.wasPressedThisFrame) Hotkey(Page.Map);
            else if (kb.pKey.wasPressedThisFrame) Hotkey(Page.Party);
            else if (kb.iKey.wasPressedThisFrame) Hotkey(Page.Inventory);
        }
        if (!IsOpen) return;

        int turn = 0;
        if ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame)) turn = -1;
        if ((kb != null && kb.eKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) turn = 1;
        if (turn != 0) Turn((Page)(((int)page + turn + PageNames.Length) % PageNames.Length));

        int move = 0;
        if ((kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.up.wasPressedThisFrame)) move = -1;
        if ((kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) || (pad != null && pad.dpad.down.wasPressedThisFrame)) move = 1;
        selected = Mathf.Max(0, selected + move);
    }

    void Hotkey(Page p)
    {
        if (IsOpen && page == p) { SetOpen(false); return; }
        Turn(p);
        if (!IsOpen) SetOpen(true);
    }

    void Turn(Page p)
    {
        if (page != p) { selected = 0; scroll = scroll2 = Vector2.zero; }
        page = p;
        Fx.Chime(0.05f, 0.15f, 880f);
    }

    void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        IsOpen = open;
        if (open)
        {
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            Fx.Chime(0.06f, 0.25f, 659.25f, 880f);
        }
        else
        {
            Time.timeScale = savedTimeScale;
            Fx.Chime(0.06f, 0.2f, 880f, 659.25f);
        }
    }

    // ------------------------------------------------------------ drawing

    void OnGUI()
    {
        if (!IsOpen) return;
        GUI.depth = -10;
        var size = UiKit.Begin();
        float W = size.x, H = size.y;

        UiKit.Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.02f, 0.05f, 0.72f));
        float bw = Mathf.Min(W - 40f, 940f), bh = H - 50f;
        var book = new Rect((W - bw) / 2f, 25f, bw, bh);
        UiKit.Fill(book, new Color(0.1f, 0.09f, 0.14f, 0.96f));
        UiKit.Outline(book, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.5f));

        // Page tabs
        float tw = (bw - 20f) / PageNames.Length;
        for (int i = 0; i < PageNames.Length; i++)
        {
            var tr = new Rect(book.x + 10 + i * tw, book.y + 10, tw - 6, 30);
            bool on = (int)page == i;
            UiKit.Fill(tr, on ? new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.25f) : new Color(1f, 1f, 1f, 0.05f));
            if (on) UiKit.Fill(new Rect(tr.x, tr.yMax - 2, tr.width, 2), UiKit.Gold);
            string name = PageNames[i];
            if ((Page)i == Page.Codex && Codex.UnseenCount > 0) name += UiKit.Tint($" ({Codex.UnseenCount} new)", UiKit.Gold);
            if (GUI.Button(tr, GUIContent.none, GUIStyle.none)) Turn((Page)i);
            GUI.Label(tr, name, UiKit.Text(16, bold: on, anchor: TextAnchor.MiddleCenter));
        }

        var content = new Rect(book.x + 16, book.y + 52, bw - 32, bh - 90);
        switch (page)
        {
            case Page.Journal: DrawJournal(content); break;
            case Page.Map: DrawMap(content); break;
            case Page.Party: DrawParty(content); break;
            case Page.Inventory: DrawInventory(content); break;
            case Page.Codex: DrawCodex(content); break;
            case Page.Saves: DrawSaves(content); break;
            case Page.Options:
                GUI.changed = false;
                DrawOptions(content);
                if (GUI.changed) Settings.Save();
                break;
        }

        GUI.Label(new Rect(book.x, book.yMax - 30, bw, 24),
            "<color=#BBBBBB>Q / E or LB / RB turn pages · W / S pick · Esc close · J Journal · M Map · P Party · I Inventory · F6 quick save</color>",
            UiKit.Text(13, anchor: TextAnchor.MiddleCenter));

        UiKit.DrawTooltip(size);
    }

    /// <summary>A clickable list row. Returns true if it's the selected one.</summary>
    bool Row(Rect r, int index, string text)
    {
        bool on = index == selected;
        if (on) UiKit.Fill(r, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.18f));
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { selected = index; on = true; }
        GUI.Label(new Rect(r.x + 8, r.y, r.width - 10, r.height), text, UiKit.Text(15, anchor: TextAnchor.MiddleLeft));
        return on;
    }

    static void Heading(Rect r, string text) =>
        GUI.Label(r, UiKit.Tint(text, UiKit.Gold), UiKit.Text(20, bold: true));

    // ------------------------------------------------------------ Journal

    void DrawJournal(Rect r)
    {
        var log = QuestLog.Instance;
        if (log == null || log.quests.Count == 0)
        {
            GUI.Label(r, "<i>No quests yet. The world is very quiet.</i>", UiKit.Text(16));
            return;
        }

        var ordered = new List<Quest>();
        foreach (var q in log.quests) if (!q.Complete) ordered.Add(q);
        foreach (var q in log.quests) if (q.Complete) ordered.Add(q);
        selected = Mathf.Clamp(selected, 0, ordered.Count - 1);

        var list = new Rect(r.x, r.y, 260, r.height);
        UiKit.Panel(list, 0.25f);
        for (int i = 0; i < ordered.Count; i++)
        {
            var q = ordered[i];
            string mark = q.Complete ? UiKit.Tint("+ ", new Color(0.56f, 0.82f, 0.56f)) : (q == log.Tracked ? UiKit.Tint("> ", UiKit.Gold) : "  ");
            string title = q.Complete ? $"<color=#999999>{q.title}</color>" : q.title;
            Row(new Rect(list.x, list.y + 6 + i * 30, list.width, 28), i, mark + title);
        }

        var quest = ordered[selected];
        var d = new Rect(list.xMax + 20, r.y, r.width - 280, r.height);
        Heading(new Rect(d.x, d.y, d.width, 28), quest.title);
        float y = d.y + 32;
        if (!string.IsNullOrEmpty(quest.summary))
        {
            var st = UiKit.Text(15, wrap: true);
            float h = st.CalcHeight(new GUIContent(quest.summary), d.width);
            GUI.Label(new Rect(d.x, y, d.width, h), $"<i>{quest.summary}</i>", st);
            y += h + 12;
        }

        for (int i = 0; i < quest.steps.Count; i++)
        {
            var s = quest.steps[i];
            bool current = i == quest.current;
            if (!s.complete && !current) { GUI.Label(new Rect(d.x, y, d.width, 22), "<color=#777777>-  ...</color>", UiKit.Text(15)); y += 24; continue; }
            string line = s.complete ? UiKit.Tint($"+  {s.text}", new Color(0.56f, 0.82f, 0.56f)) : UiKit.Tint($">  <b>{s.text}</b>", UiKit.Gold);
            GUI.Label(new Rect(d.x, y, d.width, 22), line, UiKit.Text(15));
            y += 24;
            if (current && !string.IsNullOrEmpty(s.hint))
            {
                var st = UiKit.Text(14, wrap: true);
                float h = st.CalcHeight(new GUIContent(s.hint), d.width - 24);
                GUI.Label(new Rect(d.x + 24, y, d.width - 24, h), $"<color=#BBBBBB><i>{s.hint}</i></color>", st);
                y += h + 6;
            }
        }

        if (!quest.Complete && quest != log.Tracked &&
            GUI.Button(new Rect(d.x, d.yMax - 34, 160, 30), "Track this quest"))
            log.Track(quest);
        else if (quest == log.Tracked && !quest.Complete)
            GUI.Label(new Rect(d.x, d.yMax - 30, d.width, 24), UiKit.Tint("Tracked: shown on the compass, maps and quest box.", UiKit.Soft), UiKit.Text(14));
    }

    // ------------------------------------------------------------ Map

    void DrawMap(Rect r)
    {
        var tex = MapTexture.Get();
        var grid = TerrainGrid.Instance;
        if (tex == null || grid == null) { GUI.Label(r, "<i>No map here.</i>", UiKit.Text(16)); return; }

        var legend = new Rect(r.xMax - 200, r.y, 200, r.height);
        var area = new Rect(r.x, r.y, r.width - 215, r.height);
        float aspect = grid.Width / (float)grid.Depth;
        float mw = Mathf.Min(area.width, area.height * aspect), mh = mw / aspect;
        var m = new Rect(area.x + (area.width - mw) / 2f, area.y + (area.height - mh) / 2f, mw, mh);
        GUI.DrawTexture(m, tex);
        UiKit.Outline(m, new Color(1f, 1f, 1f, 0.3f));

        Vector2 ToMap(Vector3 w)
        {
            var uv = MapTexture.ToUv(w);
            return new Vector2(m.x + uv.x * m.width, m.yMax - uv.y * m.height);
        }

        // Markers, with names on hover
        var e = Event.current;
        foreach (var mk in MapMarker.All)
        {
            var p = ToMap(mk.transform.position);
            UiKit.Icon(UiKit.Circle, p, 11f, mk.Color);
            if ((e.mousePosition - p).sqrMagnitude < 81f)
                GUI.tooltip = $"<b>{mk.label}</b>\n<color=#BBBBBB>{MapMarker.KindName(mk.kind)}</color>";
        }

        var log = QuestLog.Instance;
        if (log != null)
        {
            var qt = log.TrackedTarget;
            if (qt.HasValue)
            {
                var p = ToMap(qt.Value);
                UiKit.Icon(UiKit.Diamond, p, 17f, UiKit.Gold);
                if ((e.mousePosition - p).sqrMagnitude < 100f && log.Tracked?.Current != null)
                    GUI.tooltip = $"<b>Quest:</b> {log.Tracked.Current.text}";
            }
            if (log.Waypoint.HasValue) UiKit.Icon(UiKit.Diamond, ToMap(log.Waypoint.Value), 14f, new Color(0.6f, 0.95f, 1f));
        }

        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            var pp = ToMap(player.transform.position);
            UiKit.Icon(UiKit.Circle, pp, 20f, new Color(1f, 1f, 1f, 0.25f));
            UiKit.Icon(UiKit.Triangle, pp, 15f, Color.white, player.transform.eulerAngles.y);
        }

        // Click to drop / clear a waypoint
        if (e.type == EventType.MouseDown && e.button == 0 && m.Contains(e.mousePosition) && log != null)
        {
            var uv = new Vector2((e.mousePosition.x - m.x) / m.width, (m.yMax - e.mousePosition.y) / m.height);
            var world = MapTexture.FromUv(uv);
            if (log.Waypoint.HasValue && Combatant.FlatDistance(log.Waypoint.Value, world) < 2.5f) log.Waypoint = null;
            else log.Waypoint = new Vector3(world.x, grid.SurfaceY(world), world.z);
            Fx.Chime(0.05f, 0.2f, 1046.5f);
            e.Use();
        }

        // Legend
        float y = legend.y;
        Heading(new Rect(legend.x, y, legend.width, 26), "Legend"); y += 30;
        LegendRow(ref y, legend, UiKit.Circle, Color.white, "You");
        LegendRow(ref y, legend, UiKit.Diamond, UiKit.Gold, "Quest");
        LegendRow(ref y, legend, UiKit.Diamond, new Color(0.6f, 0.95f, 1f), "Your waypoint");
        foreach (MarkerKind k in System.Enum.GetValues(typeof(MarkerKind)))
            LegendRow(ref y, legend, UiKit.Circle, MapMarker.ColorOf(k), MapMarker.KindName(k));
        y += 8;
        LegendSwatch(ref y, legend, new Color(0.45f, 0.66f, 0.36f), "Land in your domain");
        LegendSwatch(ref y, legend, new Color(1f, 0.82f, 0.45f), "Edge of your domain");
        LegendSwatch(ref y, legend, new Color(0.24f, 0.2f, 0.34f), "Domain over the Hush (Outcrop here)");
        LegendSwatch(ref y, legend, new Color(0.25f, 0.36f, 0.2f), "Beyond your domain");
        LegendSwatch(ref y, legend, new Color(0.3f, 0.6f, 0.95f), "Water");
        y += 8;
        GUI.Label(new Rect(legend.x, y, legend.width, 60), "<color=#BBBBBB><i>Click the map to drop a waypoint. Click it again to clear.</i></color>", UiKit.Text(13, wrap: true));
    }

    static void LegendRow(ref float y, Rect legend, Texture2D icon, Color c, string text)
    {
        UiKit.Icon(icon, new Vector2(legend.x + 8, y + 10), 11f, c);
        GUI.Label(new Rect(legend.x + 22, y, legend.width - 22, 20), text, UiKit.Text(13));
        y += 20;
    }

    static void LegendSwatch(ref float y, Rect legend, Color c, string text)
    {
        UiKit.Fill(new Rect(legend.x + 2, y + 4, 12, 12), c);
        GUI.Label(new Rect(legend.x + 22, y, legend.width - 22, 34), text, UiKit.Text(13, wrap: true));
        y += text.Length > 24 ? 34 : 20;
    }

    // ------------------------------------------------------------ Party

    void DrawParty(Rect r)
    {
        var player = FindAnyObjectByType<SimpleIslandController>();
        var heroes = player != null ? new List<Glimmer>(player.Party) : new List<Glimmer>();
        var workers = new List<Worker>(Worker.All);
        workers.Sort((a, b) => string.CompareOrdinal(a.workerName, b.workerName));
        int total = heroes.Count + workers.Count;
        if (total == 0) { GUI.Label(r, "<i>You're alone. For now.</i>", UiKit.Text(16)); return; }
        selected = Mathf.Clamp(selected, 0, total - 1);

        var list = new Rect(r.x, r.y, 230, r.height);
        UiKit.Panel(list, 0.25f);
        float y = list.y + 6;
        GUI.Label(new Rect(list.x + 8, y, list.width, 20), UiKit.Tint("Companions", UiKit.Gold), UiKit.Text(14, bold: true)); y += 22;
        for (int i = 0; i < heroes.Count; i++)
        {
            var g = heroes[i];
            Row(new Rect(list.x, y, list.width, 28), i, $"{UiKit.Tint("•", g.color)} {g.glimmerName}  <color=#BBBBBB>Lv{g.level}</color>");
            y += 30;
        }
        if (workers.Count > 0)
        {
            y += 6;
            GUI.Label(new Rect(list.x + 8, y, list.width, 20), UiKit.Tint($"Kindled ({workers.Count})", UiKit.Gold), UiKit.Text(14, bold: true)); y += 22;
            scroll = GUI.BeginScrollView(new Rect(list.x, y, list.width, list.yMax - y), scroll, new Rect(0, 0, list.width - 16, workers.Count * 30));
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i];
                Row(new Rect(0, i * 30, list.width - 16, 28), heroes.Count + i, $"{UiKit.Tint("•", w.color)} {w.workerName}  <color=#BBBBBB>{w.kind}</color>");
            }
            GUI.EndScrollView();
        }

        var d = new Rect(list.xMax + 20, r.y, r.width - 250, r.height);
        if (selected < heroes.Count) DrawHero(d, heroes[selected], heroes[selected] == player.Active);
        else DrawWorker(d, workers[selected - heroes.Count]);
    }

    void DrawHero(Rect d, Glimmer g, bool active)
    {
        Heading(new Rect(d.x, d.y, d.width, 28), $"{g.glimmerName}  <size=15><color=#BBBBBB>{g.element} · Level {g.level}{(active ? " · active" : "")}</color></size>");
        float y = d.y + 34;
        string xp = g.NextLevelXp >= 0 ? $"XP {g.xp} / {g.NextLevelXp}" : "XP max (for now)";
        GUI.Label(new Rect(d.x, y, 200, 20), xp, UiKit.Text(14));
        float prev = g.level >= 2 ? g.levelXp[g.level - 2] : 0;
        float t = g.NextLevelXp >= 0 ? (g.xp - prev) / Mathf.Max(1f, g.NextLevelXp - prev) : 1f;
        UiKit.Bar(new Rect(d.x + 150, y + 7, 220, 8), t, g.color);
        y += 26;

        // Path: the level-by-level skill tree
        GUI.Label(new Rect(d.x, y, d.width, 22), UiKit.Tint("Path", UiKit.Gold), UiKit.Text(17, bold: true)); y += 26;
        for (int lv = 1; lv <= g.MaxLevel; lv++)
        {
            var gains = new List<string>();
            foreach (var tool in g.tools)
                if (tool != null && tool.unlockLevel == lv) gains.Add($"<b>{tool.name}</b>: {tool.description}");
            int pi = lv - 2;
            if (g.perks != null && pi >= 0 && pi < g.perks.Length && !string.IsNullOrEmpty(g.perks[pi])) gains.Add(g.perks[pi]);
            if (gains.Count == 0) gains.Add("grows stronger");

            bool have = lv <= g.level, next = lv == g.level + 1;
            Color c = have ? Color.white : next ? UiKit.Gold : new Color(0.55f, 0.55f, 0.6f);
            var node = new Rect(d.x + 4, y + 2, 16, 16);
            UiKit.Icon(UiKit.Circle, node.center, 16f, have ? g.color : new Color(1f, 1f, 1f, 0.15f));
            if (next) UiKit.Outline(node, UiKit.Gold);
            if (lv < g.MaxLevel) UiKit.Fill(new Rect(node.center.x - 1, node.yMax + 1, 2, 10), new Color(1f, 1f, 1f, 0.2f));
            var st = UiKit.Text(14, wrap: true);
            string text = $"Lv{lv}{(next ? "  (next)" : "")}:  " + string.Join("   ·   ", gains);
            float h = Mathf.Max(22f, st.CalcHeight(new GUIContent(text), d.width - 34));
            GUI.Label(new Rect(d.x + 30, y, d.width - 34, h), UiKit.Tint(text, c), st);
            y += h + 6;
        }

        // Battle
        if (g.TryGetComponent(out GlimmerFighter f))
        {
            y += 6;
            GUI.Label(new Rect(d.x, y, d.width, 22), UiKit.Tint("In battle", UiKit.Gold), UiKit.Text(17, bold: true)); y += 26;
            StatBar(ref y, d, "Speed", f.speed, "Moves and attacks faster.");
            StatBar(ref y, d, "Wisdom", f.wisdom, "Smarter choices: targets, heals, dodges, starts songs.");
        }

        // Equipment (slots are designed, not yet craftable)
        y += 8;
        GUI.Label(new Rect(d.x, y, d.width, 22), UiKit.Tint("Equipment", UiKit.Gold), UiKit.Text(17, bold: true)); y += 26;
        string[] slots = { "Charm", "Focus", "Keepsake" };
        string[] tips =
        {
            "Charm: a small crafted trinket that shapes how this Glimmer behaves (e.g. braver, calmer). Crafted at the factory. Coming soon.",
            "Focus: strengthens one tool or combo. Made from refined materials like Warmstone. Coming soon.",
            "Keepsake: something from a friend or a place you've been. Grows with Bond. Coming soon.",
        };
        for (int i = 0; i < slots.Length; i++)
        {
            var sr = new Rect(d.x + i * 110, y, 100, 56);
            UiKit.Fill(sr, new Color(1f, 1f, 1f, 0.05f));
            UiKit.Outline(sr, new Color(1f, 1f, 1f, 0.2f));
            GUI.Label(sr, new GUIContent($"<color=#999999>{slots[i]}\n<i>empty</i></color>", tips[i]), UiKit.Text(13, anchor: TextAnchor.MiddleCenter));
        }
    }

    void DrawWorker(Rect d, Worker w)
    {
        Heading(new Rect(d.x, d.y, d.width, 28), $"{w.workerName}  <size=15><color=#BBBBBB>kindled {w.kind} · {Worker.TraitText(w.trait)}</color></size>");
        float y = d.y + 36;
        GUI.Label(new Rect(d.x, y, 120, 20), new GUIContent("Level", "Grows with real work: every second of work is experience."), UiKit.Text(14));
        UiKit.Bar(new Rect(d.x + 120, y + 6, 200, 8), w.LevelProgress, UiKit.Gold);
        GUI.Label(new Rect(d.x + 330, y, d.width - 330, 20), $"<b>{w.level}</b> {w.Rank}" + (w.level < Worker.MaxLevel ? $" <color=#BBBBBB>({Mathf.CeilToInt(w.XpToNext)} s of work to go)</color>" : ""), UiKit.Text(14));
        y += 24;
        if (w.level < Worker.MaxLevel)
        {
            GUI.Label(new Rect(d.x, y, d.width, 20), $"<color=#BBBBBB>Next ({Worker.RankOf(w.level + 1)}): {Worker.PerkText(w.level + 1, w.Job)}</color>", UiKit.Text(13));
            y += 22;
        }
        y += 4;
        StatBar(ref y, d, "Speed", w.speed, "Flies and works faster.");
        StatBar(ref y, d, "Wisdom", w.wisdom, "Picks the right job first; rests before it's exhausted.");
        GUI.Label(new Rect(d.x, y, 120, 20), "Energy", UiKit.Text(14));
        UiKit.Bar(new Rect(d.x + 120, y + 6, 200, 8), w.energy, Color.Lerp(new Color(0.9f, 0.4f, 0.3f), new Color(0.5f, 0.9f, 0.5f), w.energy));
        y += 30;
        GUI.Label(new Rect(d.x, y, d.width, 22), $"Job: <b>{(w.Job != null ? w.Job.stationName : "none (give it one with [X] at a station)")}</b>", UiKit.Text(15)); y += 24;
        GUI.Label(new Rect(d.x, y, d.width, 22), $"Now: <i>{w.Intent}</i>", UiKit.Text(15)); y += 24;
        GUI.Label(new Rect(d.x, y, d.width, 22), w.SleptInBed ? "Slept in a bed: happy enough to sing." : "Slept on the ground: too tired to sing. (Build a den.)", UiKit.Text(15)); y += 24;
        GUI.Label(new Rect(d.x, y, d.width, 22), w.Fed ? "Ate a Meal before bed: tires slower, sings more." : "No supper last night. (Cook Meals at a kitchen; dens serve them.)", UiKit.Text(15)); y += 34;
        GUI.Label(new Rect(d.x, y, d.width, 22), UiKit.Tint("Trait", UiKit.Gold), UiKit.Text(17, bold: true)); y += 26;
        GUI.Label(new Rect(d.x, y, d.width, 60), TraitText(w.trait), UiKit.Text(15, wrap: true));
    }

    static string TraitText(Trait t)
    {
        switch (t)
        {
            case Trait.Diligent: return "<b>Diligent</b>: tires slowly and keeps working into the night.";
            case Trait.Sleepy: return "<b>Sleepy</b>: tires fast, and sometimes naps on the job.";
            case Trait.ShowOff: return "<b>Show-off</b>: works much faster when you're nearby, slower when you're not.";
            case Trait.Anxious: return "<b>Anxious</b>: slows down when no other Glimmer is close.";
            case Trait.Curious: return "<b>Curious</b>: wanders off to look at things, but sings more often.";
            default: return t.ToString();
        }
    }

    static void StatBar(ref float y, Rect d, string name, int value, string tip)
    {
        GUI.Label(new Rect(d.x, y, 120, 20), new GUIContent(name, tip), UiKit.Text(14));
        UiKit.Bar(new Rect(d.x + 120, y + 6, 200, 8), value / 10f, UiKit.Gold);
        GUI.Label(new Rect(d.x + 330, y, 40, 20), value.ToString(), UiKit.Text(14));
        y += 24;
    }

    // ------------------------------------------------------------ Inventory

    void DrawInventory(Rect r)
    {
        var inv = Inventory.Instance;
        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        Heading(new Rect(r.x, r.y, r.width, 28), $"Wonder  {wonder}");
        GUI.Label(new Rect(r.x + 200, r.y + 4, r.width - 200, 22), "<color=#BBBBBB><i>Spent to unfold the world and to kindle new Glimmers.</i></color>", UiKit.Text(14));

        if (inv == null) return;
        var items = new List<(string id, int count)>(inv.All());
        if (items.Count == 0) { GUI.Label(new Rect(r.x, r.y + 44, r.width, 24), "<i>Your pockets are empty.</i>", UiKit.Text(16)); return; }

        const float tile = 130f, gap = 12f;
        int cols = Mathf.Max(1, Mathf.FloorToInt((r.width + gap) / (tile + gap)));
        for (int i = 0; i < items.Count; i++)
        {
            var (id, count) = items[i];
            var info = ResourceInfo.Get(id);
            var tr = new Rect(r.x + (i % cols) * (tile + gap), r.y + 44 + (i / cols) * (tile * 0.75f + gap), tile, tile * 0.75f);
            UiKit.Fill(tr, new Color(1f, 1f, 1f, 0.06f));
            UiKit.Outline(tr, new Color(info.color.r, info.color.g, info.color.b, 0.5f));
            UiKit.Fill(new Rect(tr.x + 10, tr.y + 12, 28, 28), info.color);
            GUI.Label(new Rect(tr.x + 46, tr.y + 10, tile - 50, 34), $"<b>{count}</b>", UiKit.Text(24));
            GUI.Label(new Rect(tr.x + 10, tr.y + 50, tile - 16, 24), info.name, UiKit.Text(15));
            GUI.Label(tr, new GUIContent("", ResourceInfo.Tooltip(id)));
        }
        GUI.Label(new Rect(r.x, r.yMax - 24, r.width, 22), "<color=#BBBBBB><i>Hover an item to see where it comes from and what it's for.</i></color>", UiKit.Text(13));
    }

    // ------------------------------------------------------------ Codex

    void DrawCodex(Rect r)
    {
        // Categories
        float cx = r.x;
        foreach (var cat in Codex.Categories)
        {
            int got = 0, all = 0, fresh = 0;
            foreach (var e in Codex.In(cat)) { all++; if (e.unlocked) got++; if (e.unlocked && !e.seen) fresh++; }
            string label = $"{cat} {got}/{all}" + (fresh > 0 ? UiKit.Tint(" •", UiKit.Gold) : "");
            float w = UiKit.Text(14).CalcSize(new GUIContent(label)).x + 20f;
            var br = new Rect(cx, r.y, w, 26);
            bool on = cat == codexCategory;
            UiKit.Fill(br, on ? new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.22f) : new Color(1f, 1f, 1f, 0.05f));
            if (GUI.Button(br, GUIContent.none, GUIStyle.none)) { codexCategory = cat; selected = 0; scroll = Vector2.zero; }
            GUI.Label(br, label, UiKit.Text(14, anchor: TextAnchor.MiddleCenter));
            cx += w + 6;
        }

        var entries = new List<Codex.Entry>(Codex.In(codexCategory));
        if (entries.Count == 0) return;
        selected = Mathf.Clamp(selected, 0, entries.Count - 1);

        var list = new Rect(r.x, r.y + 36, 250, r.height - 36);
        UiKit.Panel(list, 0.25f);
        scroll = GUI.BeginScrollView(list, scroll, new Rect(0, 0, list.width - 16, entries.Count * 30 + 8));
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            string t = !e.unlocked ? "<color=#666666>???</color>" : (!e.seen ? e.title + UiKit.Tint("  new", UiKit.Gold) : e.title);
            Row(new Rect(0, 4 + i * 30, list.width - 16, 28), i, t);
        }
        GUI.EndScrollView();

        var entry = entries[selected];
        var d = new Rect(list.xMax + 20, list.y, r.width - 270, list.height);
        if (!entry.unlocked)
        {
            GUI.Label(d, "<i><color=#999999>You haven't met this yet.</color></i>", UiKit.Text(16));
            return;
        }
        entry.seen = true;
        Heading(new Rect(d.x, d.y, d.width, 28), entry.title);
        var st = UiKit.Text(16, wrap: true);
        float h = st.CalcHeight(new GUIContent(entry.text), d.width - 16);
        scroll2 = GUI.BeginScrollView(new Rect(d.x, d.y + 36, d.width, d.height - 36), scroll2, new Rect(0, 0, d.width - 16, h + 10));
        GUI.Label(new Rect(0, 0, d.width - 16, h), entry.text, st);
        GUI.EndScrollView();
    }

    // ------------------------------------------------------------ Options

    void DrawOptions(Rect r)
    {
        float y = r.y;
        Heading(new Rect(r.x, y, r.width, 28), "Display"); y += 36;

        GUI.Label(new Rect(r.x, y, 200, 24), $"Interface size  {Mathf.RoundToInt(UiKit.UserScale * 100)}%", UiKit.Text(15));
        float s = GUI.HorizontalSlider(new Rect(r.x + 220, y + 8, 240, 16), UiKit.UserScale, 0.75f, 1.4f);
        UiKit.UserScale = Mathf.Round(s * 20f) / 20f;
        y += 34;

        var grid = TerrainGrid.Instance;
        if (grid != null)
        {
            bool smooth = Toggle(ref y, r, grid.Smooth, "Smooth terrain (T)", "Gentle slopes between steps. Off: blocky columns.");
            if (smooth != grid.Smooth) grid.SetSmooth(smooth);
        }

        y += 10;
        Heading(new Rect(r.x, y, r.width, 28), "On screen"); y += 36;
        NavHud.ShowCompass = Toggle(ref y, r, NavHud.ShowCompass, "Compass", "Directions and markers along the top.");
        NavHud.ShowPipMap = Toggle(ref y, r, NavHud.ShowPipMap, "Pip map", "A small map of the land around you.");
        NavHud.ShowQuestBox = Toggle(ref y, r, NavHud.ShowQuestBox, "Quest box", "Your tracked quest's current step.");
        NavHud.ShowWorldMarkers = Toggle(ref y, r, NavHud.ShowWorldMarkers, "Quest markers in the world", "A marker over your goal, or an arrow at the screen edge.");
        WonderHud.ShowPickups = Toggle(ref y, r, WonderHud.ShowPickups, "Pickup notes", "\"+3 Fiber\" and friends, bottom left.");
        Tiredness.ShowGauges = Toggle(ref y, r, Tiredness.ShowGauges, "Energy gauges (development)", "Bars for your and your Glimmers' energy. The finished game shows only the hints (slumping, dimming).");

    }

    // ------------------------------------------------------------ Saves

    void DrawSaves(Rect r)
    {
        var saves = SaveSystem.Instance;
        bool allowed = saves != null && saves.SavingAllowed;
        GUI.Label(new Rect(r.x, r.y, r.width, 22), allowed
            ? "<color=#BBBBBB><i>Autosaves at dawn, after a Manifestation, after each quest step, and when you quit.</i></color>"
            : "<color=#FF9A8A><i>Saving isn't available in this scene (you can still load).</i></color>", UiKit.Text(14));

        float y = r.y + 30;
        float rowH = Mathf.Min(110f, (r.height - 30) / SaveSystem.Slots.Length - 8);
        foreach (var slot in SaveSystem.Slots)
        {
            var info = SaveSystem.Info(slot);
            var row = new Rect(r.x, y, r.width, rowH);
            UiKit.Fill(row, new Color(1f, 1f, 1f, 0.05f));

            var thumb = new Rect(row.x + 8, row.y + 8, (rowH - 16) * 16f / 9f, rowH - 16);
            UiKit.Fill(thumb, new Color(0f, 0f, 0f, 0.4f));
            if (info.thumbnail != null) GUI.DrawTexture(thumb, info.thumbnail, ScaleMode.ScaleAndCrop);
            UiKit.Outline(thumb, new Color(1f, 1f, 1f, 0.15f));

            float tx = thumb.xMax + 14, tw = row.width - (tx - row.x) - 250;
            string name = slot == "auto" ? "Autosave" : $"Slot {slot}";
            GUI.Label(new Rect(tx, row.y + 8, tw, 24), UiKit.Tint(name, UiKit.Gold), UiKit.Text(17, bold: true));
            if (info.exists)
            {
                GUI.Label(new Rect(tx, row.y + 32, tw, 40), info.title, UiKit.Text(15, wrap: true));
                GUI.Label(new Rect(tx, row.yMax - 26, tw, 22),
                    $"<color=#BBBBBB>{info.sceneName} · {info.savedAt} · played {SaveSystem.FormatTime(info.playSeconds)}</color>", UiKit.Text(13));
            }
            else GUI.Label(new Rect(tx, row.y + 34, tw, 22), "<color=#888888><i>Empty</i></color>", UiKit.Text(15));

            // Buttons
            float bx = row.xMax - 240, by = row.y + rowH / 2f - 14;
            if (slot != "auto" && allowed && SaveButton(new Rect(bx, by, 74, 28), "Save", "save:" + slot, info.exists))
                saves.Save(slot);
            if (info.exists && SaveButton(new Rect(bx + 80, by, 74, 28), "Load", "load:" + slot, true))
            {
                SetOpen(false);
                saves.Load(slot);
            }
            if (info.exists && SaveButton(new Rect(bx + 160, by, 74, 28), "Delete", "delete:" + slot, true))
                SaveSystem.Delete(slot);

            y += rowH + 8;
        }
    }

    /// <summary>A button that asks for a second click when `confirm` is set. True when it should act.</summary>
    bool SaveButton(Rect r, string label, string key, bool confirm)
    {
        bool armed = confirm && confirmKey == key && Time.unscaledTime < confirmUntil;
        string text = armed ? "Sure?" : label;
        UiKit.Fill(r, armed ? new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.35f) : new Color(1f, 1f, 1f, 0.1f));
        UiKit.Outline(r, new Color(1f, 1f, 1f, 0.3f));
        GUI.Label(r, text, UiKit.Text(14, anchor: TextAnchor.MiddleCenter));
        if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
        if (confirm && !armed)
        {
            confirmKey = key;
            confirmUntil = Time.unscaledTime + 3f;
            return false;
        }
        confirmKey = null;
        return true;
    }

    static bool Toggle(ref float y, Rect r, bool value, string label, string tip)
    {
        var box = new Rect(r.x, y + 2, 18, 18);
        UiKit.Fill(box, new Color(1f, 1f, 1f, 0.1f));
        UiKit.Outline(box, new Color(1f, 1f, 1f, 0.4f));
        if (value) UiKit.Fill(new Rect(box.x + 4, box.y + 4, 10, 10), UiKit.Gold);
        var hit = new Rect(r.x, y, 420, 24);
        if (GUI.Button(hit, new GUIContent("", tip), GUIStyle.none)) value = !value;
        GUI.Label(new Rect(r.x + 28, y, 390, 24), label, UiKit.Text(15));
        y += 28;
        return value;
    }
}
