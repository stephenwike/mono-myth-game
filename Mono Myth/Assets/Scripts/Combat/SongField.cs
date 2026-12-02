using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Glimmer song: a warm patch of Wonder where Glimmers are singing.
/// Doubts inside are soothed over time (their Doubt drains) and can't start attacks.
/// Wisps won't willingly enter: "a bright Wonder patch the Dread cannot look at" (PLAYBOOK §2).
/// More singers → bigger, stronger patch.
/// </summary>
public class SongField : MonoBehaviour
{
    public static readonly List<SongField> All = new List<SongField>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    public float radius = 3f;
    public float soothePerSecond = 10f;
    public Combatant source;
    float endAt, nextNote;
    int noteIndex;
    Renderer disc;
    Light glow;

    static readonly float[] Notes = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 783.99f, 659.25f, 587.33f };

    public static SongField Create(Vector3 center, int singers, Combatant source, float seconds = 6f)
    {
        var grid = TerrainGrid.Instance;
        float y = grid != null ? grid.SurfaceY(center) : center.y;
        float radius = 1.5f + 1.25f * singers;

        var go = Shapes.Make(PrimitiveType.Cylinder, "SongField", new Vector3(center.x, y + 0.04f, center.z),
            new Vector3(radius * 2f, 0.01f, radius * 2f), new Color(1f, 0.85f, 0.45f), collider: false);
        var f = go.AddComponent<SongField>();
        f.radius = radius;
        f.soothePerSecond = 6f * singers + 4f;
        f.source = source;
        f.endAt = Time.time + seconds;
        f.disc = go.GetComponent<Renderer>();

        var lightGo = new GameObject("SongLight");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.position = new Vector3(center.x, y + 2f, center.z);
        f.glow = lightGo.AddComponent<Light>();
        f.glow.color = new Color(1f, 0.85f, 0.5f);
        f.glow.range = radius * 2.5f;
        f.glow.intensity = 3f;

        Fx.Burst(new Vector3(center.x, y + 1f, center.z), new Color(1f, 0.9f, 0.6f), 40 + 20 * singers);
        CombatHud.Popup(new Vector3(center.x, y + 3f, center.z), singers > 1 ? "The Glimmers sing together" : "A Glimmer sings", new Color(1f, 0.9f, 0.6f), big: true);
        return f;
    }

    public static bool Covers(Vector3 position)
    {
        foreach (var f in All)
            if (f != null && Combatant.FlatDistance(position, f.transform.position) <= f.radius) return true;
        return false;
    }

    /// <summary>Nearest field whose edge is within `margin` of position (for avoidance).</summary>
    public static SongField NearestThreatening(Vector3 position, float margin)
    {
        SongField best = null;
        float bestD = float.MaxValue;
        foreach (var f in All)
        {
            if (f == null) continue;
            float d = Combatant.FlatDistance(position, f.transform.position) - f.radius;
            if (d < margin && d < bestD) { bestD = d; best = f; }
        }
        return best;
    }

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        float left = endAt - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }

        // Calm every Doubt inside
        var inside = new List<Combatant>();
        foreach (var d in Combatant.Living(Team.Doubt))
            if (Combatant.FlatDistance(d.transform.position, transform.position) <= radius) inside.Add(d);
        foreach (var d in inside) d.SootheOverTime(soothePerSecond * Time.deltaTime, source);

        // Pulse and fade
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
        float fade = Mathf.Clamp01(left / 1f);
        disc.material.color = Color.Lerp(new Color(0.9f, 0.7f, 0.35f), new Color(1f, 0.95f, 0.7f), pulse) * Mathf.Lerp(0.6f, 1f, fade);
        glow.intensity = 3f * pulse * fade;

        // A gentle melody while it lasts
        if (Time.time >= nextNote)
        {
            nextNote = Time.time + 0.45f;
            Fx.Chime(0.1f, 0.25f, Notes[noteIndex++ % Notes.Length]);
        }
    }
}
