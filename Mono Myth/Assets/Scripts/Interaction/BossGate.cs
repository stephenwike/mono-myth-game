using UnityEngine;

/// <summary>
/// A guardian that holds back the next Glimmer. Defeat it and the reward (usually a
/// GlimmerSpark) appears. This is how story beats gate: no new friend until you win.
///
/// PLACEHOLDER: battle isn't built yet, so facing it is an instant win.
/// Replace Interact() with "start timeline battle → on victory, Release()".
/// </summary>
public class BossGate : Interactable, ISaveState
{
    public string bossName = "Doubt";
    public GameObject reward; // inactive until released

    bool defeated;

    void Start() => MapMarker.Add(gameObject, MarkerKind.Doubt, $"The {bossName}");

    public string CaptureState() => defeated ? "defeated" : "";

    public void RestoreState(string state)
    {
        if (state == "defeated") Destroy(gameObject); // its reward's own saved state decides whether it shows
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = !defeated;
        return defeated ? null : $"[E] Face the {bossName}  (battle not built yet: you win)";
    }

    public override void Interact(Glimmer active)
    {
        if (defeated) return;
        defeated = true;
        Release();
    }

    void Release()
    {
        if (TryGetComponent(out MapMarker marker)) Destroy(marker);
        Codex.Unlock("doubts");
        Codex.Unlock("doubt.gate");
        Fx.Burst(transform.position, new Color(0.35f, 0.25f, 0.5f), 80);
        Fx.Chime(0.12f, 0.6f, 392f, 523.25f, 659.25f, 783.99f);
        WonderHud.Toast($"The {bossName} fades into the Hush. The spark it was hiding glows free.", 4f);

        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        if (reward != null) StartCoroutine(Fx.PopIn(reward.transform, 0.6f, 0.4f));
        Destroy(gameObject, 1.5f);
    }
}
