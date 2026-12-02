using UnityEngine;

/// <summary>A one-shot story moment: a line of text and a chime. Placeholder for dialogue/cutscenes.</summary>
public class StoryBeat : Interactable, ISaveState
{
    public string verb = "Listen";
    [TextArea] public string message;
    bool heard;
    public bool Heard => heard;

    void Start() => MapMarker.Add(gameObject, MarkerKind.Story, verb);

    public string CaptureState() => heard ? "heard" : "";

    public void RestoreState(string state)
    {
        if (state != "heard") return;
        heard = true;
        if (TryGetComponent(out MapMarker marker)) Destroy(marker);
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = !heard;
        return heard ? null : $"[E] {verb}";
    }

    public override void Interact(Glimmer active)
    {
        heard = true;
        if (TryGetComponent(out MapMarker marker)) Destroy(marker);
        Fx.Chime(0.2f, 0.5f, 523.25f, 783.99f, 659.25f, 1046.5f);
        WonderHud.Toast(message, 7f);
    }
}
