using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Factory sandbox HUD (IMGUI, scaled like WonderHud): the day clock, the workforce
/// (who's who, what they're doing, how tired they are), the goal list, and the build line.
/// Tab hides the panels.
/// </summary>
public class FactoryHud : MonoBehaviour
{
    public float uiScale = 1.25f;
    /// <summary>Goals to show: text + done check. The first unfinished one is highlighted.</summary>
    public List<(string text, System.Func<bool> done)> goals = new List<(string, System.Func<bool>)>();

    bool hidden;
    GUIStyle line, title, center;

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame) hidden = !hidden;
    }

    void OnGUI()
    {
        if (line == null)
        {
            line = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = false };
            title = new GUIStyle(GUI.skin.label) { fontSize = 19, richText = true, fontStyle = FontStyle.Bold };
            center = new GUIStyle(GUI.skin.label) { fontSize = 19, richText = true, alignment = TextAnchor.MiddleCenter };
            foreach (var s in new[] { line, title, center }) s.normal.textColor = Color.white;
        }

        float scale = Mathf.Max(0.5f, Screen.height / 720f * uiScale);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float W = Screen.width / scale, H = Screen.height / scale;

        // Build line sits just above the interaction prompt
        if (!string.IsNullOrEmpty(BuildMode.Line))
            GUI.Label(new Rect(40, H - 150, W - 80, 30), BuildMode.Line, center);

        if (hidden)
        {
            GUI.Label(new Rect(W - 230, 240, 220, 24), "<i>[Tab] show panels</i>", line);
            return;
        }

        // ---------------- right: clock + workforce ----------------
        float panelW = 400, x = W - panelW - 10, y = 240;
        var workers = new List<Worker>(Worker.All);
        workers.Sort((a, b) => string.CompareOrdinal(a.workerName, b.workerName));
        float panelH = 70 + Mathf.Max(1, workers.Count) * 40;
        Backing(new Rect(x, y, panelW, panelH));

        var clock = DayClock.Instance;
        if (clock != null)
        {
            string icon = DayClock.IsDay ? "<color=#FFD27A>Day</color>" : "<color=#9DB4FF>Night</color>";
            GUI.Label(new Rect(x + 10, y + 4, panelW - 20, 28), $"{icon} {clock.Day} · {clock.TimeName} {clock.ClockText}", title);
            Bar(new Rect(x + 10, y + 32, panelW - 20, 5), clock.timeOfDay, new Color(1f, 0.85f, 0.5f));
        }
        GUI.Label(new Rect(x + 10, y + 42, panelW - 20, 24), $"<b>Workforce</b> ({workers.Count})   <i>work songs sung: {FactoryStats.songs}</i>", line);

        float ry = y + 66;
        if (workers.Count == 0)
            GUI.Label(new Rect(x + 10, ry, panelW - 20, 36), "<i>No kindled Glimmers yet. Spend Wonder at the hearth [X].</i>", line);
        foreach (var w in workers)
        {
            string hex = ColorUtility.ToHtmlStringRGB(w.color);
            string job = w.Job != null ? w.Job.stationName : "idle";
            GUI.Label(new Rect(x + 10, ry, panelW - 20, 20),
                $"<color=#{hex}><b>{w.workerName}</b></color> {w.kind} · {Worker.TraitText(w.trait)} · Spd {w.speed} Wis {w.wisdom} · <i>{job}</i>", line);
            GUI.Label(new Rect(x + 24, ry + 18, panelW - 120, 20), $"<color=#CCCCCC>{w.Intent}</color>", line);
            Bar(new Rect(x + panelW - 90, ry + 24, 76, 6), w.energy, Color.Lerp(new Color(0.9f, 0.4f, 0.3f), new Color(0.5f, 0.9f, 0.5f), w.energy));
            ry += 40;
        }

        // ---------------- left: goals ----------------
        if (goals.Count == 0) return;
        float gx = 10, gy = 240, gw = 430;
        Backing(new Rect(gx, gy, gw, 34 + goals.Count * 22));
        int done = 0;
        foreach (var g in goals) if (g.done()) done++;
        GUI.Label(new Rect(gx + 10, gy + 4, gw - 20, 26), $"Goals {done}/{goals.Count}", title);
        bool currentShown = false;
        for (int i = 0; i < goals.Count; i++)
        {
            bool isDone = goals[i].done();
            string text;
            if (isDone) text = $"<color=#8FD18F>+ {goals[i].text}</color>";
            else if (!currentShown) { text = $"<color=#FFD27A><b>> {goals[i].text}</b></color>"; currentShown = true; }
            else text = $"<color=#BBBBBB>- {goals[i].text}</color>";
            GUI.Label(new Rect(gx + 10, gy + 32 + i * 22, gw - 14, 22), text, line);
        }
    }

    static void Backing(Rect r)
    {
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Bar(Rect r, float t, Color c)
    {
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.2f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
