using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Saving and loading (docs/UI_AND_NAVIGATION.md "Saving").
///   Slots: "auto" (autosave) and "1".."3" (manual), each a JSON file + a PNG thumbnail in
///   Application.persistentDataPath/saves. A save remembers its scene.
///   Load = reload that scene (its LevelBootstrap rebuilds the level as usual), then lay the
///   saved state over it. Objects that existed when the level was built are matched by
///   type + starting position: the save says whether each is still there, active, and (if it
///   implements ISaveState) its own state. Things you made (plots, stations, dens, kindled
///   Glimmers) are saved and recreated.
///   Autosave: at dawn, after a Manifestation, after a quest step, and on quit (never more than
///   every 20 s, never in a cinematic, never in scenes that opt out like the combat prototype).
/// </summary>
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    public static readonly string[] Slots = { "auto", "1", "2", "3" };

    public bool SavingAllowed { get; private set; }
    public float PlaySeconds { get; private set; }

    static SaveData pending;          // survives the scene reload
    static float pendingPlaySeconds;

    // Objects present when the level was built, by stable key
    readonly Dictionary<string, Component> baseline = new Dictionary<string, Component>();
    float lastAutosave = -999f, autosaveDue = -1f, loadedAt = -999f;
    float overlay; // 1 = black, fades out after a load

    static string Dir => Path.Combine(Application.persistentDataPath, "saves");
    static string JsonPath(string slot) => Path.Combine(Dir, $"slot_{slot}.json");
    static string PngPath(string slot) => Path.Combine(Dir, $"slot_{slot}.png");
    static readonly Dictionary<string, SlotInfo> slotCache = new Dictionary<string, SlotInfo>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { pending = null; slotCache.Clear(); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (pending != null) overlay = 1f;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnEnable() => DayClock.NewDay += OnNewDay;
    void OnDisable() => DayClock.NewDay -= OnNewDay;

    void OnNewDay(int day) => RequestAutosave();

    // ------------------------------------------------------------ level hook

    /// <summary>Called by LevelBootstrap right after Build().</summary>
    public static void OnLevelBuilt(LevelBootstrap level)
    {
        var s = Instance;
        if (s == null) return;
        s.SavingAllowed = level.AllowSaving;
        s.TakeBaseline();
        if (pending != null) s.StartCoroutine(s.ApplyNextFrame());
    }

    void TakeBaseline()
    {
        baseline.Clear();
        foreach (var it in FindObjectsByType<Interactable>(FindObjectsInactive.Include))
        {
            string key = KeyOf(it);
            int n = 2;
            while (baseline.ContainsKey(key)) key = KeyOf(it) + "#" + n++;
            baseline[key] = it;
        }
    }

    static string KeyOf(Component c)
    {
        var p = c.transform.position;
        return $"{c.GetType().Name}@{p.x:0.0},{p.z:0.0}";
    }

    // ------------------------------------------------------------ autosave

    public void RequestAutosave()
    {
        if (!SavingAllowed) return;
        autosaveDue = Time.unscaledTime + 1f; // let the moment settle first
    }

    void Update()
    {
        if (!GameMenu.IsOpen) PlaySeconds += Time.unscaledDeltaTime;
        overlay = pending == null ? Mathf.MoveTowards(overlay, 0f, Time.unscaledDeltaTime * 2.5f) : 1f;

        if (autosaveDue > 0f && Time.unscaledTime >= autosaveDue && !FollowCamera.IsCinematic)
        {
            autosaveDue = -1f;
            if (Time.unscaledTime - lastAutosave > 20f && Time.unscaledTime - loadedAt > 5f) Autosave();
        }
    }

    void LateUpdate()
    {
        if (queuedSlot == null) return;
        string slot = queuedSlot;
        queuedSlot = null;
        Save(slot, queuedQuiet);
    }

    void OnApplicationQuit()
    {
        if (SavingAllowed && pending == null) Save("auto", quiet: true);
    }

    void Autosave()
    {
        lastAutosave = Time.unscaledTime;
        if (Save("auto", quiet: true)) WonderHud.Notify("Autosaved", UiKit.Soft);
    }

    // ------------------------------------------------------------ saving

    string queuedSlot;
    bool queuedQuiet;

    public bool Save(string slot, bool quiet = false)
    {
        if (!SavingAllowed) { if (!quiet) WonderHud.Toast("Saving isn't available here.", 2f); return false; }
        if (Event.current != null)
        {
            // Called from a menu button (inside OnGUI): render the thumbnail after the frame's GUI pass
            queuedSlot = slot;
            queuedQuiet = quiet;
            return true;
        }
        try
        {
            var data = Capture();
            Directory.CreateDirectory(Dir);
            File.WriteAllText(JsonPath(slot), JsonUtility.ToJson(data));
            var thumb = Thumbnail();
            if (thumb != null) { File.WriteAllBytes(PngPath(slot), thumb.EncodeToPNG()); Destroy(thumb); }
            slotCache.Remove(slot);
            if (!quiet) { WonderHud.Toast(slot == "auto" ? "Saved." : $"Saved to slot {slot}.", 2f); Fx.Chime(0.06f, 0.3f, 659.25f, 987.77f); }
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            WonderHud.Toast("Couldn't save (see Console).", 3f);
            return false;
        }
    }

    SaveData Capture()
    {
        var d = new SaveData();
        var scene = SceneManager.GetActiveScene();
        d.scenePath = scene.path;
        d.sceneName = scene.name;
        d.savedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        d.playSeconds = PlaySeconds;

        var grid = TerrainGrid.Instance;
        if (grid != null) d.terrain = grid.CaptureState();

        if (Inventory.Instance != null)
            foreach (var (id, count) in Inventory.Instance.All()) d.inventory.Add(new ResCount { id = id, count = count });
        d.wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;

        var player = FindAnyObjectByType<SimpleIslandController>();
        if (player != null)
        {
            d.playerPos = player.transform.position;
            d.playerYaw = player.transform.eulerAngles.y;
            for (int i = 0; i < player.Party.Count; i++)
            {
                var g = player.Party[i];
                d.party.Add(new GlimmerState { name = g.glimmerName, level = g.level, xp = g.xp, bond = g.bond, selectedTool = g.selectedTool, energy = g.energy });
                if (g == player.Active) d.activeIndex = i;
            }
        }

        if (DayClock.Instance != null)
        {
            d.hasClock = true;
            d.day = DayClock.Instance.Day;
            d.timeOfDay = DayClock.Instance.timeOfDay;
        }

        foreach (var kv in baseline)
        {
            var c = kv.Value;
            var k = new KeyedState { key = kv.Key, present = c != null };
            if (c != null)
            {
                k.active = c.gameObject.activeSelf;
                if (c is ISaveState s) k.state = s.CaptureState();
            }
            d.keyed.Add(k);
        }

        foreach (var st in Station.All)
        {
            var ss = new StationState { type = st.GetType().Name, pos = st.transform.position };
            if (st is Workshop ws) { ss.recipe = ws.Recipe.id; ss.inputs = ws.CaptureInputs(); ss.outputs = ws.CaptureOutputs(); }
            if (st is WateringPost wp) ss.recipe = wp.Kind.id;
            d.stations.Add(ss);
        }
        foreach (var p in FarmPlot.All)
            d.plots.Add(new PlotState
            {
                pos = p.transform.position, planted = p.Planted, ripe = p.Ripe, wilted = p.Wilted, handTended = p.HandTended,
                growth = p.Growth, waterLeft = p.WaterLeft, dryDays = p.DryDays, crop = (int)p.Crop,
            });
        foreach (var den in Den.All) d.dens.Add(den.transform.position);
        foreach (var w in Worker.All)
            d.workers.Add(new WorkerState
            {
                name = w.workerName, kind = w.kind, element = (int)w.element, color = w.color, trait = (int)w.trait,
                speed = w.speed, wisdom = w.wisdom, energy = w.energy, fed = w.Fed, level = w.level, xp = w.xp, pos = w.transform.position,
                hasJob = w.Job != null, jobType = w.Job != null ? w.Job.GetType().Name : null,
                jobPos = w.Job != null ? w.Job.transform.position : Vector3.zero,
            });

        var log = QuestLog.Instance;
        if (log != null)
        {
            foreach (var q in log.quests) d.quests.Add(new QuestState { id = q.id, current = q.current });
            d.trackedQuest = log.Tracked?.id;
            d.hasWaypoint = log.Waypoint.HasValue;
            if (log.Waypoint.HasValue) d.waypoint = log.Waypoint.Value;
        }

        foreach (var e in Codex.All)
        {
            if (e.unlocked) d.codexUnlocked.Add(e.id);
            if (e.seen) d.codexSeen.Add(e.id);
        }
        d.factoryStats = FactoryStats.Capture();

        foreach (var f in Foundation.All)
            if (f != null) d.foundations.Add(new FoundationState { pos = f.transform.position, floor = f.Floor });
        foreach (var piece in HomePiece.All)
            if (piece != null) d.pieces.Add(new PieceState { kind = (int)piece.Kind, pos = piece.transform.position, uses = piece.UsesLeft });
        var tired = Tiredness.Instance;
        if (tired != null)
        {
            d.hasEnergy = true;
            d.playerEnergy = tired.playerEnergy;
            d.wellRested = tired.wellRested;
        }
        d.nightsInBag = Tiredness.NightsInBag; d.nightsOnCot = Tiredness.NightsOnCot; d.nightsInBed = Tiredness.NightsInBed;
        d.title = Title();
        return d;
    }

    static string Title()
    {
        string t = "";
        if (DayClock.Instance != null) t = $"Day {DayClock.Instance.Day} · ";
        var q = QuestLog.Instance != null ? QuestLog.Instance.Tracked : null;
        if (q != null) t += q.Complete ? $"{q.title} (complete)" : $"{q.title}: {q.Current.text}";
        else t += SceneManager.GetActiveScene().name;
        return t;
    }

    /// <summary>A small picture of the world (just the 3D view, no HUD or menu).</summary>
    static Texture2D Thumbnail()
    {
        var cam = Camera.main;
        if (cam == null) return null;
        var rt = RenderTexture.GetTemporary(320, 180, 24);
        var prevActive = RenderTexture.active;
        try
        {
            var request = new RenderPipeline.StandardRequest();
            if (RenderPipeline.SupportsRenderRequest(cam, request))
            {
                request.destination = rt;
                RenderPipeline.SubmitRenderRequest(cam, request);
            }
            else
            {
                var prevTarget = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = prevTarget;
            }
            RenderTexture.active = rt;
            var tex = new Texture2D(320, 180, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
            tex.Apply();
            return tex;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Save thumbnail failed: " + e.Message);
            return null;
        }
        finally
        {
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
        }
    }

    // ------------------------------------------------------------ loading

    public static bool Exists(string slot) => File.Exists(JsonPath(slot));

    public void Load(string slot)
    {
        if (!Exists(slot)) return;
        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(File.ReadAllText(JsonPath(slot))); }
        catch (System.Exception e) { Debug.LogException(e); WonderHud.Toast("That save couldn't be read.", 3f); return; }

        pending = data;
        pendingPlaySeconds = data.playSeconds;
        LevelBootstrap.AllowRebuild();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            string.IsNullOrEmpty(data.scenePath) ? SceneManager.GetActiveScene().path : data.scenePath,
            new LoadSceneParameters(LoadSceneMode.Single));
#else
        if (string.IsNullOrEmpty(data.scenePath)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        else SceneManager.LoadScene(data.scenePath);
#endif
    }

    public static void Delete(string slot)
    {
        if (File.Exists(JsonPath(slot))) File.Delete(JsonPath(slot));
        if (File.Exists(PngPath(slot))) File.Delete(PngPath(slot));
        slotCache.Remove(slot);
    }

    IEnumerator ApplyNextFrame()
    {
        yield return null; // let every object's Start run first (markers, labels)
        var data = pending;
        try { Apply(data); }
        catch (System.Exception e) { Debug.LogException(e); WonderHud.Toast("Some of that save couldn't be restored (see Console).", 4f); }
        pending = null;
        PlaySeconds = pendingPlaySeconds;
        loadedAt = Time.unscaledTime;
        WonderHud.Toast($"Loaded: {data.title}", 3f);
    }

    void Apply(SaveData d)
    {
        var grid = TerrainGrid.Instance;
        if (grid != null && d.terrain != null) grid.RestoreState(d.terrain);

        // Level objects: custom state first (an altar re-opens its region), then here/gone/active
        var byKey = new Dictionary<string, KeyedState>();
        foreach (var k in d.keyed) byKey[k.key] = k;
        foreach (var kv in baseline)
            if (kv.Value != null && byKey.TryGetValue(kv.Key, out var k) && k.present && kv.Value is ISaveState s && !string.IsNullOrEmpty(k.state))
                s.RestoreState(k.state);
        foreach (var kv in baseline)
        {
            if (kv.Value == null || !byKey.TryGetValue(kv.Key, out var k)) continue;
            if (!k.present) Destroy(kv.Value.gameObject);
            else if (kv.Value.gameObject.activeSelf != k.active) kv.Value.gameObject.SetActive(k.active);
        }

        Inventory.Instance?.RestoreAll(d.inventory);
        if (WonderSystem.Instance != null) WonderSystem.Instance.currentWonder = d.wonder;

        var player = FindAnyObjectByType<SimpleIslandController>();
        if (player != null)
        {
            foreach (var gs in d.party)
            {
                Glimmer g = null;
                foreach (var have in player.Party) if (have.glimmerName == gs.name) g = have;
                if (g == null)
                {
                    g = GlimmerLibrary.Create(gs.name, player.transform.position + Vector3.up * 1.5f);
                    if (g == null) continue;
                    player.AddCompanion(g, makeActive: false);
                }
                g.level = gs.level;
                g.xp = gs.xp;
                g.bond = gs.bond;
                g.selectedTool = gs.selectedTool;
                if (d.hasEnergy) g.energy = gs.energy;
            }
            player.SetActiveIndex(d.activeIndex);
            player.Teleport(d.playerPos, d.playerYaw);
        }

        if (d.hasClock && DayClock.Instance != null) DayClock.Instance.Restore(d.day, d.timeOfDay);

        RestoreFactory(d, grid);
        RestoreHome(d, grid);

        var log = QuestLog.Instance;
        if (log != null)
        {
            log.Restore(d.quests, d.trackedQuest);
            log.Waypoint = d.hasWaypoint ? d.waypoint : (Vector3?)null;
        }
        Codex.Restore(d.codexUnlocked, d.codexSeen);
        if (d.factoryStats != null) FactoryStats.Restore(d.factoryStats);
    }

    static void RestoreHome(SaveData d, TerrainGrid grid)
    {
        if (d.hasEnergy && Tiredness.Instance != null)
        {
            Tiredness.Instance.playerEnergy = d.playerEnergy;
            Tiredness.Instance.wellRested = d.wellRested;
        }
        Tiredness.NightsInBag = d.nightsInBag; Tiredness.NightsOnCot = d.nightsOnCot; Tiredness.NightsInBed = d.nightsInBed;
        if (grid == null || d.pieces == null) return;

        Houses.Quiet = true;
        if (d.foundations != null)
            foreach (var fs in d.foundations)
            {
                var cell = grid.WorldToCell(fs.pos);
                if (Foundation.At(cell) == null) Foundation.Create(grid, cell, fs.floor);
            }
        foreach (var ps in d.pieces)
        {
            var cell = grid.WorldToCell(ps.pos);
            var piece = HomePiece.At(cell) ?? HomePiece.Create(grid, cell, (PieceKind)ps.kind);
            piece.UsesLeft = ps.uses;
        }
        Houses.MarkDirty();
        Houses.Refresh();
        Houses.Quiet = false;
    }

    static void RestoreFactory(SaveData d, TerrainGrid grid)
    {
        if (grid == null) return;

        // Stations: reuse the ones the level already built (same type, same place), make the rest
        foreach (var ss in d.stations)
        {
            UpgradeOldSmelter(ss);
            Station st = FindStation(ss.type, ss.pos);
            if (st == null)
            {
                var cell = grid.WorldToCell(ss.pos);
                switch (ss.type)
                {
                    case nameof(Workshop):
                        var recipe = Recipes.Get(ss.recipe);
                        if (recipe != null) st = Workshop.Create(grid, cell, recipe);
                        break;
                    case nameof(StorageChest): st = StorageChest.Create(grid, cell); break;
                    case nameof(WateringPost): st = WateringPost.Create(grid, cell, WaterKind.Get(ss.recipe)); break;
                }
            }
            if (st is Workshop ws) ws.RestoreContents(ss.inputs, ss.outputs);
        }

        foreach (var ps in d.plots)
        {
            FarmPlot plot = null;
            foreach (var p in FarmPlot.All) if (Combatant.FlatDistance(p.transform.position, ps.pos) < 0.3f) plot = p;
            if (plot == null) plot = FarmPlot.Create(grid, grid.WorldToCell(ps.pos));
            plot.RestoreState(ps);
        }

        foreach (var pos in d.dens)
        {
            bool have = false;
            foreach (var den in Den.All) if (Combatant.FlatDistance(den.transform.position, pos) < 0.3f) have = true;
            if (!have) Den.Create(grid, grid.WorldToCell(pos));
        }

        foreach (var ws in d.workers)
        {
            var w = Worker.Create(ws.kind, (Element)ws.element, ws.color, ws.name, (Trait)ws.trait, ws.speed, ws.wisdom, ws.pos);
            w.energy = ws.energy;
            w.Fed = ws.fed;
            w.SetGrowth(ws.level, ws.xp);
            if (ws.hasJob)
            {
                var job = FindStation(ws.jobType == "Smelter" ? nameof(Workshop) : ws.jobType, ws.jobPos);
                if (job != null) job.Assign(w, quiet: true);
            }
        }
    }

    /// <summary>Saves from before workshops had a "Smelter" station: it's the smelter recipe now.</summary>
    static void UpgradeOldSmelter(StationState ss)
    {
        if (ss.type != "Smelter") return;
        ss.type = nameof(Workshop);
        ss.recipe = Recipes.Smelter;
        ss.inputs = new List<ResCount> { new ResCount { id = Res.Stone, count = ss.stone } };
        ss.outputs = new List<ResCount> { new ResCount { id = Res.Warmstone, count = ss.warmstone } };
    }

    static Station FindStation(string type, Vector3 pos)
    {
        foreach (var st in Station.All)
            if (st.GetType().Name == type && Combatant.FlatDistance(st.transform.position, pos) < 0.3f) return st;
        return null;
    }

    // ------------------------------------------------------------ slots (for the Saves page)

    public static SlotInfo Info(string slot)
    {
        if (slotCache.TryGetValue(slot, out var cached)) return cached;
        var info = new SlotInfo { slot = slot, exists = Exists(slot) };
        if (info.exists)
        {
            try
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(JsonPath(slot)));
                info.title = d.title;
                info.sceneName = d.sceneName;
                info.savedAt = d.savedAt;
                info.playSeconds = d.playSeconds;
            }
            catch { info.title = "(unreadable save)"; }
            if (File.Exists(PngPath(slot)))
            {
                var tex = new Texture2D(2, 2);
                if (tex.LoadImage(File.ReadAllBytes(PngPath(slot)))) info.thumbnail = tex;
            }
        }
        slotCache[slot] = info;
        return info;
    }

    public static string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        return m >= 60 ? $"{m / 60}h {m % 60:00}m" : $"{m}m";
    }

    // ------------------------------------------------------------ load cover

    void OnGUI()
    {
        if (overlay <= 0.001f) return;
        GUI.depth = -50;
        var size = UiKit.Begin();
        UiKit.Fill(new Rect(0, 0, size.x, size.y), new Color(0.03f, 0.02f, 0.06f, overlay));
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, overlay);
        GUI.Label(new Rect(0, size.y / 2f - 20, size.x, 40), "<i>Remembering…</i>", UiKit.Text(22, anchor: TextAnchor.MiddleCenter));
        GUI.color = old;
    }
}
