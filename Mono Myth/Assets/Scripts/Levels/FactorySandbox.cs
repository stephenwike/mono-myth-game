using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Factory & farming prototype (docs/FACTORY_AND_FARMING.md, "Factory_Sandbox").
/// A small plot where the first chain learns to run itself:
///   farm (Loam tills, you plant, Rill waters) → fiber
///   quarry (Loam digs deep) → Stone
///   smelter (Stone + Ember's fire) → Warmstone
///   kindle workers at the hearth with Wonder, assign them to stations, give them a den.
/// The goal list on the left walks through it "by hand first, then hand it off".
/// Success test: within ten minutes you've set up a farm and a smelter that keep running
/// while you walk away, and it feels like your Glimmers are working, not machines.
///
/// Debug: H (hold) fast time · K +10 Wonder · M materials (+ seeds, fiber) · F5 reset · Tab panels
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
        debug.extraHelp = " · H (hold) fast time · K +10 Wonder · Tab panels";
        var clock = systems.AddComponent<DayClock>();
        clock.dayLength = dayLength;
        var hud = systems.AddComponent<FactoryHud>();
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

        StorageChest.Create(grid, grid.WorldToCell(new Vector3(4.5f, 0f, -7.5f)));
        WateringPost.Create(grid, grid.WorldToCell(new Vector3(-8.5f, 0f, 4.5f)));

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

        // ---------------- Goals: by hand first, then hand it off ----------------
        hud.goals.Add(("Till 4 plots: Loam's Till ([R] pick tool, [F] use)", () => FarmPlot.All.Count >= 4));
        hud.goals.Add(("Plant fiber seeds in them [E]", () => FactoryStats.planted > 0));
        hud.goals.Add(("Water them: Rill ([Q] switch) or by hand [E]", () => FactoryStats.watered > 0));
        hud.goals.Add(("Harvest fiber when ripe (grows in daylight)", () => FactoryStats.harvested > 0));
        hud.goals.Add(("Dig in the quarry for Stone (Loam: Dig)", () => inv.Count(Res.Stone) >= 6 || Any<Smelter>()));
        hud.goals.Add(("Build a smelter: [B] build mode, [F] place", Any<Smelter>));
        hud.goals.Add(("Smelt by hand: load Stone [E], fire with Ember", () => FactoryStats.smelted > 0));
        hud.goals.Add(("Kindle an Ember: Ember active, [X] at the hearth", () => Worker.All.Exists(w => w.element == Element.Fire)));
        hud.goals.Add(("Give it the smelter: [X] at the smelter", Staffed<Smelter>));
        hud.goals.Add(("Kindle a Rill for the watering post", Staffed<WateringPost>));
        hud.goals.Add(("Kindle a hauler, assign it at the chest", Staffed<StorageChest>));
        hud.goals.Add(("Build a den so they sleep well", () => Den.All.Count > 0));
        hud.goals.Add(("Walk away. Come back to 5 Warmstone.", () => inv.Count(Res.Warmstone) >= 5));

        WonderHud.Toast("Factory sandbox. Follow the goals on the left. [B] build · [X] assign/kindle · hold [H] for fast time", 7f);
    }

    static bool Any<T>() where T : Station => Station.All.Exists(s => s is T);
    static bool Staffed<T>() where T : Station => Station.All.Exists(s => s is T && s.workers.Count > 0);

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool wantFast = kb.hKey.isPressed;
        if (wantFast != fast)
        {
            fast = wantFast;
            Time.timeScale = fast ? fastTime : 1f;
        }

        if (kb.kKey.wasPressedThisFrame && WonderSystem.Instance != null)
        {
            WonderSystem.Instance.currentWonder += 10;
            WonderHud.Toast("+10 Wonder", 1.5f);
        }

        // SandboxDebug's M gives Soil and Stone; the farm needs seeds and fiber too
        if (kb.mKey.wasPressedThisFrame && Inventory.Instance != null)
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
