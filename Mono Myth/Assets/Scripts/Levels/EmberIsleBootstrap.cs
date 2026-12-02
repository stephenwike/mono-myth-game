using UnityEngine;

/// <summary>
/// Builds the gray-box vertical slice at runtime. It's the default level: pressing Play
/// in a scene with no LevelBootstrap builds this (see LevelBootstrap.AutoBuild).
///
/// The slice is gated by Glimmers. Each new friend is the key to the next beat:
///
///   Ember Isle (start)    Ember: burn brambles, tend hearth → Wonder
///        │  Manifest (10 Wonder) → land rises toward +Z
///   Verdant Meadow        Rill's spark. Rill irrigates crops (levels Rill up)
///        │  sealed trench, 2 m deep: Rill Lv2 floods it → swim across
///   Annex                 a Doubt guards Loam's spark (boss → new Glimmer)
///        │  open gap in the Hush: Loam Lv2 Outcrop builds across
///   Islet                 Wonder bloom + the next story beat
/// </summary>
public class EmberIsleBootstrap : LevelBootstrap
{
    const int G = 4; // ground level (×0.5 m = 2 m)
    static readonly Color Water = GameSetup.Water;

    TerrainGrid grid;
    // Kept for the quest's targets
    readonly System.Collections.Generic.List<GameObject> brambles = new System.Collections.Generic.List<GameObject>();
    GameObject rillSpark, cropPlot, doubt, farSpark;
    StoryBeat story;

    protected override void Build()
    {
        GameSetup.CreateSystems();
        GameSetup.EnsureLight();
        var cam = GameSetup.EnsureCamera();

        // ================= Terrain =================
        grid = TerrainGrid.Create(new Vector2(-16f, -14f), 32, 60, GameSetup.Grass, GameSetup.Dirt, GameSetup.Water);
        BuildEmberIsle();
        var region = BuildMeadowRegion(out var loamSpark);

        // ================= Island objects =================
        var hearth = Place(Shapes.Make(PrimitiveType.Cylinder, "Hearth", Vector3.zero, new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f)), 0f, 0f, 0.3f);
        hearth.AddComponent<Hearth>();

        for (int i = 0; i < 5; i++)
        {
            var b = Place(Shapes.Make(PrimitiveType.Sphere, "Bramble", Vector3.zero, Vector3.one * 0.8f, new Color(0.25f, 0.35f, 0.15f)),
                -5f + i * 1.5f, -5f + (i % 2) * 0.8f, 0.35f);
            b.AddComponent<Burnable>();
            brambles.Add(b);
        }

        var altar = Place(Shapes.Make(PrimitiveType.Cube, "ManifestationAltar", Vector3.zero, new Vector3(1.2f, 1f, 1.2f), new Color(0.75f, 0.7f, 0.9f)), 4f, 6f, 0.5f)
            .AddComponent<ManifestationAltar>();
        altar.wonderCost = 10;
        altar.regionId = 1;
        altar.regionObjects = region;

        // ================= Player + Ember =================
        var player = GameSetup.CreatePlayer(grid, cam, 0f, -3f);
        GameSetup.AddGlimmer(player, "Ember", makeActive: true);
        cam.GetComponent<FollowCamera>().showcasePullBack = 3f;
        Codex.Unlock("place.ember-isle");

        // ================= Quest =================
        bool Has(string name) => player.Party.Count > 0 && System.Linq.Enumerable.Any(player.Party, g => g.glimmerName == name);
        int LevelOf(string name) { foreach (var g in player.Party) if (g.glimmerName == name) return g.level; return 0; }
        float PlayerZ() => player.transform.position.z;

        var q = new Quest
        {
            id = "slice.first-light", title = "First Light",
            summary = "You woke on a cold island in the Hush with one small spark for company. Make it warm. Make it bigger.",
        };
        q.Step("Burn back the brambles", () => brambles.TrueForAll(b => b == null || !b.activeInHierarchy),
                () => { foreach (var b in brambles) if (b != null && b.activeInHierarchy) return b.transform.position; return null; },
                "Ember's Kindle: face a bramble and press [F], or [E] right next to it.")
         .Step("Gather 10 Wonder", () => (WonderSystem.Instance != null && WonderSystem.Instance.currentWonder >= 10) || altar.Manifested,
                Quest.At(hearth), "Tend the hearth with Ember ([E]). Burning brambles makes Wonder too.")
         .Step("Manifest the land at the altar", () => altar.Manifested, Quest.At(altar), "[E] at the altar spends 10 Wonder.")
         .Step("Answer the spark in the meadow", () => Has("Rill"), Quest.At(rillSpark), "Something is waiting in the new land.")
         .Step("Water the crops with Rill until she reaches Lv2", () => LevelOf("Rill") >= 2, Quest.At(cropPlot),
                "Rill active ([Q]), [E] on the crop plot; harvest when it's ripe. Using her Well and Drain counts too.")
         .Step("Flood the trench and swim across", () => PlayerZ() > 29.5f, Quest.At(0.5f, 27.5f),
                "Rill's Well [F] at the trench. At Lv2 she can hold enough water to fill it. Then swim.")
         .Step("Face the Doubt guarding the far spark", () => Has("Loam"),
                () => doubt != null && doubt.activeInHierarchy ? doubt.transform.position : (loamSpark != null && loamSpark.activeInHierarchy ? loamSpark.transform.position : (Vector3?)null),
                "Face it, then answer the spark it was hiding.")
         .Step("Grow Loam to Lv2, then Outcrop across the Hush", () => PlayerZ() > 36.5f, Quest.At(0.5f, 36f),
                "Dig and Heap to level Loam up. Outcrop builds new ground out into your domain over the Hush.")
         .Step("Listen to the far spark", () => story != null && story.Heard, Quest.At(farSpark), "On the islet.");
        QuestLog.Instance.Add(q);

        Debug.Log("Ember Isle ready. WASD move · E interact · F use tool · R next tool · Q switch Glimmer · T terrain look.");
    }

    // ------------------------------------------------------------------ land

    void BuildEmberIsle()
    {
        grid.PaintDisc(Vector2.zero, 10f, G, regionId: 0);
        grid.ClaimDisc(Vector2.zero, 11f, regionId: 0);

        // A small mound, to compare blocky vs smooth (T)
        for (int x = -7; x <= -5; x++)
            for (int z = 2; z <= 4; z++)
                grid.SetLevelAt(new Vector3(x + 0.5f, 0f, z + 0.5f), (x == -6 && z == 3) ? G + 2 : G + 1);
    }

    GameObject BuildMeadowRegion(out GameObject loamSpark)
    {
        const int R = 1;

        // Land that rises when the altar Manifests
        grid.PaintRect(-2f, 2f, 8f, 18f, G, R);              // land bridge from the island
        grid.PaintDisc(new Vector2(0f, 25f), 8f, G, R, zMax: 33f); // meadow + annex (flat north edge)
        grid.PaintDisc(new Vector2(0f, 40.5f), 3.5f, G, R);       // islet, across the Hush gap
        grid.ClaimRect(-9f, 9f, 8f, 46f, R);                       // includes the gap → Outcrop can build there

        // Sealed trench across the meadow (rows z = 27, 28): 2 m deep. Its ends become
        // tall rock so water can't pour out into the Hush and you can't walk around it.
        foreach (var c in grid.CellsWhere(c => IsTrenchRow(c) && grid.RawLevel(c) >= 0))
            grid.SetRawLevel(c, 0);
        foreach (var c in grid.CellsWhere(c => IsTrenchRow(c) && grid.RawLevel(c) == 0 && TouchesHush(c)))
            grid.SetRawLevel(c, G + 5);

        // Objects that pop in with the region
        var root = new GameObject("Region_VerdantMeadow");
        GameObject Add(GameObject go) { go.transform.SetParent(root.transform, true); return go; }

        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var p = new Vector3(Mathf.Cos(a) * 4f, 0f, 21.5f + Mathf.Sin(a) * 4f);
            var flower = Place(Shapes.Make(PrimitiveType.Sphere, "Flower", Vector3.zero, Vector3.one * 0.3f, Color.HSVToRGB(i / 6f, 0.4f, 1f), collider: false), p.x, p.z, 0.15f);
            grid.Anchor(flower.transform.position);
            Add(flower);
        }

        // Rill's spark: the "distant spark" from the playbook
        var rill = rillSpark = Place(Shapes.Make(PrimitiveType.Sphere, "RillSpark", Vector3.zero, Vector3.one * 0.35f, Water), 2.5f, 21f, 1.3f);
        AddGlow(rill, Water);
        rill.AddComponent<GlimmerSpark>().glimmerName = "Rill";
        Add(rill);

        cropPlot = Add(Place(Shapes.Make(PrimitiveType.Cube, "CropPlot", Vector3.zero, new Vector3(2f, 0.1f, 2f), Color.white), -3f, 20f, 0.05f));
        cropPlot.AddComponent<CropPlot>();

        // Annex: a Doubt guards Loam's spark
        loamSpark = Place(Shapes.Make(PrimitiveType.Sphere, "LoamSpark", Vector3.zero, Vector3.one * 0.35f, new Color(0.8f, 0.6f, 0.35f)), 0.5f, 31f, 1.3f);
        AddGlow(loamSpark, new Color(0.9f, 0.7f, 0.4f));
        loamSpark.AddComponent<GlimmerSpark>().glimmerName = "Loam";
        loamSpark.SetActive(false);

        doubt = Place(Shapes.Make(PrimitiveType.Sphere, "Doubt", Vector3.zero, Vector3.one * 1.3f, new Color(0.2f, 0.15f, 0.28f)), 0.5f, 31f, 0.7f);
        var gate = doubt.AddComponent<BossGate>();
        gate.bossName = "Doubt";
        gate.reward = loamSpark;
        Add(doubt);

        // Islet: reward + the next story beat
        Add(Place(Shapes.Make(PrimitiveType.Sphere, "WonderBloom", Vector3.zero, Vector3.one * 0.6f, new Color(1f, 0.7f, 0.95f)), 1f, 40f, 0.4f))
            .AddComponent<WonderBloom>();
        var beat = farSpark = Place(Shapes.Make(PrimitiveType.Sphere, "FarSpark", Vector3.zero, Vector3.one * 0.25f, Color.white), -1f, 41.5f, 1.6f);
        AddGlow(beat, new Color(0.9f, 0.95f, 1f));
        story = beat.AddComponent<StoryBeat>();
        story.verb = "Listen to the far spark";
        story.message = "Wind stirs somewhere beyond the Hush… something is waiting to be believed in.  (End of the gray-box slice.)";
        Add(beat);

        root.SetActive(false);
        return root;
    }

    static bool IsTrenchRow(Vector2Int c)
    {
        // Grid origin z is -14, so world rows z=27,28 are cells j=41,42
        int worldZ = c.y - 14;
        return worldZ == 27 || worldZ == 28;
    }

    bool TouchesHush(Vector2Int c)
    {
        foreach (var d in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
            if (grid.RawLevel(c + d) < 0) return true;
        return false;
    }

    // --------------------------------------------------------------- helpers

    GameObject Place(GameObject go, float x, float z, float lift) => GameSetup.Place(grid, go, x, z, lift);
    static void AddGlow(GameObject go, Color color) => GameSetup.AddGlow(go, color);
}
