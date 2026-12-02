using UnityEngine;

/// <summary>
/// The hearth: a fire Glimmer's hearth face fuels it for Wonder. Has a rest cooldown.
/// With allowKindle, [X] spends Wonder to kindle a new Glimmer of your active Glimmer's
/// kind: belief made into new friends (docs/FACTORY_AND_FARMING.md §1).
/// </summary>
public class Hearth : Interactable
{
    public float cooldown = 5f;
    public bool allowKindle;
    public int kindleBaseCost = 4;
    public int kindleCostStep = 3;
    float readyAt;

    public int KindleCost => kindleBaseCost + kindleCostStep * Worker.All.Count;

    void Start() => MapMarker.Add(gameObject, MarkerKind.Home, "Hearth");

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

    public override string GetSecondaryPrompt(Glimmer active, out bool canUse)
    {
        canUse = false;
        if (!allowKindle || active == null) return null;
        int wonder = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        canUse = wonder >= KindleCost;
        return canUse
            ? $"[X] Kindle a new {active.glimmerName} ({KindleCost} Wonder)"
            : $"Kindle a new {active.glimmerName}: needs {KindleCost} Wonder";
    }

    public override void InteractSecondary(Glimmer active)
    {
        if (!allowKindle || active == null || WonderSystem.Instance == null) return;
        int cost = KindleCost;
        if (!WonderSystem.Instance.TrySpend(cost)) return;

        Vector3 at = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 1.5f + Vector3.up;
        var w = Worker.Kindle(active, at);
        FactoryStats.kindled++;
        Codex.Unlock("kindling");
        Codex.Unlock("traits");
        Fx.Burst(at, active.color, 50);
        Fx.Chime(0.1f, 0.5f, 523.25f, 659.25f, 783.99f, 1046.5f);
        WonderHud.Toast($"{w.workerName} is kindled! A {Worker.TraitText(w.trait)} {active.glimmerName} (Speed {w.speed}, Wisdom {w.wisdom}).", 4f);
    }
}
