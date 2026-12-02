using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Free building (docs/HOMES.md). A big flat plot with a pond, a hill and a stone pit, where
/// nothing costs anything and every blueprint is unlocked: build whatever you like, try house
/// shapes, workshops, water. Glimmers are at their highest level; Wonder is plentiful (kindle
/// as many workers as you want at the hearth). No tiredness.
///
/// Debug: H (hold) fast time · F5 reset · [ / ] Glimmer level
/// </summary>
public class BuildSandbox : LevelBootstrap
{
    [Tooltip("Real seconds per in-game day (long, so it's mostly daylight while you build).")]
    public float dayLength = 300f;
    [Tooltip("Time multiplier while H is held.")]
    public float fastTime = 8f;

    const int G = 4;
    TerrainGrid grid;
    bool fast;

    protected override void Build()
    {
        FactoryStats.Reset();
        Inventory.Unlimited = true;
        BuildCatalog.UnlockAll = true;
        Tiredness.Enabled = false;

        var systems = GameSetup.CreateSystems();
        var debug = systems.AddComponent<SandboxDebug>();
        debug.extraHelp = " · H (hold) fast time · everything is free";
        var clock = systems.AddComponent<DayClock>();
        clock.dayLength = dayLength;
        clock.timeOfDay = 0.3f;
        GameSetup.EnsureLight();
        var cam = GameSetup.EnsureCamera();

        // ---------------- Land ----------------
        grid = TerrainGrid.Create(new Vector2(-32f, -32f), 64, 64, GameSetup.Grass, GameSetup.Dirt, GameSetup.Water);
        grid.PaintRect(-28f, 28f, -28f, 28f, G, 0);
        grid.ClaimRect(-28f, 28f, -28f, 28f, 0);

        // A pond (for sprinklers, irrigation, waterside houses)
        for (int x = 10; x < 18; x++)
            for (int z = -16; z < -9; z++)
            {
                var p = new Vector3(x + 0.5f, 0f, z + 0.5f);
                grid.SetLevelAt(p, G - 2);
                grid.SetWaterAt(p, G);
            }
        Label("Pond", 14f, -8.2f);

        // A hill (to build on slopes and terraces)
        for (int x = -20; x < -12; x++)
            for (int z = 10; z < 18; z++)
            {
                int edge = Mathf.Min(Mathf.Min(x + 20, -13 - x), Mathf.Min(z - 10, 17 - z));
                grid.SetLevelAt(new Vector3(x + 0.5f, 0f, z + 0.5f), G + 1 + Mathf.Min(edge, 2));
            }
        Label("Hill", -16f, 19f);

        // A stone pit (quarries go on bare stone)
        for (int x = 12; x < 18; x++)
            for (int z = 10; z < 16; z++)
                grid.SetLevelAt(new Vector3(x + 0.5f, 0f, z + 0.5f), TerrainGrid.StoneLine);
        Label("Stone pit", 15f, 17f);

        // ---------------- A hearth to kindle workers ----------------
        var hearth = GameSetup.Place(grid, Shapes.Make(PrimitiveType.Cylinder, "Hearth", Vector3.zero, new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f)), 0f, -12f, 0.3f);
        hearth.AddComponent<Hearth>().allowKindle = true;
        GameSetup.AddGlow(hearth, new Color(1f, 0.6f, 0.3f));
        Label("Hearth: kindle workers [X]", 0f, -10.6f);

        // ---------------- Player: every Glimmer, fully grown ----------------
        var player = GameSetup.CreatePlayer(grid, cam, 0f, -4f);
        player.gameObject.AddComponent<BuildMode>();
        foreach (var name in new[] { "Loam", "Rill", "Ember" })
        {
            var g = GameSetup.AddGlimmer(player, name, makeActive: name == "Loam");
            if (g != null) g.SetLevel(g.MaxLevel);
        }

        // Plenty of everything (spending is free here; the counts are for show)
        var stock = new System.Collections.Generic.List<ResCount>();
        foreach (var res in new[] { Res.Soil, Res.Stone, Res.Fiber, Res.Seed, Res.Sunroot, Res.Warmstone, Res.Meal, Res.SleepingBag })
            stock.Add(new ResCount { id = res, count = 999 });
        Inventory.Instance.RestoreAll(stock);
        WonderSystem.Instance.currentWonder = 9999;

        Codex.Unlock("place.plot");
        WonderHud.Toast("Free building: everything is unlocked and free. [B] build menu · click to place · hold [H] for fast time", 7f);
    }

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
        // Keep Wonder topped up for kindling
        if (WonderSystem.Instance != null && WonderSystem.Instance.currentWonder < 1000) WonderSystem.Instance.currentWonder = 9999;
    }

    void OnDestroy()
    {
        if (fast) Time.timeScale = 1f;
        Inventory.Unlimited = false;
        BuildCatalog.UnlockAll = false;
    }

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
