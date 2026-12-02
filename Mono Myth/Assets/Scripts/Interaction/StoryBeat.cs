using UnityEngine;

/// <summary>A one-shot story moment: a line of text and a chime. Placeholder for dialogue/cutscenes.</summary>
public class StoryBeat : Interactable
{
    public string verb = "Listen";
    [TextArea] public string message;
    bool heard;

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = !heard;
        return heard ? null : $"[E] {verb}";
    }

    public override void Interact(Glimmer active)
    {
        heard = true;
        Fx.Chime(0.2f, 0.5f, 523.25f, 783.99f, 659.25f, 1046.5f);
        WonderHud.Toast(message, 7f);
    }
}
