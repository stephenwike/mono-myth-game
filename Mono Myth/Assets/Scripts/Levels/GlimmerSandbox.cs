using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A test plot for developing Glimmer abilities in isolation.
/// Configure which Glimmer(s) you start with and at what level (Inspector, or the
/// Mono Myth → Scenes menu, which creates one scene per Glimmer).
///
/// The plot has a feature for every current ability, each labeled:
///   Ember — a bramble row (B respawns it), the hearth
///   Rill  — a small pit (Lv1 can fill), a big basin (needs Lv2), a pond to drain, crop plot
///   Loam  — a mesa to dig through, a staircase, open Hush all around to Outcrop into
/// Debug keys live in SandboxDebug.
/// </summary>
public class GlimmerSandbox : LevelBootstrap
{
    [Tooltip("Glimmers you start with (names from GlimmerLibrary). First one is active.")]
    public string[] glimmers = { "Loam" };
    [Min(1)] public int startLevel = 1;
    [Tooltip("Earth (Soil) to start with, so building can be tested right away.")]
    public int startingSoil = 10;

    const int G = 4;
    TerrainGrid grid;
    readonly List<GameObject> brambles = new List<GameObject>();

    protected override void Build()
    {
        var systems = GameSetup.CreateSystems();
        systems.AddComponent<SandboxDebug>().sandbox = this;
        GameSetup.EnsureLight();
        var cam = GameSetup.EnsureCamera();

        // ---------------- Plot ----------------
        grid = TerrainGrid.Create(new Vector2(-20f, -20f), 40, 40, GameSetup.Grass, GameSetup.Dirt, GameSetup.Water);
        grid.PaintRect(-14f, 14f, -14f, 14f, G, 0);
        grid.ClaimRect(-18f, 18f, -18f, 18f, 0); // 4 cells of claimed Hush all around → Outcrop room

        // Rill: small pit (9 cells, 1.5 m deep): Lv1 can fill it
        SetRect(-11, -8, 6, 9, 1);
        Label("Pit: 9 cells (Rill Lv1)", -9.5f, 9.5f);

        // Rill: big basin (28 cells, 2 m deep): needs Lv2
        SetRect(6, 10, 4, 11, 0);
        Label("Basin: 28 cells (Rill Lv2)", 8f, 11.5f);

        // Rill: a filled pond to Drain
        SetRect(-4, 0, 8, 11, 2);
        for (int x = -4; x < 0; x++)
            for (int z = 8; z < 11; z++)
                grid.SetWaterAt(new Vector3(x + 0.5f, 0f, z + 0.5f), G);
        Label("Pond (Drain me)", -2f, 11.5f);

        // Loam: a mesa to dig through, and a staircase to compare blocky/smooth
        SetRect(8, 12, -6, -2, G + 4);
        Label("Mesa", 10f, -1.5f);
        for (int i = 0; i < 4; i++) SetRect(-12 + i, -11 + i, -4, -2, G + 1 + i);
        Label("Stairs", -10f, -1.5f);
        Label("Claimed Hush all around: Outcrop into it", 0f, 14.6f);

        // ---------------- Stations ----------------
        GameSetup.Place(grid, Shapes.Make(PrimitiveType.Cylinder, "Hearth", Vector3.zero, new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f)), -4f, -8f, 0.3f)
            .AddComponent<Hearth>();
        Label("Hearth (Ember)", -4f, -6.8f);
        GameSetup.Place(grid, Shapes.Make(PrimitiveType.Cube, "CropPlot", Vector3.zero, new Vector3(2f, 0.1f, 2f), Color.white), 4f, -8f, 0.05f)
            .AddComponent<CropPlot>();
        Label("Crop plot (Rill)", 4f, -6.6f);
        RespawnBrambles();
        Label("Brambles (Ember) [B] respawns", 0f, -11f);

        // ---------------- Player ----------------
        var player = GameSetup.CreatePlayer(grid, cam, 0f, -3f);
        for (int i = 0; i < glimmers.Length; i++)
        {
            var g = GameSetup.AddGlimmer(player, glimmers[i], makeActive: i == 0);
            if (g != null) g.SetLevel(startLevel);
        }
        Inventory.Instance?.Add(Res.Soil, startingSoil);

        WonderHud.Toast($"Sandbox: {string.Join(", ", glimmers)}.  [ / ] change level · M materials · B brambles · F5 reset", 6f);
    }

    public void RespawnBrambles()
    {
        foreach (var b in brambles) if (b != null) Destroy(b);
        brambles.Clear();
        for (int i = 0; i < 9; i++)
        {
            var b = GameSetup.Place(grid, Shapes.Make(PrimitiveType.Sphere, "Bramble", Vector3.zero, Vector3.one * 0.8f, new Color(0.25f, 0.35f, 0.15f)),
                -6f + i * 1.5f, -12.5f, 0.35f);
            b.AddComponent<Burnable>();
            brambles.Add(b);
        }
    }

    /// <summary>Set ground level for cells x in [x0,x1), z in [z0,z1) (world meters).</summary>
    void SetRect(int x0, int x1, int z0, int z1, int level)
    {
        for (int x = x0; x < x1; x++)
            for (int z = z0; z < z1; z++)
                grid.SetLevelAt(new Vector3(x + 0.5f, 0f, z + 0.5f), level);
    }

    /// <summary>Floating 3D label above the ground at (x, z).</summary>
    void Label(string text, float x, float z)
    {
        var go = new GameObject("Label: " + text);
        float ground = Mathf.Max(grid.SurfaceY(new Vector3(x, 0f, z)), G * TerrainGrid.LevelHeight); // over the Hush: float at plot height
        go.transform.position = new Vector3(x, ground + 1.2f, z);
        go.transform.rotation = Quaternion.Euler(35f, 0f, 0f); // tilt toward the 3/4 camera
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
