using UnityEngine;

/// <summary>
/// Paints the terrain grid into a texture, one pixel per cell (north = up), and keeps it
/// current as the land changes. Shared by the pip map and the Mythbook map.
///   Hush: near-black. Hush inside your domain: faint violet (Outcrop can build there).
///   Land: grass, shaded lighter the higher it is; stone gray at and below the stone line.
///   Water: blue, deeper is darker. Land outside your domain: dimmed.
///   Your domain's edge: a warm gold rim.
/// Unrevealed regions don't exist yet, so they stay Hush: no spoilers.
/// </summary>
public static class MapTexture
{
    static Texture2D tex;
    static TerrainGrid source;
    static int version = -1;
    static float nextCheck;

    static readonly Color Hush = new Color(0.06f, 0.05f, 0.09f, 0.85f);
    static readonly Color DomainHush = new Color(0.24f, 0.2f, 0.34f, 0.9f);
    static readonly Color Grass = new Color(0.45f, 0.66f, 0.36f);
    static readonly Color StoneC = new Color(0.55f, 0.55f, 0.58f);
    static readonly Color WaterC = new Color(0.3f, 0.6f, 0.95f);
    static readonly Color Edge = new Color(1f, 0.82f, 0.45f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { tex = null; source = null; version = -1; nextCheck = 0f; }

    /// <summary>The current map, or null if there's no terrain.</summary>
    public static Texture2D Get()
    {
        var grid = TerrainGrid.Instance;
        if (grid == null) return null;
        if (grid != source || tex == null || tex.width != grid.Width || tex.height != grid.Depth)
        {
            source = grid;
            tex = new Texture2D(grid.Width, grid.Depth, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            version = -1;
        }
        // Redraw at most a few times a second (unfolding changes the land every frame)
        if (grid.Version != version && Time.unscaledTime >= nextCheck)
        {
            Paint(grid);
            version = grid.Version;
            nextCheck = Time.unscaledTime + 0.25f;
        }
        return tex;
    }

    static void Paint(TerrainGrid g)
    {
        int w = g.Width, d = g.Depth;
        var px = new Color[w * d];
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                var c = new Vector2Int(i, j);
                Color col;
                if (!g.Exists(c))
                {
                    col = g.Claimed(c) ? DomainHush : Hush;
                }
                else
                {
                    int level = g.LevelOf(c);
                    if (g.HasWater(c))
                    {
                        int depth = g.RawWater(c) - level;
                        col = Color.Lerp(WaterC, WaterC * 0.55f, Mathf.Clamp01(depth / 6f));
                    }
                    else
                    {
                        col = level <= TerrainGrid.StoneLine ? StoneC : Grass;
                        col *= 0.7f + level * 0.045f;
                    }
                    if (!g.Claimed(c)) col *= 0.55f;
                    else if (IsDomainEdge(g, c)) col = Color.Lerp(col, Edge, 0.45f);
                    col.a = 1f;
                }
                px[j * w + i] = col;
            }
        tex.SetPixels(px);
        tex.Apply();
    }

    static bool IsDomainEdge(TerrainGrid g, Vector2Int c)
    {
        foreach (var dir in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
            if (!g.Claimed(c + dir)) return true;
        return false;
    }

    // ------------------------------------------------------------ coordinates

    /// <summary>World (x, z) → 0..1 map UV.</summary>
    public static Vector2 ToUv(Vector3 world)
    {
        var g = TerrainGrid.Instance;
        if (g == null) return Vector2.zero;
        return new Vector2((world.x - g.Origin.x) / g.Width, (world.z - g.Origin.y) / g.Depth);
    }

    public static Vector3 FromUv(Vector2 uv)
    {
        var g = TerrainGrid.Instance;
        if (g == null) return Vector3.zero;
        return new Vector3(g.Origin.x + uv.x * g.Width, 0f, g.Origin.y + uv.y * g.Depth);
    }
}
