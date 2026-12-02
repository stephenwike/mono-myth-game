using UnityEngine;

/// <summary>
/// A dry spring at the edge of a gap. A water Glimmer's field face raises a water bridge.
/// </summary>
public class WaterSpring : Interactable
{
    public GameObject bridge; // inactive until raised
    bool raised;

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        if (raised) { canUse = false; return null; }
        return NeedsElement(active, Element.Water, "Raise a water bridge", out canUse);
    }

    public override void Interact(Glimmer active) => active.UseField(this);

    public void RaiseBridge(Glimmer by)
    {
        if (raised || bridge == null) return;
        raised = true;
        Fx.Burst(transform.position + Vector3.up * 0.5f, by.color, 40);
        Fx.Chime(523.25f, 659.25f, 783.99f);
        StartCoroutine(Fx.PopIn(bridge.transform, 0.8f));
        WonderHud.Toast($"{by.glimmerName} raises a bridge of water!");
    }
}
