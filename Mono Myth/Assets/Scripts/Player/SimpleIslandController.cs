using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter view controller. Reads Keyboard and Gamepad directly
/// (no actions asset required), turns to face movement, keeps a party of
/// Glimmers (Q / shoulder buttons to switch the active one), and interacts
/// with the nearest Interactable in reach.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleIslandController : MonoBehaviour
{
    public float speed = 5f;
    public float turnSpeed = 720f;
    public float gravity = -20f;
    public float interactRadius = 2f;
    public Transform cameraTransform;

    /// <summary>What's in reach right now (shown by the HUD). Empty if nothing.</summary>
    public string Prompt { get; private set; } = "";
    public IReadOnlyList<Glimmer> Party => party;
    public Glimmer Active => party.Count > 0 ? party[activeIndex] : null;

    readonly List<Glimmer> party = new List<Glimmer>();
    int activeIndex;
    CharacterController controller;
    float verticalVelocity;
    Vector3 spawnPoint;

    static readonly Vector3[] FollowSlots =
    {
        new Vector3(0.8f, 1.6f, -0.3f),
        new Vector3(-0.8f, 1.6f, -0.3f),
        new Vector3(0f, 1.9f, -0.8f),
    };

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPoint = transform.position;
    }

    public void AddCompanion(Glimmer g, bool makeActive)
    {
        if (g == null || party.Contains(g)) return;
        party.Add(g);
        if (g.TryGetComponent(out GlimmerFollow follow))
        {
            follow.target = transform;
            follow.offset = FollowSlots[(party.Count - 1) % FollowSlots.Length];
        }
        if (makeActive || party.Count == 1) SetActive(party.Count - 1);
        else SetActive(activeIndex);
    }

    void SetActive(int index)
    {
        activeIndex = index;
        for (int i = 0; i < party.Count; i++)
            if (party[i].TryGetComponent(out GlimmerFollow f)) f.isActive = i == activeIndex;
    }

    void Update()
    {
        bool locked = FollowCamera.IsCinematic;
        Vector2 input = locked ? Vector2.zero : ReadMove();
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

        // Respawn if you walk off the edge
        if (transform.position.y < -10f)
        {
            controller.enabled = false;
            transform.position = spawnPoint;
            controller.enabled = true;
            verticalVelocity = 0f;
        }

        if (locked) { Prompt = ""; return; }

        if (party.Count > 1 && SwitchPressed(out int dir))
        {
            SetActive((activeIndex + dir + party.Count) % party.Count);
            WonderHud.Toast($"{Active.glimmerName} is ready", 1.5f);
        }

        var target = FindInteractable(out string prompt, out bool canUse);
        Prompt = prompt ?? "";
        if (target != null && canUse && InteractPressed())
            target.Interact(Active);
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

    static bool SwitchPressed(out int dir)
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        dir = 1;
        if ((kb != null && kb.qKey.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) return true;
        if (pad != null && pad.leftShoulder.wasPressedThisFrame) { dir = -1; return true; }
        return false;
    }

    /// <summary>Nearest Interactable in reach that has something to say.</summary>
    Interactable FindInteractable(out string prompt, out bool canUse)
    {
        prompt = null;
        canUse = false;
        Interactable best = null;
        float bestDist = float.MaxValue;

        foreach (var col in Physics.OverlapSphere(transform.position + Vector3.up, interactRadius))
        {
            if (!col.TryGetComponent(out Interactable it)) continue;
            string p = it.GetPrompt(Active, out bool ok);
            if (p == null) continue;

            float d = (col.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = it; prompt = p; canUse = ok; }
        }
        return best;
    }
}
