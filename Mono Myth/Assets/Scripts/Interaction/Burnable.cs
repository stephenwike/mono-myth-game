/// <summary>Brambles etc. A fire Glimmer's field face clears these.</summary>
public class Burnable : Interactable
{
    public override string GetPrompt(Glimmer active, out bool canUse) =>
        NeedsElement(active, Element.Fire, "Burn bramble", out canUse);

    public override void Interact(Glimmer active) => active.UseField(this);
}
