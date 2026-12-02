using System.Collections.Generic;
using UnityEngine;

public class QuestStep
{
    public string text;
    public string hint;                          // extra help shown in the Journal and quest box
    public System.Func<bool> done;
    public System.Func<Vector3?> target;         // where to go (markers, compass, maps); null = nowhere in particular
    public bool complete;
}

public class Quest
{
    public string id, title, summary;
    public readonly List<QuestStep> steps = new List<QuestStep>();
    public int current;

    public bool Complete => current >= steps.Count;
    public QuestStep Current => Complete ? null : steps[current];

    /// <summary>Fluent builder: quest.Step("Do the thing", () => done, () => where).</summary>
    public Quest Step(string text, System.Func<bool> done, System.Func<Vector3?> target = null, string hint = null)
    {
        steps.Add(new QuestStep { text = text, done = done, target = target, hint = hint });
        return this;
    }

    /// <summary>Target helper: follow a transform while it exists and is active.</summary>
    public static System.Func<Vector3?> At(Component c) => () => c != null && c.gameObject.activeInHierarchy ? c.transform.position : (Vector3?)null;
    public static System.Func<Vector3?> At(GameObject go) => () => go != null && go.activeInHierarchy ? go.transform.position : (Vector3?)null;
    public static System.Func<Vector3?> At(float x, float z) => () => new Vector3(x, TerrainGrid.Instance != null ? TerrainGrid.Instance.SurfaceY(new Vector3(x, 0f, z)) : 0f, z);
}

/// <summary>
/// Quests: titled chains of steps, completed in order. The tracked quest's current step
/// drives the quest box, the compass, the pip map and the world marker, so the player
/// always knows what's next and which way it is.
/// </summary>
public class QuestLog : MonoBehaviour
{
    public static QuestLog Instance { get; private set; }

    public readonly List<Quest> quests = new List<Quest>();
    public Quest Tracked { get; private set; }

    /// <summary>A waypoint the player dropped on the map (click the map again to clear).</summary>
    public Vector3? Waypoint { get; set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public Quest Add(Quest q, bool track = true)
    {
        quests.Add(q);
        if (track || Tracked == null) Tracked = q;
        return q;
    }

    public void Track(Quest q) => Tracked = q;

    /// <summary>Loading a save: put each quest back on its step, quietly.</summary>
    public void Restore(List<QuestState> states, string trackedId)
    {
        foreach (var st in states)
            foreach (var q in quests)
            {
                if (q.id != st.id) continue;
                q.current = Mathf.Clamp(st.current, 0, q.steps.Count);
                for (int i = 0; i < q.steps.Count; i++) q.steps[i].complete = i < q.current;
            }
        foreach (var q in quests) if (q.id == trackedId) Tracked = q;
    }

    public Vector3? TrackedTarget => Tracked?.Current?.target?.Invoke();

    void Update()
    {
        foreach (var q in quests)
        {
            while (!q.Complete && SafeDone(q.Current))
            {
                q.Current.complete = true;
                q.current++;
                SaveSystem.Instance?.RequestAutosave();
                if (q.Complete)
                {
                    WonderHud.Toast($"Quest complete: {q.title}", 4f);
                    Fx.Chime(0.12f, 0.5f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f);
                }
                else
                {
                    WonderHud.Notify($"Done: {q.steps[q.current - 1].text}", UiKit.Gold);
                    Fx.Chime(0.08f, 0.3f, 783.99f, 1046.5f);
                }
            }
        }

        // Keep something tracked: the next unfinished quest
        if (Tracked == null || Tracked.Complete)
            foreach (var q in quests)
                if (!q.Complete) { Tracked = q; break; }

        // Arriving at a waypoint clears it
        var player = GameObject.FindWithTag("Player");
        if (Waypoint.HasValue && player != null && Combatant.FlatDistance(player.transform.position, Waypoint.Value) < 2f)
        {
            Waypoint = null;
            WonderHud.Notify("Waypoint reached", UiKit.Soft);
        }
    }

    static bool SafeDone(QuestStep s)
    {
        try { return s.done != null && s.done(); }
        catch (System.Exception e) { Debug.LogException(e); return false; }
    }
}
