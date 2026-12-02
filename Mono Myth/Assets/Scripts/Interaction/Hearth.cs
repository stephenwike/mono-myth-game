using UnityEngine;

/// <summary>The hearth: a fire Glimmer's hearth face fuels it for Wonder. Has a rest cooldown.</summary>
public class Hearth : Interactable
{
    public float cooldown = 5f;
    float readyAt;

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        if (Time.time < readyAt) { canUse = false; return "Hearth is warm (resting)"; }
        return NeedsElement(active, Element.Fire, "Tend hearth", out canUse);
    }

    public override void Interact(Glimmer active)
    {
        active.UseHearth(this);
        readyAt = Time.time + cooldown;
    }
}
