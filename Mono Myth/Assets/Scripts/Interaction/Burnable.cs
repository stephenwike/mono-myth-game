/// <summary>Brambles etc. Ember can burn these (E nearby, or the Kindle tool).</summary>
public class Burnable : Interactable
{
    public override string GetPrompt(Glimmer active, out bool canUse) =>
        NeedsElement(active, Element.Fire, "Burn bramble", out canUse);

    public override void Interact(Glimmer active)
    {
        if (KindleTool.BurnAt(active, transform.position, 1.2f) > 0)
            active.GainXP(1);
    }
}
