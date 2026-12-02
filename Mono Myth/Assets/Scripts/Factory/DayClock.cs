using UnityEngine;

/// <summary>
/// A fast day/night cycle so farming and work have a rhythm (docs/FACTORY_AND_FARMING.md).
/// Time of day runs 0..1 (0 = midnight, 0.25 = dawn, 0.5 = noon, 0.75 = dusk).
/// Turns the scene's directional light into a sun: warm by day, soft blue at night
/// (never fully dark: the night is cozy, not scary).
///
/// Systems that don't care whether a clock exists use DayClock.Days(dt): elapsed
/// in-game days, falling back to the default day length when there's no clock.
/// </summary>
public class DayClock : MonoBehaviour
{
    public static DayClock Instance { get; private set; }

    [Tooltip("Real seconds per in-game day.")]
    public float dayLength = 240f;
    [Range(0f, 1f)] public float timeOfDay = 0.3f; // start in the morning

    public int Day { get; private set; } = 1;
    public static event System.Action<int> NewDay;

    public const float DefaultDayLength = 240f;
    const float Dawn = 0.25f, Dusk = 0.8f;

    Light sun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { NewDay = null; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        Codex.Unlock("day-night");
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>In-game days that pass in `dt` real seconds.</summary>
    public static float Days(float dt) => dt / (Instance != null ? Instance.dayLength : DefaultDayLength);

    /// <summary>True during daylight (always true without a clock).</summary>
    public static bool IsDay => Instance == null || (Instance.timeOfDay >= Dawn && Instance.timeOfDay < Dusk);

    public string TimeName
    {
        get
        {
            float t = timeOfDay;
            if (t < Dawn - 0.03f) return "Night";
            if (t < Dawn + 0.05f) return "Dawn";
            if (t < 0.45f) return "Morning";
            if (t < 0.6f) return "Midday";
            if (t < Dusk - 0.05f) return "Afternoon";
            if (t < Dusk + 0.03f) return "Dusk";
            return "Night";
        }
    }

    /// <summary>"14:30"-style clock text.</summary>
    public string ClockText
    {
        get
        {
            int minutes = Mathf.FloorToInt(timeOfDay * 24f * 60f);
            return $"{minutes / 60:00}:{minutes % 60 / 10 * 10:00}";
        }
    }

    /// <summary>
    /// Jump forward to time of day `t` (sleeping). Passing midnight starts the next day;
    /// passing dawn announces it, like time passing normally would.
    /// </summary>
    public void SkipTo(float t)
    {
        float from = timeOfDay;
        if (t >= 1f) t -= 1f;
        bool wraps = t <= from;
        if (wraps) Day++;
        timeOfDay = t;
        bool passedDawn = wraps ? (from < Dawn || t >= Dawn) : (from < Dawn && t >= Dawn);
        if (passedDawn)
        {
            NewDay?.Invoke(Day);
            WonderHud.Toast($"Day {Day}", 2f);
        }
    }

    public void Restore(int day, float time)
    {
        Day = Mathf.Max(1, day);
        timeOfDay = Mathf.Repeat(time, 1f);
    }

    void Update()
    {
        timeOfDay += Time.deltaTime / dayLength;
        if (timeOfDay >= 1f)
        {
            timeOfDay -= 1f;
            Day++;
        }
        // "New day" fires at dawn, which is when it feels like one
        float prev = timeOfDay - Time.deltaTime / dayLength;
        if (prev < Dawn && timeOfDay >= Dawn)
        {
            NewDay?.Invoke(Day);
            WonderHud.Toast($"Day {Day}", 2f);
        }

        UpdateSun();
    }

    void UpdateSun()
    {
        if (sun == null)
        {
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) return;
        }

        // Sun arcs from east (dawn) over to west (dusk); below the horizon it becomes the moon
        float dayT = Mathf.InverseLerp(Dawn, Dusk, timeOfDay);
        bool day = timeOfDay >= Dawn && timeOfDay < Dusk;
        float elevation = day ? 15f + 65f * Mathf.Sin(dayT * Mathf.PI) : 55f;
        sun.transform.rotation = Quaternion.Euler(elevation, day ? Mathf.Lerp(-80f, 80f, dayT) : 30f, 0f);

        // Light: warm at the edges of the day, white at noon, soft blue at night. Blend at the edges.
        float edge = 0.04f;
        float dayAmount = Mathf.Clamp01(Mathf.Min(timeOfDay - (Dawn - edge), (Dusk + edge) - timeOfDay) / (edge * 2f));
        var noon = new Color(1f, 0.97f, 0.9f);
        var golden = new Color(1f, 0.7f, 0.45f);
        var night = new Color(0.45f, 0.55f, 0.9f);
        float warmth = 1f - Mathf.Sin(dayT * Mathf.PI); // 1 at dawn/dusk, 0 at noon
        var dayColor = Color.Lerp(noon, golden, warmth * warmth);
        sun.color = Color.Lerp(night, dayColor, dayAmount);
        sun.intensity = Mathf.Lerp(0.35f, 1.2f, dayAmount);
        RenderSettings.ambientIntensity = Mathf.Lerp(0.55f, 1f, dayAmount);
    }
}
