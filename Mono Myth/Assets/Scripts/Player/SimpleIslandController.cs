using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter view controller. Reads Keyboard and Gamepad directly
/// (no actions asset required), turns to face movement, and interacts
/// with whatever is nearest within reach.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleIslandController : MonoBehaviour
{
    public float speed = 5f;
    public float turnSpeed = 720f;
    public float gravity = -20f;
    public float interactRadius = 2f;
    public Transform cameraTransform;
    public Glimmer companion;

    /// <summary>What pressing interact would do right now (shown by the HUD). Empty if nothing.</summary>
    public string Prompt { get; private set; } = "";

    CharacterController controller;
    float verticalVelocity;

    void Awake() => controller = GetComponent<CharacterController>();

    void Update()
    {
        Vector2 input = ReadMove();
        Vector3 move = new Vector3(input.x, 0f, input.y);

        if (cameraTransform != null)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            move = fwd * input.y + right * input.x;
        }
        if (move.sqrMagnitude > 1f) move.Normalize();

        if (move.sqrMagnitude > 0.01f)
        {
            var targetRot = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((move * speed + Vector3.up * verticalVelocity) * Time.deltaTime);

        // Respawn if you walk off the island
        if (transform.position.y < -10f)
        {
            controller.enabled = false;
            transform.position = new Vector3(0f, 1.5f, 5f);
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        var target = FindInteractable(out string prompt);
        Prompt = prompt;
        if (target != null && InteractPressed())
            Interact(target);
    }

    static Vector2 ReadMove()
    {
        Vector2 v = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
        }
        var pad = Gamepad.current;
        if (pad != null) v += pad.leftStick.ReadValue();
        return Vector2.ClampMagnitude(v, 1f);
    }

    static bool InteractPressed()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        return (kb != null && kb.eKey.wasPressedThisFrame)
            || (pad != null && pad.buttonSouth.wasPressedThisFrame);
    }

    /// <summary>Nearest thing in reach that we can do something with.</summary>
    Component FindInteractable(out string prompt)
    {
        prompt = "";
        Component best = null;
        float bestDist = float.MaxValue;
        foreach (var col in Physics.OverlapSphere(transform.position + Vector3.up, interactRadius))
        {
            Component c = null;
            string p = null;

            if (companion != null && col.TryGetComponent(out Burnable burnable))
            { c = burnable; p = $"[E] {companion.glimmerName}: Burn bramble"; }
            else if (companion != null && col.TryGetComponent(out Hearth hearth))
            { c = hearth; p = hearth.Ready ? $"[E] {companion.glimmerName}: Tend hearth" : "Hearth is warm (resting)"; }
            else if (col.TryGetComponent(out ManifestationAltar altar))
            { c = altar; p = $"[E] Manifest ({altar.wonderCost} Wonder)"; }

            if (c == null) continue;
            float d = (col.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = c; prompt = p; }
        }
        return best;
    }

    void Interact(Component target)
    {
        switch (target)
        {
            case Burnable b:
                companion.UseField(b.transform.position);
                break;
            case Hearth h when h.Ready:
                companion.UseHearth();
                h.Consume();
                break;
            case ManifestationAltar a:
                a.AttemptManifest();
                break;
        }
    }
}
