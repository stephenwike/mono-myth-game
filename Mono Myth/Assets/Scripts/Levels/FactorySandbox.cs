using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Factory & farming prototype (docs/FACTORY_AND_FARMING.md, "Factory_Sandbox").
/// A small plot where the first chain learns to run itself:
///   farm (Loam tills, you plant, Rill waters) → fiber
///   quarry (Loam digs deep) → Stone
///   smelter (Stone + Ember's fire) → Warmstone
///   kindle workers at the hearth with Wonder, assign them to stations, give them a den.
/// A quest ("Hands to Spare") walks through it: by hand first, then hand it off.
/// Success test: within ten minutes you've set up a farm and a smelter that keep running
/// while you walk away, and it feels like your Glimmers are working, not machines.
///
/// Debug: H (hold) fast time · F3 +10 Wonder · F2 materials (+ seeds, fiber) · F5 reset
/// </summary>
public class FactorySandbox : LevelBootstrap
{
    [Tooltip("Real seconds per in-game day.")]
    public float dayLength = 240f;
    public int startingWonder = 6;
    public int startingSeeds = 4;
    public int startingSoil = 6;
    public int startingStone = 2;
    [Tooltip("Time multiplier while H is held.")]
    public float fastTime = 8f;

    const int G = 4;
    TerrainGrid grid;
    bool fast;

    protected override void Build()
    {
        FactoryStats.Reset();
        var systems = GameSetup.CreateSystems();
        var debug = systems.AddComponent<SandboxDebug>();
        debug.extraHelp = " · H (hold) fast time · F3 +10 Wonder";
        var clock = systems.AddComponent<DayClock>();
        clock.dayLength = dayLength;
        GameSetup.EnsureLight();
        var cam = GameSetup.EnsureCamera();

        // ---------------- Plot ----------------
        grid = TerrainGrid.Create(new Vector2(-22f, -22f), 44, 44, GameSetup.Grass, GameSetup.Dirt, GameSetup.Water);
        grid.PaintRect(-16f, 16f, -16f, 16f, G, 0);
        grid.ClaimRect(-16f, 16f, -16f, 16f, 0);

        // Quarry: sunk to the stone line, so every Dig here gives Stone (front row is a step down)
        for (int x = 7; x < 13; x++)
            for (int z = 4; z < 9; z++)
                grid.SetLevelAt(new Vector3(x + 0.5f, 0f, z + 0.5f), z == 4 ? TerrainGrid.StoneLine + 1 : TerrainGrid.StoneLine);
        Label("Quarry: Dig here for Stone", 10f, 9.6f);

        Label("Farm: Till here with Loam", -8f, 8.5f);

        // ---------------- Stations ----------------
        var hearth = GameSetup.Place(grid, Shapes.Make(PrimitiveType.Cylinder, "Hearth", Vector3.zero, new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f)), 0f, -8f, 0.3f);
        var h = hearth.AddComponent<Hearth>();
        h.allowKindle = true;
        GameSetup.AddGlow(hearth, new Color(1f, 0.6f, 0.3f));
        Label("Hearth: kindle new Glimmers [X]", 0f, -6.6f);

        var chest = StorageChest.Create(grid, grid.WorldToCell(new Vector3(4.5f, 0f, -7.5f)));
        var post = WateringPost.Create(grid, grid.WorldToCell(new Vector3(-8.5f, 0f, 4.5f)));
        Codex.Unlock("place.plot");

        // ---------------- Player ----------------
        var player = GameSetup.CreatePlayer(grid, cam, 0f, -3f);
        player.gameObject.AddComponent<BuildMode>();
        GameSetup.AddGlimmer(player, "Loam", makeActive: true);
        GameSetup.AddGlimmer(player, "Rill", makeActive: false);
        GameSetup.AddGlimmer(player, "Ember", makeActive: false);

        var inv = Inventory.Instance;
        inv.Add(Res.Seed, startingSeeds);
        inv.Add(Res.Soil, startingSoil);
        inv.Add(Res.Stone, startingStone);
        WonderSystem.Instance.currentWonder = startingWonder;

        // ---------------- Quest: by hand first, then hand it off ----------------
        System.Func<Vector3?> farm = Quest.At(-8f, 7f);
        System.Func<Vector3?> smelter = () => FirstOf<Smelter>()?.transform.position;
        var q = new Quest
        {
            id = "factory.hands", title = "Hands to Spare",
            summary = "Everything starts by hand. Then, one by one, friends take over the jobs, and the work keeps going while you walk away.",
        };
        q.Step("Till 4 plots with Loam", () => FarmPlot.All.Count >= 4, farm, "Loam's Till tool: [R] to pick it, [F] to use it on the grass in front of you.")
         .Step("Plant fiber seeds", () => FactoryStats.planted > 0, farm, "[E] on a tilled plot.")
         .Step("Water them", () => FactoryStats.watered > 0, farm, "Switch to Rill with [Q] and press [E] on a plot, or water it by hand.")
         .Step("Harvest fiber when it's ripe", () => FactoryStats.harvested > 0, farm, "Crops only grow in daylight while watered. Hold [H] to hurry time along.")
         .Step("Dig Stone from the quarry", () => inv.Count(Res.Stone) >= 6 || Any<Smelter>(), Quest.At(10f, 7f), "Loam's Dig. The quarry floor is at the stone line, so every dig there gives Stone. You need 6.")
         .Step("Build a smelter", Any<Smelter>, Quest.At(4f, -3f), "[B] for build mode, [R] to pick the Smelter, [F] to place it. Costs 6 Stone and 3 Fiber.")
         .Step("Smelt Stone by hand", () => FactoryStats.smelted > 0, smelter, "[E] to load Stone, then switch to Ember and [E] to fire it.")
         .Step("Kindle a new Ember at the hearth", () => Worker.All.Exists(w => w.element == Element.Fire), At(hearth), "With Ember active, [X] at the hearth. Costs Wonder: tend the hearth with Ember to earn some.")
         .Step("Give it the smelter", Staffed<Smelter>, smelter, "[X] at the smelter assigns the nearest idle fire Glimmer.")
         .Step("Kindle a Rill for the watering post", Staffed<WateringPost>, At(post), "Rill active, [X] at the hearth; then [X] at the watering post.")
         .Step("Kindle a hauler for the chest", Staffed<StorageChest>, At(chest), "Any kind can haul. [X] at the chest to assign it.")
         .Step("Build a den so they sleep well", () => Den.All.Count > 0, Quest.At(-3f, -10f), "[B], pick the Den. Glimmers who sleep in a bed sing at work.")
         .Step("Walk away. Come back to 5 Warmstone.", () => inv.Count(Res.Warmstone) >= 5, At(chest), "Go explore. Your friends will keep it running.");
        QuestLog.Instance.Add(q);

        WonderHud.Toast("Factory sandbox. Follow the quest (top right). [B] build · [X] assign/kindle · hold [H] for fast time", 7f);
    }

    static bool Any<T>() where T : Station => Station.All.Exists(s => s is T);
    static T FirstOf<T>() where T : Station => (T)Station.All.Find(s => s is T);
    static System.Func<Vector3?> At(Component c) => Quest.At(c);
    static System.Func<Vector3?> At(GameObject go) => Quest.At(go);
    static bool Staffed<T>() where T : Station => Station.All.Exists(s => s is T && s.workers.Count > 0);

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || GameMenu.IsOpen) return;

        bool wantFast = kb.hKey.isPressed;
        if (wantFast != fast)
        {
            fast = wantFast;
            Time.timeScale = fast ? fastTime : 1f;
        }

        if (kb.f3Key.wasPressedThisFrame && WonderSystem.Instance != null)
        {
            WonderSystem.Instance.currentWonder += 10;
            WonderHud.Toast("+10 Wonder", 1.5f);
        }

        // SandboxDebug's F2 gives Soil and Stone; the farm needs seeds and fiber too
        if (kb.f2Key.wasPressedThisFrame && Inventory.Instance != null)
        {
            Inventory.Instance.Add(Res.Seed, 5);
            Inventory.Instance.Add(Res.Fiber, 5);
        }
    }

    void OnDestroy()
    {
        if (fast) Time.timeScale = 1f;
    }

    /// <summary>Floating 3D label above the ground at (x, z).</summary>
    void Label(string text, float x, float z)
    {
        var go = new GameObject("Label: " + text);
        go.transform.position = new Vector3(x, grid.SurfaceY(new Vector3(x, 0f, z)) + 1.2f, z);
        go.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        tm.fontSize = 48;
        tm.characterSize = 0.06f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = Color.white;
    }
}
