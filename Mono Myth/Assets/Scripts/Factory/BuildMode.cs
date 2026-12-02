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
    }

    public static readonly List<Blueprint> Blueprints = new List<Blueprint>
    {
        new Blueprint { name = "Smelter", what = "Stone → Warmstone with fire", cost = new[] { (Res.Stone, 6), (Res.Fiber, 3) },
            build = (g, c) => Smelter.Create(g, c), ghostColor = new Color(0.6f, 0.5f, 0.45f), ghostScale = new Vector3(0.9f, 1f, 0.9f) },
        new Blueprint { name = "Den", what = "3 beds for tired Glimmers", cost = new[] { (Res.Soil, 6), (Res.Fiber, 2) },
            build = (g, c) => Den.Create(g, c), ghostColor = new Color(0.6f, 0.5f, 0.35f), ghostScale = new Vector3(1f, 0.6f, 1f) },
        new Blueprint { name = "Watering post", what = "a water Glimmer here waters nearby crops", cost = new[] { (Res.Soil, 4) },
            build = (g, c) => WateringPost.Create(g, c), ghostColor = new Color(0.4f, 0.6f, 0.9f), ghostScale = new Vector3(0.6f, 0.8f, 0.6f) },
        new Blueprint { name = "Storage chest", what = "a base for haulers", cost = new[] { (Res.Soil, 4) },
            build = (g, c) => StorageChest.Create(g, c), ghostColor = new Color(0.7f, 0.5f, 0.3f), ghostScale = new Vector3(0.9f, 0.55f, 0.6f) },
    };

    public bool Active { get; private set; }
    public static string Line { get; private set; } = "";

    SimpleIslandController player;
    int selected;
    GameObject ghost;
    Renderer ghostRenderer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Line = "";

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

        Line = $"Build: <b>{bp.name}</b> ({CostText(bp)}): {bp.what}" + (ok ? "   [F] place" : $"   <color=#FF9A8A>{problem}</color>") + "   [R] next · [B] done";

        if ((kb != null && kb.fKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame))
        {
            if (!ok) { WonderHud.Toast(problem, 2f); return; }
            foreach (var (res, count) in bp.cost) Inventory.Instance?.TrySpend(res, count);
            var built = bp.build(grid, cell);
            StartCoroutine(Fx.PopIn(built.transform, 0.35f));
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
        if (!grid.Exists(cell)) { problem = "No ground there."; return false; }
        if (!grid.Claimed(cell)) { problem = "Outside your domain."; return false; }
        if (grid.HasWater(cell)) { problem = "Can't build in water."; return false; }
        if (grid.IsBlocked(cell, out string blocked)) { problem = blocked; return false; }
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
