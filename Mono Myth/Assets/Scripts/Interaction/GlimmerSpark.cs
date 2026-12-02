using UnityEngine;

/// <summary>
/// A waiting spark. Answering it brings a new Glimmer into the party.
/// </summary>
public class GlimmerSpark : Interactable
{
    public string glimmerName = "Rill";

    void Start() => MapMarker.Add(gameObject, MarkerKind.Spark, $"{glimmerName}'s spark");

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = true;
        return "[E] Answer the spark";
    }

    public override void Interact(Glimmer active)
    {
        var player = FindAnyObjectByType<SimpleIslandController>();
        var glimmer = GlimmerLibrary.Create(glimmerName, transform.position);
        if (player == null || glimmer == null) return;

        player.AddCompanion(glimmer, makeActive: true);
        Fx.Burst(transform.position, glimmer.color, 60);
        Fx.Chime(783.99f, 987.77f, 1174.66f);
        WonderHud.Toast($"{glimmerName} joins you!  [Q] switches companions.  {glimmer.NextUnlockHint()}", 6f);
        Destroy(gameObject);
    }
}
