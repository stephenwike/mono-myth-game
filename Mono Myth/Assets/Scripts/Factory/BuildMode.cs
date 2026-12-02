using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Place stations on the terrain grid (docs/FACTORY_AND_FARMING.md §4: snap to the same
/// 1 m grid Loam shapes, and pay in materials, because terrain is a resource).
///   B / D-pad up     enter / leave build mode
///   R / D-pad right  next blueprint
///   F / West         place on the highlighted cell
/// While building, the Glimmer tool is put away (F and R belong to building).
///
/// Some blueprints are jobs nobody can do yet: they need a kind of Glimmer you haven't met
/// (Wind, Life, Lightning...). They show in the list, locked, so you can see the shape of
/// what's coming (docs/FACTORY_AND_FARMING.md, Job board).
/// </summary>
[RequireComponent(typeof(SimpleIslandController))]
public class BuildMode : MonoBehaviour
{
    public class Blueprint
    {
        public string name;
        public string what;
        public (string res, int count)[] cost;
        public System.Func<TerrainGrid, Vector2Int, Component> build;
        public Color ghostColor;
        public Vector3 ghostScale;
        /// <summary>Extra placement rule: returns a problem, or null if it's fine here.</summary>
        public System.Func<TerrainGrid, Vector2Int, string> rule;
        /// <summary>Set for a job nobody can do yet: the kind of Glimmer it needs.</summary>
        public string lockedFor;
    }

    static Blueprint Shop(string recipeId, (string, int)[] cost, System.Func<TerrainGrid, Vector2Int, string> rule = null)
    {
        var r = Recipes.Get(recipeId);
        return new Blueprint
        {
            name = r.station, what = $"{r.Describe()} ({r.element} Glimmer)", cost = cost, rule = rule,
            build = (g, c) => Workshop.Create(g, c, r), ghostColor = Color.Lerp(r.color, Color.white, 0.2f), ghostScale = r.size,
        };
    }

    static Blueprint Locked(string name, string what, string needs, Color color, Vector3 scale) =>
        new Blueprint { name = name, what = what, lockedFor = needs, cost = new (string, int)[0], ghostColor = color, ghostScale = scale };

    /// <summary>Has the player looked at a job nobody can do yet? (quest step)</summary>
    public static bool SawLockedJob { get; private set; }

    public static readonly List<Blueprint> Blueprints = new List<Blueprint>
    {
        Shop(Recipes.Smelter, new[] { (Res.Stone, 6), (Res.Fiber, 3) }),
        Shop(Recipes.Kitchen, new[] { (Res.Stone, 4), (Res.Fiber, 2) }),
        Shop(Recipes.Quarry, new[] { (Res.Soil, 4), (Res.Fiber, 2) },
            (g, c) => g.LevelOf(c) <= TerrainGrid.StoneLine ? null : "A quarry goes on bare stone: dig down to the stone line first."),
        new Blueprint { name = "Den", what = "3 beds for tired Glimmers", cost = new[] { (Res.Soil, 6), (Res.Fiber, 2) },
            build = (g, c) => Den.Create(g, c), ghostColor = new Color(0.6f, 0.5f, 0.35f), ghostScale = new Vector3(1f, 0.6f, 1f) },
        new Blueprint { name = "Watering post", what = "a water Glimmer here waters nearby crops", cost = new[] { (Res.Soil, 4) },
            build = (g, c) => WateringPost.Create(g, c), ghostColor = new Color(0.4f, 0.6f, 0.9f), ghostScale = new Vector3(0.6f, 0.8f, 0.6f) },
        new Blueprint { name = "Storage chest", what = "a base for haulers", cost = new[] { (Res.Soil, 4) },
            build = (g, c) => StorageChest.Create(g, c), ghostColor = new Color(0.7f, 0.5f, 0.3f), ghostScale = new Vector3(0.9f, 0.55f, 0.6f) },
        Locked("Windmill", "grinds grain and pumps water uphill", "Wind", new Color(0.8f, 0.85f, 0.9f), new Vector3(0.7f, 1.8f, 0.7f)),
        Locked("Conveyor vine", "a living belt that carries things on its own", "Life", new Color(0.4f, 0.75f, 0.35f), new Vector3(0.9f, 0.15f, 0.9f)),
        Locked("Lamp post", "keeps workers going (and crops growing) after dark", "Lightning", new Color(0.95f, 0.95f, 0.5f), new Vector3(0.25f, 2f, 0.25f)),
    };

    public bool Active { get; private set; }
    public static string Line { get; private set; } = "";

    SimpleIslandController player;
    int selected;
    GameObject ghost;
    Renderer ghostRenderer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Line = ""; SawLockedJob = false; }

    void Awake()
    {
        player = GetComponent<SimpleIslandController>();
        ghost = Shapes.Make(PrimitiveType.Cube, "BuildGhost", Vector3.zero, Vector3.one, Color.white, collider: false);
        ghostRenderer = ghost.GetComponent<Renderer>();
        ghost.SetActive(false);
    }

    void OnDestroy() { if (ghost != null) Destroy(ghost); Line = ""; }

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        var grid = TerrainGrid.Instance;
        if (grid == null || FollowCamera.IsCinematic || GameMenu.IsOpen) { Show(false); return; }

        if ((kb != null && kb.bKey.wasPressedThisFrame) || (pad != null && pad.dpad.up.wasPressedThisFrame))
        {
            Active = !Active;
            WonderHud.Toast(Active ? "Build mode: [R] next blueprint · [F] place · [B] done" : "Build mode off", 2f);
        }
        player.toolsSuppressed = Active;
        if (!Active) { Show(false); return; }

        if ((kb != null && kb.rKey.wasPressedThisFrame) || (pad != null && pad.dpad.right.wasPressedThisFrame))
            selected = (selected + 1) % Blueprints.Count;
        var bp = Blueprints[selected];

        var cell = FrontCell(grid);
        bool ok = CanPlace(grid, cell, bp, out string problem);

        var top = grid.CellTop(cell);
        ghost.transform.localScale = bp.ghostScale;
        ghost.transform.position = top + Vector3.up * (bp.ghostScale.y * 0.5f + 0.02f + Mathf.Sin(Time.time * 4f) * 0.03f);
        ghostRenderer.material.color = ok ? Color.Lerp(bp.ghostColor, Color.white, 0.35f) : new Color(0.85f, 0.3f, 0.3f);
        Show(true);

        if (bp.lockedFor != null)
        {
            ghostRenderer.material.color = new Color(0.55f, 0.55f, 0.6f, 1f);
            Line = $"<color=#AAAAAA>Build: <b>{bp.name}</b>: {bp.what}</color>   <color=#FFD27A>Needs a {bp.lockedFor} Glimmer. Nobody can do this job yet.</color>   [R] next · [B] done";
            if (!SawLockedJob) { SawLockedJob = true; Codex.Unlock("unknown-jobs"); }
        }
        else
            Line = $"Build: <b>{bp.name}</b> ({CostText(bp)}): {bp.what}" + (ok ? "   [F] place" : $"   <color=#FF9A8A>{problem}</color>") + "   [R] next · [B] done";

        if ((kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame))
        {
            if (!ok) { WonderHud.Toast(problem, 2f); return; }
            foreach (var (res, count) in bp.cost) Inventory.Instance?.TrySpend(res, count);
            var built = bp.build(grid, cell);
            StartCoroutine(Fx.PopIn(built.transform, 0.35f));
            player.StepOutOf(built);
            Fx.Burst(top + Vector3.up * 0.5f, bp.ghostColor, 30);
            Fx.Chime(0.08f, 0.4f, 392f, 523.25f, 659.25f);
            WonderHud.Toast($"Built a {bp.name}.", 2f);
        }
    }

    void Show(bool on)
    {
        if (ghost.activeSelf != on) ghost.SetActive(on);
        if (!on) Line = "";
    }

    static bool CanPlace(TerrainGrid grid, Vector2Int cell, Blueprint bp, out string problem)
    {
        problem = null;
        if (bp.lockedFor != null) { problem = $"Needs a {bp.lockedFor} Glimmer."; return false; }
        if (!grid.Exists(cell)) { problem = "No ground there."; return false; }
        if (!grid.Claimed(cell)) { problem = "Outside your domain."; return false; }
        if (grid.HasWater(cell)) { problem = "Can't build in water."; return false; }
        if (grid.IsBlocked(cell, out string blocked)) { problem = blocked; return false; }
        if (bp.rule != null && (problem = bp.rule(grid, cell)) != null) return false;
        foreach (var (res, count) in bp.cost)
        {
            int have = Inventory.Instance != null ? Inventory.Instance.Count(res) : 0;
            if (have < count) { problem = $"Needs {count} {res} (you have {have})."; return false; }
        }
        return true;
    }

    static string CostText(Blueprint bp)
    {
        var parts = new List<string>();
        foreach (var (res, count) in bp.cost) parts.Add($"{count} {res}");
        return string.Join(", ", parts);
    }

    /// <summary>The nearest cell in front of the player that isn't the one they stand on.</summary>
    Vector2Int FrontCell(TerrainGrid grid)
    {
        var playerCell = grid.WorldToCell(transform.position);
        for (float dist = 0.7f; dist <= 2f; dist += 0.1f)
        {
            var c = grid.WorldToCell(transform.position + transform.forward * dist);
            if (c != playerCell) return c;
        }
        return playerCell;
    }
}
