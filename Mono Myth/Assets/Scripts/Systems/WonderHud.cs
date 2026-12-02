using UnityEngine;

/// <summary>
/// Placeholder HUD (IMGUI): Wonder total, the current interact prompt, and short toasts.
/// Swap for UI Toolkit / uGUI once the loop is proven.
/// </summary>
public class WonderHud : MonoBehaviour
{
    static string toast;
    static float toastUntil;

    SimpleIslandController player;
    GUIStyle big, small;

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
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        }
        if (player == null) player = FindAnyObjectByType<SimpleIslandController>();

        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        GUI.Label(new Rect(20, 16, 400, 40), $"Wonder: {wonder}", big);

        if (player != null && !string.IsNullOrEmpty(player.Prompt))
            GUI.Label(new Rect(0, Screen.height - 80, Screen.width, 40), player.Prompt, small);

        if (toast != null && Time.time < toastUntil)
            GUI.Label(new Rect(0, 70, Screen.width, 40), toast, small);
    }
}
