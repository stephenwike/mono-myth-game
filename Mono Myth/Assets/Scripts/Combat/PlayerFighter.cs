using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The demigod's own combat verbs.
///   Space / J / East  — swing (arc in front of you)
///   C / North         — call a combo when the meter is full (Ember + Rill → Steam Burst)
///   G / Left trigger  — ask nearby Glimmers to sing (a Wonder patch that soothes Doubts)
/// Movement stays with SimpleIslandController; it's paused while you're down.
/// </summary>
[RequireComponent(typeof(Combatant))]
public class PlayerFighter : MonoBehaviour
{
    public float power = 12f;
    public float cooldown = 0.45f;
    public float reach = 2.2f;
    public float arcDegrees = 110f;

    Combatant self;
    SimpleIslandController controller;
    float nextSwing;

    void Awake()
    {
        self = GetComponent<Combatant>();
        controller = GetComponent<SimpleIslandController>();
    }

    void Update()
    {
        if (controller != null) controller.enabled = !self.IsDown;
        if (self.IsDown || FollowCamera.IsCinematic) return;

        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool swing = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame))
                     || (pad != null && pad.buttonEast.wasPressedThisFrame);
        bool combo = (kb != null && kb.cKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);

        if (swing && Time.time >= nextSwing) Swing();
        if (combo) CombatDirector.Instance?.TryCallCombo(transform);

        bool sing = (kb != null && kb.gKey.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame);
        if (sing) CombatDirector.Instance?.TrySing(transform);
    }

    void Swing()
    {
        nextSwing = Time.time + cooldown;
        Vector3 fwd = transform.forward; fwd.y = 0f;
        Fx.Burst(transform.position + fwd.normalized * 1.2f + Vector3.up, new Color(1f, 0.95f, 0.8f), 12);

        foreach (var d in Combatant.Living(Team.Doubt))
        {
            Vector3 to = d.transform.position - transform.position; to.y = 0f;
            if (to.magnitude > reach) continue;
            if (Vector3.Angle(fwd, to) > arcDegrees * 0.5f) continue;
            d.Damage(power, self);
        }
    }
}
