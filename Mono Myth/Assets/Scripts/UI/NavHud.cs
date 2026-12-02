using UnityEngine;

/// <summary>
/// Always-on navigation HUD:
///   Compass (top center): N/E/S/W plus marker ticks; the quest target shows its distance.
///   Pip map (top right): the land around you, north up, with markers; the quest target
///     clamps to the rim when it's out of range.
///   Clock line (under the pip map) when there's a day clock.
///   Quest box (under that): the tracked quest's current step and hint.
///   World marker: a diamond over the quest target (and your waypoint), or an arrow at the
///     screen edge pointing to it when it's off screen.
/// Each piece can be turned off in the Mythbook's Options.
/// </summary>
public class NavHud : MonoBehaviour
{
    public static bool ShowCompass = true, ShowPipMap = true, ShowQuestBox = true, ShowWorldMarkers = true;
    public float pipMapMeters = 36f;

    bool combatScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => ShowCompass = ShowPipMap = ShowQuestBox = ShowWorldMarkers = true;

    void Start() => combatScene = FindAnyObjectByType<CombatHud>() != null; // its panel lives top right

    void OnGUI()
    {
        if (GameMenu.IsOpen || FollowCamera.IsCinematic) return;
        GUI.depth = 5;
        var size = UiKit.Begin();
        float W = size.x, H = size.y;
        var cam = Camera.main;
        var player = GameObject.FindWithTag("Player");
        if (cam == null || player == null) return;

        var log = QuestLog.Instance;
        Vector3? quest = log != null ? log.TrackedTarget : null;
        Vector3? waypoint = log != null ? log.Waypoint : null;

        if (ShowWorldMarkers)
        {
            if (quest.HasValue) WorldMarker(cam, player.transform.position, quest.Value, UiKit.Gold, W, H);
            if (waypoint.HasValue) WorldMarker(cam, player.transform.position, waypoint.Value, new Color(0.6f, 0.95f, 1f), W, H);
        }
        if (ShowCompass) Compass(cam, player.transform.position, quest, waypoint, W);

        float y = 10f;
        if (!combatScene)
        {
            if (ShowPipMap)
            {
                PipMap(new Rect(W - 180f, y, 170f, 170f), player.transform, quest, waypoint);
                y += 174f;
            }
            if (DayClock.Instance != null)
            {
                var c = DayClock.Instance;
                string when = DayClock.IsDay ? UiKit.Tint("Day", UiKit.Gold) : UiKit.Tint("Night", new Color(0.62f, 0.7f, 1f));
                UiKit.Panel(new Rect(W - 180f, y, 170f, 24f));
                GUI.Label(new Rect(W - 174f, y + 2f, 164f, 22f), $"{when} {c.Day} · {c.TimeName} {c.ClockText}", UiKit.Text(14));
                y += 28f;
            }
            if (ShowQuestBox && log != null && log.Tracked != null) QuestBox(new Rect(W - 290f, y, 280f, 0f), log.Tracked);
        }
    }

    // ------------------------------------------------------------ compass

    void Compass(Camera cam, Vector3 from, Vector3? quest, Vector3? waypoint, float W)
    {
        const float width = 360f, height = 30f;
        var r = new Rect(W / 2f - width / 2f, 8f, width, height);
        UiKit.Panel(r, 0.35f);
        float yaw = cam.transform.eulerAngles.y;

        // Cardinal letters
        string[] names = { "N", "E", "S", "W" };
        for (int i = 0; i < 4; i++)
            if (CompassX(r, yaw, i * 90f, out float x))
                GUI.Label(new Rect(x - 10, r.y + 3, 20, 22), names[i], UiKit.Text(16, bold: i == 0, anchor: TextAnchor.MiddleCenter));
        for (int i = 0; i < 8; i++)
            if (i % 2 == 1 && CompassX(r, yaw, i * 45f, out float x))
                UiKit.Fill(new Rect(x - 0.5f, r.y + 12, 1, 6), new Color(1f, 1f, 1f, 0.4f));

        // Markers
        foreach (var m in MapMarker.All)
        {
            if (!m.onCompass) continue;
            if (CompassX(r, yaw, Bearing(from, m.transform.position), out float x))
                UiKit.Icon(UiKit.Circle, new Vector2(x, r.yMax - 5), 7f, m.Color);
        }
        if (waypoint.HasValue && CompassX(r, yaw, Bearing(from, waypoint.Value), out float wx))
            UiKit.Icon(UiKit.Diamond, new Vector2(wx, r.yMax - 6), 11f, new Color(0.6f, 0.95f, 1f));
        if (quest.HasValue)
        {
            float b = Bearing(from, quest.Value);
            float qx;
            if (!CompassX(r, yaw, b, out qx)) qx = Mathf.DeltaAngle(yaw, b) > 0 ? r.xMax - 6 : r.x + 6; // pinned to the side it's on
            UiKit.Icon(UiKit.Diamond, new Vector2(qx, r.yMax - 6), 13f, UiKit.Gold);
            float dist = Combatant.FlatDistance(from, quest.Value);
            GUI.Label(new Rect(qx - 30, r.yMax + 1, 60, 18), UiKit.Tint($"{dist:0} m", UiKit.Gold), UiKit.Text(13, anchor: TextAnchor.UpperCenter));
        }
    }

    static float Bearing(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    /// <summary>Strip shows ±90° around the camera's heading.</summary>
    static bool CompassX(Rect r, float yaw, float bearing, out float x)
    {
        float delta = Mathf.DeltaAngle(yaw, bearing);
        x = r.center.x + delta / 90f * (r.width / 2f - 8f);
        return Mathf.Abs(delta) <= 90f;
    }

    // ------------------------------------------------------------ pip map

    void PipMap(Rect r, Transform player, Vector3? quest, Vector3? waypoint)
    {
        var tex = MapTexture.Get();
        var grid = TerrainGrid.Instance;
        if (tex == null || grid == null) return;

        UiKit.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0f, 0f, 0f, 0.55f));
        float span = pipMapMeters;
        Vector3 p = player.position;
        var uv = new Rect((p.x - span / 2f - grid.Origin.x) / grid.Width, (p.z - span / 2f - grid.Origin.y) / grid.Depth,
                          span / grid.Width, span / grid.Depth);
        GUI.DrawTextureWithTexCoords(r, tex, uv);

        Vector2 ToPip(Vector3 w) => new Vector2(
            r.x + (w.x - (p.x - span / 2f)) / span * r.width,
            r.yMax - (w.z - (p.z - span / 2f)) / span * r.height);

        foreach (var m in MapMarker.All)
        {
            var pt = ToPip(m.transform.position);
            if (r.Contains(pt)) UiKit.Icon(UiKit.Circle, pt, 8f, m.Color);
        }
        if (waypoint.HasValue) RimIcon(r, ToPip(waypoint.Value), new Color(0.6f, 0.95f, 1f), 12f);
        if (quest.HasValue) RimIcon(r, ToPip(quest.Value), UiKit.Gold, 13f);

        // You: an arrow pointing the way you face
        float facing = player.eulerAngles.y;
        UiKit.Icon(UiKit.Triangle, r.center, 13f, Color.white, facing);
        UiKit.Outline(r, new Color(1f, 1f, 1f, 0.35f));
        GUI.Label(new Rect(r.x + 4, r.y + 1, 20, 18), "N", UiKit.Text(12, bold: true));
    }

    /// <summary>Icon at the point, or clamped to the rim (as an arrow) if it's outside the map.</summary>
    static void RimIcon(Rect r, Vector2 pt, Color c, float size)
    {
        if (r.Contains(pt)) { UiKit.Icon(UiKit.Diamond, pt, size, c); return; }
        Vector2 dir = pt - r.center;
        float k = Mathf.Min((r.width / 2f - 6f) / Mathf.Max(0.01f, Mathf.Abs(dir.x)), (r.height / 2f - 6f) / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
        Vector2 edge = r.center + dir * k;
        float angle = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;
        UiKit.Icon(UiKit.Triangle, edge, size, c, angle);
    }

    // ------------------------------------------------------------ quest box

    void QuestBox(Rect at, Quest q)
    {
        var step = q.Current;
        var body = UiKit.Text(14, wrap: true);
        string text = step != null ? $"> {step.text}" : "Complete!";
        string hint = step != null && !string.IsNullOrEmpty(step.hint) ? $"\n<i><color=#BBBBBB>{step.hint}</color></i>" : "";
        float h = 26f + body.CalcHeight(new GUIContent(text + hint), at.width - 16f) + 8f;
        var r = new Rect(at.x, at.y, at.width, h);
        UiKit.Panel(r);
        UiKit.Fill(new Rect(r.x, r.y, 3, r.height), UiKit.Gold);
        int done = 0;
        foreach (var s in q.steps) if (s.complete) done++;
        GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 16, 20), $"<b>{q.title}</b>  <color=#BBBBBB>{done}/{q.steps.Count}</color>", UiKit.Text(15));
        GUI.Label(new Rect(r.x + 10, r.y + 26, r.width - 16, h - 28), UiKit.Tint(text, UiKit.Gold) + hint, body);
    }

    // ------------------------------------------------------------ world marker

    static void WorldMarker(Camera cam, Vector3 from, Vector3 target, Color c, float W, float H)
    {
        float dist = Combatant.FlatDistance(from, target);
        if (dist < 2.5f) return;
        bool inFront = UiKit.ToGui(cam, target + Vector3.up * 2f, out Vector2 p);
        var screen = new Rect(30, 60, W - 60, H - 120);

        if (inFront && screen.Contains(p))
        {
            float bob = Mathf.Sin(Time.unscaledTime * 3f) * 3f;
            UiKit.Icon(UiKit.Diamond, p + new Vector2(0, bob), 16f, c);
            GUI.Label(new Rect(p.x - 40, p.y + 9 + bob, 80, 18), UiKit.Tint($"{dist:0} m", c), UiKit.Text(13, bold: true, anchor: TextAnchor.UpperCenter));
            return;
        }

        // Off screen: an arrow on the edge, pointing toward it
        Vector2 center = new Vector2(W / 2f, H / 2f);
        Vector2 dir = inFront ? p - center : center - p; // behind the camera: flip
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
        float k = Mathf.Min((screen.width / 2f) / Mathf.Max(0.01f, Mathf.Abs(dir.x)), (screen.height / 2f) / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
        Vector2 edge = center + dir * k;
        float angle = Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;
        UiKit.Icon(UiKit.Triangle, edge, 20f, c, angle);
        GUI.Label(new Rect(edge.x - 40, edge.y + 10, 80, 18), UiKit.Tint($"{dist:0} m", c), UiKit.Text(13, bold: true, anchor: TextAnchor.UpperCenter));
    }
}
