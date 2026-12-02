using System.Collections.Generic;
using UnityEngine;

public enum MarkerKind { Home, Altar, Spark, Doubt, Story, Bloom, Station, Den }

/// <summary>
/// Puts something on the maps (pip map, Mythbook map) and optionally the compass.
/// Registers while its object is active, so things hidden in an unrevealed region
/// don't spoil themselves.
/// </summary>
public class MapMarker : MonoBehaviour
{
    public static readonly List<MapMarker> All = new List<MapMarker>();

    public MarkerKind kind;
    public string label;
    public bool onCompass = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => All.Clear();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public Color Color => ColorOf(kind);

    public static Color ColorOf(MarkerKind k)
    {
        switch (k)
        {
            case MarkerKind.Home: return new Color(1f, 0.6f, 0.3f);
            case MarkerKind.Altar: return new Color(0.8f, 0.7f, 1f);
            case MarkerKind.Spark: return new Color(0.6f, 0.95f, 1f);
            case MarkerKind.Doubt: return new Color(0.65f, 0.45f, 0.9f);
            case MarkerKind.Story: return new Color(1f, 1f, 1f);
            case MarkerKind.Bloom: return new Color(1f, 0.7f, 0.95f);
            case MarkerKind.Station: return new Color(0.85f, 0.75f, 0.55f);
            case MarkerKind.Den: return new Color(0.75f, 0.6f, 0.4f);
            default: return Color.white;
        }
    }

    public static string KindName(MarkerKind k)
    {
        switch (k)
        {
            case MarkerKind.Home: return "Hearth";
            case MarkerKind.Altar: return "Altar";
            case MarkerKind.Spark: return "Spark";
            case MarkerKind.Doubt: return "Doubt";
            case MarkerKind.Story: return "Something to hear";
            case MarkerKind.Bloom: return "Wonder bloom";
            case MarkerKind.Station: return "Station";
            case MarkerKind.Den: return "Den";
            default: return k.ToString();
        }
    }

    /// <summary>Add (or update) a marker on a GameObject.</summary>
    public static MapMarker Add(GameObject go, MarkerKind kind, string label, bool onCompass = true)
    {
        if (!go.TryGetComponent(out MapMarker m)) m = go.AddComponent<MapMarker>();
        m.kind = kind;
        m.label = label;
        m.onCompass = onCompass;
        return m;
    }
}
