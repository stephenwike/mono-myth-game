using UnityEngine;

/// <summary>A one-time pickup of Wonder — a reward for reaching somewhere new.</summary>
public class WonderBloom : Interactable
{
    public int wonder = 5;

    void Start() => MapMarker.Add(gameObject, MarkerKind.Bloom, "Wonder bloom");

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = true;
        return $"[E] Gather Wonder bloom (+{wonder})";
    }

    public override void Interact(Glimmer active)
    {
        Fx.Burst(transform.position, new Color(1f, 0.85f, 1f), 50);
        WonderSystem.Instance?.AddWonder(wonder, "Wonder bloom");
        gameObject.SetActive(false);
    }
}
