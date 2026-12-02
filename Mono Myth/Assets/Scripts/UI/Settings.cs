using UnityEngine;

/// <summary>Player options (not part of any save): kept in PlayerPrefs between sessions.</summary>
public static class Settings
{
    static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => loaded = false;

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        UiKit.UserScale = PlayerPrefs.GetFloat("ui.scale", 1f);
        NavHud.ShowCompass = PlayerPrefs.GetInt("ui.compass", 1) == 1;
        NavHud.ShowPipMap = PlayerPrefs.GetInt("ui.pipmap", 1) == 1;
        NavHud.ShowQuestBox = PlayerPrefs.GetInt("ui.questbox", 1) == 1;
        NavHud.ShowWorldMarkers = PlayerPrefs.GetInt("ui.markers", 1) == 1;
        WonderHud.ShowPickups = PlayerPrefs.GetInt("ui.pickups", 1) == 1;
        Tiredness.ShowGauges = PlayerPrefs.GetInt("ui.energy", 1) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("ui.scale", UiKit.UserScale);
        PlayerPrefs.SetInt("ui.compass", NavHud.ShowCompass ? 1 : 0);
        PlayerPrefs.SetInt("ui.pipmap", NavHud.ShowPipMap ? 1 : 0);
        PlayerPrefs.SetInt("ui.questbox", NavHud.ShowQuestBox ? 1 : 0);
        PlayerPrefs.SetInt("ui.markers", NavHud.ShowWorldMarkers ? 1 : 0);
        PlayerPrefs.SetInt("ui.pickups", WonderHud.ShowPickups ? 1 : 0);
        PlayerPrefs.SetInt("ui.energy", Tiredness.ShowGauges ? 1 : 0);
        PlayerPrefs.Save();
    }
}
