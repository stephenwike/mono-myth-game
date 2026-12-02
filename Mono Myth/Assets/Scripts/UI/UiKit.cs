using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared IMGUI helpers: one scale for every HUD and menu (layout is authored for a
/// 720 px tall screen), cached styles, panels, bars, and procedural icons.
/// IMGUI is the gray-box UI; the data behind it (QuestLog, Codex, MapMarker, ResourceInfo)
/// is separate so a final UI (UI Toolkit) can replace the drawing without touching it.
/// </summary>
public static class UiKit
{
    public const float BaseScale = 1.25f;
    /// <summary>Player setting (Options tab).</summary>
    public static float UserScale = 1f;

    public static float Scale => Mathf.Max(0.5f, Screen.height / 720f * BaseScale * UserScale);

    public static readonly Color Gold = new Color(1f, 0.83f, 0.45f);
    public static readonly Color Soft = new Color(0.8f, 0.8f, 0.85f);
    public static readonly Color Ink = new Color(0.07f, 0.06f, 0.1f);

    static readonly Dictionary<(int, bool, TextAnchor, bool), GUIStyle> styles = new Dictionary<(int, bool, TextAnchor, bool), GUIStyle>();
    static Texture2D circle, triangle, diamond;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => styles.Clear(); // GUI skins can change between plays

    /// <summary>Apply the UI scale. Returns the virtual screen size to lay out in.</summary>
    public static Vector2 Begin()
    {
        float s = Scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        return new Vector2(Screen.width / s, Screen.height / s);
    }

    public static GUIStyle Text(int size, bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft, bool wrap = false)
    {
        var key = (size, bold, anchor, wrap);
        if (!styles.TryGetValue(key, out var st))
        {
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = anchor, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow,
            };
            st.normal.textColor = Color.white;
            styles[key] = st;
        }
        return st;
    }

    public static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Panel(Rect r, float alpha = 0.4f) => Fill(r, new Color(0f, 0f, 0f, alpha));

    public static void Outline(Rect r, Color c, float t = 1f)
    {
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    public static void Bar(Rect r, float t, Color c)
    {
        Fill(r, new Color(1f, 1f, 1f, 0.18f));
        Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), c);
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    public static string Tint(string text, Color c) => $"<color=#{Hex(c)}>{text}</color>";

    // ------------------------------------------------------------ icons

    public static Texture2D Circle => circle != null ? circle : circle = MakeIcon((x, y) => new Vector2(x - 0.5f, y - 0.5f).magnitude < 0.46f);
    public static Texture2D Diamond => diamond != null ? diamond : diamond = MakeIcon((x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) < 0.48f);
    /// <summary>Points up (toward +y in texture = top of screen).</summary>
    public static Texture2D Triangle => triangle != null ? triangle : triangle = MakeIcon((x, y) => y > 0.08f && Mathf.Abs(x - 0.5f) < (1f - y) * 0.45f);

    static Texture2D MakeIcon(System.Func<float, float, bool> inside)
    {
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 4x supersampling for soft edges
                int hits = 0;
                for (int s = 0; s < 4; s++)
                    if (inside((x + 0.25f + 0.5f * (s % 2)) / n, (y + 0.25f + 0.5f * (s / 2)) / n)) hits++;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(hits * 255 / 4));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    public static void Icon(Texture2D tex, Vector2 center, float size, Color c, float angleDeg = 0f)
    {
        var old = GUI.color;
        var oldMatrix = GUI.matrix;
        GUI.color = c;
        if (angleDeg != 0f) GUIUtility.RotateAroundPivot(angleDeg, center);
        GUI.DrawTexture(new Rect(center.x - size / 2f, center.y - size / 2f, size, size), tex);
        GUI.matrix = oldMatrix;
        GUI.color = old;
    }

    /// <summary>World position → GUI coordinates (scaled). False if behind the camera.</summary>
    public static bool ToGui(Camera cam, Vector3 world, out Vector2 p)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        float s = Scale;
        p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        return sp.z > 0f;
    }

    /// <summary>Draw GUI.tooltip (set by GUIContent tooltips) next to the mouse.</summary>
    public static void DrawTooltip(Vector2 screenSize)
    {
        string tip = GUI.tooltip;
        if (string.IsNullOrEmpty(tip)) return;
        var style = Text(14, wrap: true);
        float w = 280f;
        float h = style.CalcHeight(new GUIContent(tip), w - 16f) + 12f;
        Vector2 m = Event.current.mousePosition + new Vector2(16f, 16f);
        if (m.x + w > screenSize.x) m.x = screenSize.x - w - 4f;
        if (m.y + h > screenSize.y) m.y = screenSize.y - h - 4f;
        var r = new Rect(m.x, m.y, w, h);
        Fill(r, new Color(0.08f, 0.07f, 0.12f, 0.95f));
        Outline(r, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
        GUI.Label(new Rect(r.x + 8, r.y + 6, w - 16, h - 12), tip, style);
    }
}
