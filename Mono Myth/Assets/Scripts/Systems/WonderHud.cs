using UnityEngine;

/// <summary>
/// Placeholder HUD (IMGUI): Wonder total, party, the current prompt, and short toasts.
/// Swap for UI Toolkit / uGUI once the loop is proven.
/// </summary>
public class WonderHud : MonoBehaviour
{
    static string toast;
    static float toastUntil;

    SimpleIslandController player;
    GUIStyle big, small, center;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => toast = null;

    public static void Toast(string message, float seconds = 3f)
    {
        toast = message;
        toastUntil = Time.time + seconds;
        Debug.Log(message);
    }

    void OnGUI()
    {
        if (big == null)
        {
            big = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true };
            center = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        }
        if (player == null) player = FindAnyObjectByType<SimpleIslandController>();

        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        GUI.Label(new Rect(20, 16, 400, 40), $"Wonder: {wonder}", big);

        if (player != null && player.Party.Count > 0)
        {
            var sb = new System.Text.StringBuilder("Companions: ");
            foreach (var g in player.Party)
            {
                string hex = ColorUtility.ToHtmlStringRGB(g.color);
                sb.Append(g == player.Active
                    ? $"<b><color=#{hex}>[{g.glimmerName}]</color></b>  "
                    : $"<color=#{hex}>{g.glimmerName}</color>  ");
            }
            if (player.Party.Count > 1) sb.Append("  (Q to switch)");
            GUI.Label(new Rect(20, 56, 600, 30), sb.ToString(), small);
        }

        if (player != null && !string.IsNullOrEmpty(player.Prompt))
            GUI.Label(new Rect(0, Screen.height - 80, Screen.width, 40), player.Prompt, center);

        if (toast != null && Time.time < toastUntil)
            GUI.Label(new Rect(0, 100, Screen.width, 40), toast, center);
    }
}
