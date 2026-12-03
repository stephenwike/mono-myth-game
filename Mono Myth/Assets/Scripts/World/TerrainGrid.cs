using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Buildable world terrain: a grid of 1 m cells, each with an integer ground level
/// (and optional water level). Glimmer tools edit it; Manifestation reveals new parts.
///
/// One data model, two looks (toggle at runtime):
///   Blocky — every cell is a flat-topped column.
///   Smooth — cells within one level of each other blend into slopes; bigger
///            differences stay as cliffs, so walls and trenches still block.
///
/// Land belongs to a "region": region 0 exists from the start, others appear when
/// their Manifestation runs. Separately, "claim" says where the player may build.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class TerrainGrid : MonoBehaviour
{
    public static TerrainGrid Instance { get; private set; }

    public const float LevelHeight = 0.5f;
    public const int MinLevel = 0;
    public const int MaxLevel = 16;
    const float BaseY = -3f;        // bottom of the floating-island skirts
    const float WaterInset = 0.08f; // water surface sits just under the level line
    const float RiseSeconds = 0.6f; // per-cell pop-up time during Manifestation

    public enum WellResult { Ok, NoGround, Spills, TooBig, TooHigh }

    public bool Smooth { get; private set; } = true;
    /// <summary>Goes up whenever the land or water changes (the map redraws when it does).</summary>
    public int Version { get; private set; }
    public int Width => w;
    public int Depth => d;
    public Vector2 Origin => origin;

    int w, d;
    Vector2 origin; // world (x, z) of cell (0,0)'s corner
    int[,] height;      // ground level, -1 = no land (the Hush)
    int[,] water;       // water surface level; only counts when > height
    int[,] region;      // which Manifestation reveals this land (0 = from start)
    int[,] claimRegion; // which Manifestation lets the player build here (-1 = never)
    bool[,] anchored;   // cells that must not be reshaped (decor without colliders)
    float[,] rise;      // 0..1 pop-up animation (1 = settled)
    float[,,] corners;
    readonly HashSet<int> revealed = new HashSet<int> { 0 };

    Mesh landMesh, waterMesh;
    MeshCollider meshCollider;
    bool meshDirty, colliderDirty;

    readonly List<(Vector2Int cell, float delay)> unfolding = new List<(Vector2Int, float)>();
    float unfoldStart;

    static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

    // ------------------------------------------------------------------ setup

    public static TerrainGrid Create(Vector2 origin, int width, int depth, Color top, Color side, Color waterColor)
    {
        var go = new GameObject("Terrain");
        var g = go.AddComponent<TerrainGrid>();
        g.Init(origin, width, depth, top, side, waterColor);
        return g;
    }

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Init(Vector2 o, int width, int depth, Color top, Color side, Color waterColor)
    {
        origin = o; w = width; d = depth;
        height = new int[w, d];
        water = new int[w, d];
        region = new int[w, d];
        claimRegion = new int[w, d];
        anchored = new bool[w, d];
        rise = new float[w, d];
        corners = new float[w, d, 4];
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++) { height[i, j] = -1; claimRegion[i, j] = -1; rise[i, j] = 1f; }

        landMesh = new Mesh { name = "TerrainLand", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        GetComponent<MeshFilter>().sharedMesh = landMesh;
        GetComponent<MeshRenderer>().sharedMaterials = new[] { Shapes.Lit(top), Shapes.Lit(side) };
        meshCollider = GetComponent<MeshCollider>();

        var waterGo = new GameObject("Water");
        waterGo.transform.SetParent(transform, false);
        waterMesh = new Mesh { name = "TerrainWater", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        waterGo.AddComponent<MeshFilter>().sharedMesh = waterMesh;
        var waterMat = Shapes.Lit(waterColor);
        waterMat.SetFloat("_Smoothness", 0.9f);
        waterGo.AddComponent<MeshRenderer>().sharedMaterial = waterMat;

        meshDirty = colliderDirty = true;
    }

    // --------------------------------------------------------------- authoring

    Vector2 CellXZ(int i, int j) => new Vector2(origin.x + i + 0.5f, origin.y + j + 0.5f);

    /// <summary>Add land (only where there is none yet) inside a disc.</summary>
    public void PaintDisc(Vector2 center, float radius, int level, int regionId, float zMax = float.MaxValue)
    {
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                var p = CellXZ(i, j);
                if ((p - center).sqrMagnitude <= radius * radius && p.y < zMax) Paint(i, j, level, regionId);
            }
    }

    /// <summary>Add land (only where there is none yet) for cells whose centers are inside the rectangle.</summary>
    public void PaintRect(float xMin, float xMax, float zMin, float zMax, int level, int regionId)
    {
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                var p = CellXZ(i, j);
                if (p.x >= xMin && p.x < xMax && p.y >= zMin && p.y < zMax) Paint(i, j, level, regionId);
            }
    }

    void Paint(int i, int j, int level, int regionId)
    {
        if (height[i, j] >= 0) return;
        height[i, j] = level;
        region[i, j] = regionId;
    }

    /// <summary>Authoring override of an existing land cell's level.</summary>
    public void SetLevelAt(Vector3 world, int level)
    {
        var c = WorldToCell(world);
        if (InBounds(c) && height[c.x, c.y] >= 0) { height[c.x, c.y] = level; meshDirty = colliderDirty = true; }
    }

    /// <summary>Authoring: set the water surface level on an existing land cell.</summary>
    public void SetWaterAt(Vector3 world, int level)
    {
        var c = WorldToCell(world);
        if (InBounds(c) && height[c.x, c.y] >= 0) { water[c.x, c.y] = level; meshDirty = true; }
    }

    /// <summary>
    /// What digging out the top layer of a cell at this level yields.
    /// Terrain is a resource: the upper ground is Soil, deeper down is Stone.
    /// </summary>
    public static string MaterialOfLayer(int level) => level > StoneLine ? Res.Soil : Res.Stone;
    public const int StoneLine = 2; // levels 1..2 (the bottom metre) are stone

    public void ClaimDisc(Vector2 center, float radius, int regionId)
    {
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
                if ((CellXZ(i, j) - center).sqrMagnitude <= radius * radius && claimRegion[i, j] < 0)
                    claimRegion[i, j] = regionId;
    }

    public void ClaimRect(float xMin, float xMax, float zMin, float zMax, int regionId)
    {
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                var p = CellXZ(i, j);
                if (p.x >= xMin && p.x < xMax && p.y >= zMin && p.y < zMax && claimRegion[i, j] < 0)
                    claimRegion[i, j] = regionId;
            }
    }

    public void Anchor(Vector3 world)
    {
        var c = WorldToCell(world);
        if (InBounds(c)) anchored[c.x, c.y] = true;
    }

    /// <summary>Cells (as world positions) of a region's land, for level-design passes.</summary>
    public IEnumerable<Vector2Int> CellsWhere(System.Func<Vector2Int, bool> predicate)
    {
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                var c = new Vector2Int(i, j);
                if (predicate(c)) yield return c;
            }
    }

    /// <summary>Raw level regardless of reveal state (-1 = none). For authoring.</summary>
    public int RawLevel(Vector2Int c) => InBounds(c) ? height[c.x, c.y] : -1;
    public void SetRawLevel(Vector2Int c, int level) { if (InBounds(c)) { height[c.x, c.y] = level; meshDirty = colliderDirty = true; } }

    // ----------------------------------------------------------------- queries

    /// <summary>Part of your domain with no land yet: Loam can Outcrop into it.</summary>
    public bool ClaimedHush(Vector2Int c) => Claimed(c) && !Exists(c);
    public int RawWater(Vector2Int c) => InBounds(c) ? water[c.x, c.y] : 0;
    /// <summary>The land cell a ray (e.g. from the mouse) hits, if it hits land.</summary>
    public bool RaycastCell(Ray ray, out Vector2Int cell, out Vector3 point)
    {
        cell = default;
        point = default;
        if (meshCollider == null || !meshCollider.Raycast(ray, out var hit, 500f)) return false;
        point = hit.point;
        // Nudge into the cell we hit (a hit on a step's side belongs to the cell behind it)
        cell = WorldToCell(hit.point - hit.normal * 0.05f);
        return true;
    }

    public Vector3 CellCenter(Vector2Int c) => new Vector3(origin.x + c.x + 0.5f, 0f, origin.y + c.y + 0.5f);

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < w && c.y < d;
    public Vector2Int WorldToCell(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x - origin.x), Mathf.FloorToInt(p.z - origin.y));

    public bool Exists(Vector2Int c) => InBounds(c) && height[c.x, c.y] >= 0 && revealed.Contains(region[c.x, c.y]);
    public bool Claimed(Vector2Int c) => InBounds(c) && claimRegion[c.x, c.y] >= 0 && revealed.Contains(claimRegion[c.x, c.y]);
    public int LevelOf(Vector2Int c) => height[c.x, c.y];
    public bool HasWater(Vector2Int c) => Exists(c) && water[c.x, c.y] > height[c.x, c.y];

    /// <summary>World position of the top-center of a cell (y = 0 if no land).</summary>
    public Vector3 CellTop(Vector2Int c)
    {
        var p = CellXZ(c.x, c.y);
        float y = InBounds(c) && height[c.x, c.y] >= 0 ? height[c.x, c.y] * LevelHeight : 0f;
        return new Vector3(p.x, y, p.y);
    }

    /// <summary>Ground height at a world position, for placing things (ignores reveal state).</summary>
    public float SurfaceY(Vector3 world) => CellTop(WorldToCell(world)).y;

    /// <summary>Water surface height at a world position, or -infinity if dry.</summary>
    public float WaterSurfaceY(Vector3 world)
    {
        var c = WorldToCell(world);
        return HasWater(c) ? WaterTopY(c) : float.NegativeInfinity;
    }

    public float WaterTopY(Vector2Int c) => water[c.x, c.y] * LevelHeight - WaterInset;

    /// <summary>
    /// True if something stands on this cell (an object) or it's anchored. The player never
    /// blocks: you can stand on what you're shaping (the controller lifts you onto new ground,
    /// and pushes you out of anything built on you).
    /// </summary>
    public bool IsBlocked(Vector2Int c, out string reason) => IsBlocked(c, out reason, ignoreFoundations: false);

    /// <summary>Same, optionally not counting foundations (building on top of one is fine).</summary>
    public bool IsBlocked(Vector2Int c, out string reason, bool ignoreFoundations)
    {
        reason = null;
        if (!InBounds(c)) return false;
        if (anchored[c.x, c.y]) { reason = "Something precious grows there."; return true; }

        var center = CellTop(c) + Vector3.up * 1f;
        foreach (var col in Physics.OverlapBox(center, new Vector3(0.42f, 0.98f, 0.42f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (col == meshCollider || col.CompareTag("Player")) continue;
            if (ignoreFoundations && col.GetComponent<Foundation>() != null) continue;
            reason = $"The {col.name} is in the way.";
            return true;
        }
        return false;
    }

    // -------------------------------------------------------------------- saves

    public TerrainState CaptureState()
    {
        var s = new TerrainState { width = w, depth = d, smooth = Smooth };
        s.height = new int[w * d]; s.water = new int[w * d]; s.region = new int[w * d]; s.claim = new int[w * d];
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                int k = j * w + i;
                s.height[k] = height[i, j]; s.water[k] = water[i, j]; s.region[k] = region[i, j]; s.claim[k] = claimRegion[i, j];
            }
        s.revealed = new int[revealed.Count];
        revealed.CopyTo(s.revealed);
        return s;
    }

    public void RestoreState(TerrainState s)
    {
        if (s == null || s.width != w || s.depth != d || s.height == null) { Debug.LogWarning("Saved terrain doesn't fit this level; keeping the level's own."); return; }
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                int k = j * w + i;
                height[i, j] = s.height[k]; water[i, j] = s.water[k]; region[i, j] = s.region[k]; claimRegion[i, j] = s.claim[k];
                rise[i, j] = 1f;
            }
        revealed.Clear();
        foreach (var r in s.revealed) revealed.Add(r);
        unfolding.Clear();
        Smooth = s.smooth;
        meshDirty = colliderDirty = true;
    }

    // ------------------------------------------------------------------- edits

    public void SetLevel(Vector2Int c, int level)
    {
        height[c.x, c.y] = Mathf.Clamp(level, MinLevel, MaxLevel);
        meshDirty = colliderDirty = true;
    }

    /// <summary>Create new land in the Hush (always visible from now on).</summary>
    public void AddLand(Vector2Int c, int level)
    {
        height[c.x, c.y] = Mathf.Clamp(level, MinLevel, MaxLevel);
        region[c.x, c.y] = 0;
        water[c.x, c.y] = 0;
        rise[c.x, c.y] = 1f;
        meshDirty = colliderDirty = true;
    }

    public void SetSmooth(bool smooth)
    {
        Smooth = smooth;
        meshDirty = colliderDirty = true;
    }

    // ------------------------------------------------------------------- water

    readonly HashSet<Vector2Int> seen = new HashSet<Vector2Int>();
    readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();

    /// <summary>
    /// Would raising water one level at this cell stay contained? Fills the connected
    /// basin (cells lower than the new surface). Fails if it would pour off an edge
    /// into the Hush or need more than `capacity` cells.
    /// </summary>
    public WellResult SimulateWell(Vector2Int c, int capacity, List<Vector2Int> basin, out int surface)
    {
        basin.Clear();
        surface = 0;
        if (!Exists(c)) return WellResult.NoGround;
        surface = Mathf.Max(height[c.x, c.y], water[c.x, c.y]) + 1;
        if (surface > MaxLevel) return WellResult.TooHigh;

        seen.Clear(); queue.Clear();
        seen.Add(c); queue.Enqueue(c);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            basin.Add(cur);
            if (basin.Count > capacity) return WellResult.TooBig;
            foreach (var dir in Dirs)
            {
                var n = cur + dir;
                if (!Exists(n)) return WellResult.Spills;
                if (height[n.x, n.y] < surface && seen.Add(n)) queue.Enqueue(n);
            }
        }
        return WellResult.Ok;
    }

    public void ApplyWell(List<Vector2Int> basin, int surface)
    {
        foreach (var b in basin) water[b.x, b.y] = Mathf.Max(water[b.x, b.y], surface);
        meshDirty = true;
    }

    /// <summary>Lower a connected body of water by one level.</summary>
    public void Drain(Vector2Int c)
    {
        if (!HasWater(c)) return;
        int s = water[c.x, c.y];
        seen.Clear(); queue.Clear();
        seen.Add(c); queue.Enqueue(c);
        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            water[cur.x, cur.y] = s - 1 > height[cur.x, cur.y] ? s - 1 : 0;
            foreach (var dir in Dirs)
            {
                var n = cur + dir;
                if (HasWater(n) && water[n.x, n.y] == s && seen.Add(n)) queue.Enqueue(n);
            }
        }
        meshDirty = true;
    }

    // ----------------------------------------------------------- manifestation

    /// <summary>
    /// Reveal a region: its cells rise out of the Hush in a wave spreading from `from`.
    /// Returns how long the wave takes.
    /// </summary>
    public float Unfold(int regionId, Vector3 from, float speed)
    {
        if (!revealed.Add(regionId)) return 0f;
        unfolding.Clear();
        float maxDelay = 0f;
        var from2 = new Vector2(from.x, from.z);
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                if (region[i, j] != regionId || height[i, j] < 0) continue;
                float delay = Vector2.Distance(CellXZ(i, j), from2) / speed;
                rise[i, j] = 0f;
                unfolding.Add((new Vector2Int(i, j), delay));
                maxDelay = Mathf.Max(maxDelay, delay);
            }
        unfoldStart = Time.time;
        meshDirty = true;
        return maxDelay + RiseSeconds;
    }

    void Update()
    {
        if (unfolding.Count == 0) return;
        float t = Time.time - unfoldStart;
        bool done = true;
        foreach (var (cell, delay) in unfolding)
        {
            float r = Mathf.Clamp01((t - delay) / RiseSeconds);
            rise[cell.x, cell.y] = r;
            if (r < 1f) done = false;
        }
        meshDirty = true;
        if (done) { unfolding.Clear(); colliderDirty = true; }
    }

    void LateUpdate()
    {
        if (meshDirty) { BuildLand(); BuildWater(); meshDirty = false; Version++; }
        if (colliderDirty && unfolding.Count == 0)
        {
            meshCollider.sharedMesh = null;
            meshCollider.sharedMesh = landMesh;
            colliderDirty = false;
        }
    }

    // ------------------------------------------------------------------ meshes

    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<int> topTris = new List<int>();
    readonly List<int> sideTris = new List<int>();
    readonly Vector2[] quad = new Vector2[4];

    bool Visible(int i, int j) =>
        i >= 0 && j >= 0 && i < w && j < d && height[i, j] >= 0 && revealed.Contains(region[i, j]) && rise[i, j] > 0.001f;

    float DisplayTop(int i, int j)
    {
        float top = height[i, j] * LevelHeight;
        float r = rise[i, j];
        return r >= 1f ? top : Mathf.LerpUnclamped(BaseY, top, EaseOutBack(r));
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.2f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    // Corner order: 0 (x0,z0)  1 (x1,z0)  2 (x1,z1)  3 (x0,z1)
    static readonly int[] CornerDx = { -1, 1, 1, -1 };
    static readonly int[] CornerDz = { -1, -1, 1, 1 };

    void ComputeCorners(int i, int j)
    {
        float top = DisplayTop(i, j);
        for (int k = 0; k < 4; k++)
        {
            if (!Smooth) { corners[i, j, k] = top; continue; }
            float sum = top; int n = 1;
            Accumulate(i + CornerDx[k], j, i, j, ref sum, ref n);
            Accumulate(i, j + CornerDz[k], i, j, ref sum, ref n);
            Accumulate(i + CornerDx[k], j + CornerDz[k], i, j, ref sum, ref n);
            corners[i, j, k] = sum / n;
        }
    }

    void Accumulate(int ni, int nj, int i, int j, ref float sum, ref int n)
    {
        // Only blend with neighbors within one level: bigger steps stay cliffs
        if (!Visible(ni, nj) || Mathf.Abs(height[ni, nj] - height[i, j]) > 1) return;
        sum += DisplayTop(ni, nj);
        n++;
    }

    void BuildLand()
    {
        verts.Clear(); topTris.Clear(); sideTris.Clear();

        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
                if (Visible(i, j)) ComputeCorners(i, j);

        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                if (!Visible(i, j)) continue;
                float x0 = origin.x + i, x1 = x0 + 1f, z0 = origin.y + j, z1 = z0 + 1f;
                quad[0] = new Vector2(x0, z0); quad[1] = new Vector2(x1, z0);
                quad[2] = new Vector2(x1, z1); quad[3] = new Vector2(x0, z1);

                int b = verts.Count;
                for (int k = 0; k < 4; k++) verts.Add(new Vector3(quad[k].x, corners[i, j, k], quad[k].y));
                topTris.Add(b); topTris.Add(b + 3); topTris.Add(b + 2);
                topTris.Add(b); topTris.Add(b + 2); topTris.Add(b + 1);

                Side(i, j, 0, 1, i, j - 1, 3, 2); // south
                Side(i, j, 1, 2, i + 1, j, 0, 3); // east
                Side(i, j, 2, 3, i, j + 1, 1, 0); // north
                Side(i, j, 3, 0, i - 1, j, 2, 1); // west
            }

        landMesh.Clear();
        landMesh.SetVertices(verts);
        landMesh.subMeshCount = 2;
        landMesh.SetTriangles(topTris, 0);
        landMesh.SetTriangles(sideTris, 1);
        landMesh.RecalculateNormals();
        landMesh.RecalculateBounds();
    }

    /// <summary>Wall from this cell's edge down to the neighbor's matching edge (or the island base).</summary>
    void Side(int i, int j, int k1, int k2, int ni, int nj, int n1, int n2)
    {
        float a1 = corners[i, j, k1], a2 = corners[i, j, k2];
        float b1 = BaseY, b2 = BaseY;
        if (Visible(ni, nj)) { b1 = corners[ni, nj, n1]; b2 = corners[ni, nj, n2]; }
        if (a1 <= b1 + 0.001f && a2 <= b2 + 0.001f) return;
        b1 = Mathf.Min(a1, b1); b2 = Mathf.Min(a2, b2);

        int b = verts.Count;
        verts.Add(new Vector3(quad[k1].x, a1, quad[k1].y));
        verts.Add(new Vector3(quad[k2].x, a2, quad[k2].y));
        verts.Add(new Vector3(quad[k2].x, b2, quad[k2].y));
        verts.Add(new Vector3(quad[k1].x, b1, quad[k1].y));
        sideTris.Add(b); sideTris.Add(b + 1); sideTris.Add(b + 2);
        sideTris.Add(b); sideTris.Add(b + 2); sideTris.Add(b + 3);
    }

    void BuildWater()
    {
        verts.Clear(); topTris.Clear();
        for (int i = 0; i < w; i++)
            for (int j = 0; j < d; j++)
            {
                if (!Visible(i, j) || water[i, j] <= height[i, j]) continue;
                float y = WaterTopY(new Vector2Int(i, j));
                float x0 = origin.x + i, z0 = origin.y + j;
                int b = verts.Count;
                verts.Add(new Vector3(x0, y, z0));
                verts.Add(new Vector3(x0 + 1f, y, z0));
                verts.Add(new Vector3(x0 + 1f, y, z0 + 1f));
                verts.Add(new Vector3(x0, y, z0 + 1f));
                topTris.Add(b); topTris.Add(b + 3); topTris.Add(b + 2);
                topTris.Add(b); topTris.Add(b + 2); topTris.Add(b + 1);
            }
        waterMesh.Clear();
        waterMesh.SetVertices(verts);
        waterMesh.SetTriangles(topTris, 0);
        waterMesh.RecalculateNormals();
        waterMesh.RecalculateBounds();
    }
}
