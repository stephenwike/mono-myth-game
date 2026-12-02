using UnityEngine;

/// <summary>
/// Placeholder HUD (IMGUI): Wonder, party, active Glimmer's level/tool, prompts, toasts.
/// Swap for UI Toolkit / uGUI once the loop is proven.
/// </summary>
public class WonderHud : MonoBehaviour
{
    static string toast;
    static float toastUntil;

    SimpleIslandController player;
    GUIStyle big, small, center, hint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => toast = null;

    public static void Toast(string message, float seconds = 3f)
    {
        toast = message;
        toastUntil = Time.time + seconds;
        Debug.Log(message);
    }

    [Tooltip("Overall HUD size. Layout is authored for a 720 px tall screen and scaled to fit.")]
    public float uiScale = 1.25f;

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, richText = true };
            center = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, wordWrap = true, richText = true };
            hint = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true };
            foreach (var s in new[] { big, small, center, hint }) s.normal.textColor = Color.white;
        }

        // Scale everything with screen height so text stays readable at any resolution.
        // After this, Screen.width/height are replaced by the virtual W/H below.
        float scale = Mathf.Max(0.5f, Screen.height / 720f * uiScale);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float W = Screen.width / scale, H = Screen.height / scale;

        // Soft backing panel so text reads over bright terrain
        var oldColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        GUI.DrawTexture(new Rect(10, 10, Mathf.Min(W - 20, 860), 152), Texture2D.whiteTexture);
        GUI.color = oldColor;
        if (player == null) player = FindAnyObjectByType<SimpleIslandController>();

        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        GUI.Label(new Rect(20, 14, 240, 42), $"Wonder: {wonder}", big);

        // Resources, next to Wonder
        if (Inventory.Instance != null)
        {
            var inv = new System.Text.StringBuilder();
            foreach (var (id, count) in Inventory.Instance.All())
                inv.Append($"{id} <b>{count}</b>   ");
            if (inv.Length > 0)
                GUI.Label(new Rect(260, 22, W - 280, 30), inv.ToString(), small);
        }

        if (player != null && player.Party.Count > 0)
        {
            var sb = new System.Text.StringBuilder("Companions: ");
            foreach (var g in player.Party)
            {
                string hex = ColorUtility.ToHtmlStringRGB(g.color);
                sb.Append(g == player.Active
                    ? $"<b><color=#{hex}>[{g.glimmerName} Lv{g.level}]</color></b>  "
                    : $"<color=#{hex}>{g.glimmerName} Lv{g.level}</color>  ");
            }
            if (player.Party.Count > 1) sb.Append("  (Q to switch)");
            GUI.Label(new Rect(20, 56, W - 40, 30), sb.ToString(), small);

            var a = player.Active;
            if (a != null)
            {
                string xp = a.NextLevelXp >= 0 ? $"XP {a.xp}/{a.NextLevelXp}" : "XP max";
                var tool = a.SelectedTool;
                string toolLine = tool != null
                    ? $"Tool: <b>{tool.name}</b>, {tool.description}   <i>[F] use · [R] next tool</i>"
                    : "No tools yet";
                GUI.Label(new Rect(20, 86, W - 40, 30), $"{a.glimmerName} {xp}   {toolLine}", small);
                GUI.Label(new Rect(20, 116, W - 40, 26), $"<i>Next: {a.NextUnlockHint()}</i>", hint);
            }
        }

        // Bottom: interaction prompt, or why the tool can't be used here
        if (player != null)
        {
            string line = !string.IsNullOrEmpty(player.Prompt) ? player.Prompt : player.ToolProblem;
            if (!string.IsNullOrEmpty(line))
                GUI.Label(new Rect(40, H - 110, W - 80, 60), line, center);
        }

        if (toast != null && Time.time < toastUntil)
            GUI.Label(new Rect(40, 160, W - 80, 70), toast, center);

        if (SandboxDebug.Instance != null)
            GUI.Label(new Rect(20, H - 60, W - 40, 28), $"<color=#FFD27A>{SandboxDebug.Instance.Help}</color>", hint);

        string terrain = TerrainGrid.Instance != null ? (TerrainGrid.Instance.Smooth ? "Smooth" : "Blocky") : "-";
        GUI.Label(new Rect(20, H - 34, W - 40, 28),
            $"WASD move · E interact · X second action · F use tool · R next tool · Q switch Glimmer · T terrain ({terrain}) · Backspace go home", hint);
    }
}
