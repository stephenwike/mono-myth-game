using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Three-quarter view controller. Reads Keyboard and Gamepad directly.
///   Move        WASD / left stick
///   Interact    E / South          — nearest Interactable in reach
///   Second act  X / North          — its secondary action (assign a worker, kindle...)
///   Use tool    F / West           — active Glimmer's selected tool on the targeted cell
///   Aim         mouse              — while the mouse is moving (and for a few seconds after),
///                                    the cell under it is the target if it's within reach;
///                                    otherwise the cell in front of you
///   Click       left mouse         — on the aimed cell: interact with what's there, or use the tool
///               right mouse        — the second action on what's there (X)
///   Next tool   R / D-pad right
///   Switch      Q / shoulders      — change active Glimmer
///   Terrain     T                  — toggle blocky / smooth terrain look
///   Go home     Backspace / Select — return to the start (if you get stuck)
/// Floats in water deep enough to swim.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class SimpleIslandController : MonoBehaviour
{
    public float speed = 5f;
    public float swimSpeedFactor = 0.6f;
    public float turnSpeed = 720f;
    public float gravity = -20f;
    public float interactRadius = 2f;
    [Tooltip("How far from you the mouse can pick a target cell.")]
    public float mouseReach = 3.2f;
    [Tooltip("Seconds the mouse keeps aiming after it last moved.")]
    public float mouseAimSeconds = 4f;
    public Transform cameraTransform;
    /// <summary>Set by BuildMode: F and R belong to building, so the Glimmer tool is put away.</summary>
    public bool toolsSuppressed;

    /// <summary>What's in reach right now (shown by the HUD). Empty if nothing.</summary>
    public string Prompt { get; private set; } = "";
    /// <summary>Why the current tool can't be used on the targeted cell (empty if it can).</summary>
    public string ToolProblem { get; private set; } = "";
    public IReadOnlyList<Glimmer> Party => party;
    public Glimmer Active => party.Count > 0 ? party[activeIndex] : null;

    readonly List<Glimmer> party = new List<Glimmer>();
    int activeIndex;
    CharacterController controller;
    float verticalVelocity;
    Vector3 spawnPoint;
    GameObject cursor;
    Renderer cursorRenderer;
    float mouseActiveUntil = -1f;
    int targetFrame = -1;
    Vector2Int targetCell;
    bool targetByMouse;
    bool targetOnCell;     // the interact target sits on the aimed cell
    float lastTooFar = -99f;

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
        cursor = Shapes.Make(PrimitiveType.Cube, "ToolCursor", Vector3.zero, new Vector3(0.96f, 0.06f, 0.96f), Color.white, collider: false);
        cursorRenderer = cursor.GetComponent<Renderer>();
        cursor.SetActive(false);
    }

    public void AddCompanion(Glimmer g, bool makeActive)
    {
        if (g == null || party.Contains(g)) return;
        party.Add(g);
        Codex.Unlock("glimmers");
        Codex.Unlock("faces");
        Codex.Unlock("glimmer." + g.glimmerName);
        if (g.TryGetComponent(out GlimmerFollow follow))
        {
            follow.target = transform;
            follow.offset = FollowSlots[(party.Count - 1) % FollowSlots.Length];
        }
        SetActive(makeActive || party.Count == 1 ? party.Count - 1 : activeIndex);
    }

    public void SetActiveIndex(int index)
    {
        if (party.Count > 0) SetActive(Mathf.Clamp(index, 0, party.Count - 1));
    }

    int seenTerrainVersion = -1;

    /// <summary>
    /// The ground changed (maybe right under you): if your feet ended up inside it, step up
    /// onto the new top. Only after an edit, so ordinary walking is untouched.
    /// </summary>
    void LiftOntoGround(TerrainGrid grid)
    {
        var p = transform.position;
        float top = float.NegativeInfinity;
        const float r = 0.25f; // inside the capsule's 0.4 m radius, even on the diagonals
        foreach (var off in new[] { Vector3.zero, new Vector3(r, 0f, r), new Vector3(-r, 0f, r), new Vector3(r, 0f, -r), new Vector3(-r, 0f, -r) })
        {
            var c = grid.WorldToCell(p + off);
            if (grid.Exists(c)) top = Mathf.Max(top, grid.CellTop(c).y);
        }
        float gap = top - p.y;
        if (gap > 0.02f && gap < 3f) MoveTo(new Vector3(p.x, top + 0.02f, p.z));
    }

    void MoveTo(Vector3 pos)
    {
        controller.enabled = false;
        transform.position = pos;
        controller.enabled = true;
        if (verticalVelocity < 0f) verticalVelocity = 0f;
    }

    /// <summary>Something was just built where you stand: step out of it (once it's full size).</summary>
    public void StepOutOf(Component built, float after = 0.4f)
    {
        if (built != null) StartCoroutine(StepOutLater(built, after));
    }

    System.Collections.IEnumerator StepOutLater(Component built, float after)
    {
        yield return new WaitForSeconds(after);
        if (built == null) yield break;
        foreach (var other in built.GetComponentsInChildren<Collider>())
        {
            if (other.isTrigger) continue;
            for (int i = 0; i < 3; i++)
            {
                if (!Physics.ComputePenetration(controller, transform.position, transform.rotation,
                        other, other.transform.position, other.transform.rotation, out var dir, out var dist)) break;
                MoveTo(transform.position + dir * (dist + 0.02f));
            }
        }
    }

    /// <summary>Move the player (loading a save). The spawn point (Backspace) stays where it was.</summary>
    public void Teleport(Vector3 position, float yaw)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position + Vector3.up * 0.05f, Quaternion.Euler(0f, yaw, 0f));
        controller.enabled = true;
        verticalVelocity = 0f;
        var cam = cameraTransform != null ? cameraTransform.GetComponent<FollowCamera>() : null;
        if (cam != null) cam.SnapToTarget();
    }

    void SetActive(int index)
    {
        activeIndex = index;
        for (int i = 0; i < party.Count; i++)
            if (party[i].TryGetComponent(out GlimmerFollow f)) f.isActive = i == activeIndex;
    }

    void Update()
    {
        var grid = TerrainGrid.Instance;
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        if (GameMenu.IsOpen || BuildMode.MenuOpen) { Prompt = ""; ToolProblem = ""; cursor.SetActive(false); return; }
        bool locked = FollowCamera.IsCinematic || Tiredness.Sleeping;

        // --- Movement ---
        float waterY = grid != null ? grid.WaterSurfaceY(transform.position) : float.NegativeInfinity;
        bool swimming = transform.position.y < waterY;

        Vector2 input = locked ? Vector2.zero : ReadMove(kb, pad);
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
        else if (grid != null && !locked)
        {
            // Standing still and aiming with the mouse: turn to face the target
            var cell = TargetCell(grid);
            if (targetByMouse && cell != grid.WorldToCell(transform.position))
            {
                Vector3 to = grid.CellCenter(cell) - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to, Vector3.up), turnSpeed * Time.deltaTime);
            }
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // Buoyancy: float with feet a little under the surface, so you can step out onto a bank
        float floatY = waterY - 0.3f;
        if (transform.position.y < floatY)
            verticalVelocity = Mathf.Min(4f, (floatY - transform.position.y) * 6f + 0.5f);

        float s = speed * (swimming ? swimSpeedFactor : 1f) * Tiredness.SpeedFactor;
        if (grid != null && grid.Version != seenTerrainVersion)
        {
            seenTerrainVersion = grid.Version;
            LiftOntoGround(grid);
        }
        controller.Move((move * s + Vector3.up * verticalVelocity) * Time.deltaTime);

        bool homePressed = Pressed(kb?.backspaceKey) || (pad != null && pad.selectButton.wasPressedThisFrame);
        if (transform.position.y < -10f || (!locked && homePressed))
            ReturnHome();

        if (locked) { Prompt = ""; ToolProblem = ""; cursor.SetActive(false); return; }

        // --- Companions ---
        if (party.Count > 1)
        {
            int dir = 0;
            if (Pressed(kb?.qKey) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) dir = 1;
            if (pad != null && pad.leftShoulder.wasPressedThisFrame) dir = -1;
            if (dir != 0)
            {
                SetActive((activeIndex + dir + party.Count) % party.Count);
                WonderHud.Toast($"{Active.glimmerName} is ready", 1.5f);
            }
        }

        // --- Terrain look ---
        if (grid != null && Pressed(kb?.tKey))
        {
            grid.SetSmooth(!grid.Smooth);
            WonderHud.Toast($"Terrain: {(grid.Smooth ? "Smooth" : "Blocky")}", 1.5f);
        }

        // --- Clicks: act on the aimed cell ---
        var mouse = Mouse.current;
        bool leftClick = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool rightClick = mouse != null && mouse.rightButton.wasPressedThisFrame;
        if ((leftClick || rightClick) && grid != null)
        {
            TargetCell(grid);
            if (!targetByMouse)
            {
                leftClick = rightClick = false;
                if (Time.unscaledTime - lastTooFar > 1.5f) { lastTooFar = Time.unscaledTime; WonderHud.Toast("Too far away: get closer.", 1.5f); }
            }
        }

        // --- Interact (E) ---
        var target = FindInteractable(out string prompt, out bool canUse);
        bool clickHere = target != null && targetOnCell;
        Prompt = prompt ?? "";
        bool canSecond = false;
        string second = target != null ? target.GetSecondaryPrompt(Active, out canSecond) : null;
        if (second == null) canSecond = false;
        if (!string.IsNullOrEmpty(second))
            Prompt = string.IsNullOrEmpty(Prompt) ? second : Prompt + "     " + second;
        bool clickInteract = leftClick && clickHere && canUse && !toolsSuppressed; // while placing, a click places
        if (target != null && canUse && (Pressed(kb?.eKey) || (pad != null && pad.buttonSouth.wasPressedThisFrame) || clickInteract))
            target.Interact(Active);
        else if (target != null && canSecond && (Pressed(kb?.xKey) || (pad != null && pad.buttonNorth.wasPressedThisFrame) || (rightClick && clickHere)))
            target.InteractSecondary(Active);

        // --- Tools (F, or a click on a cell with nothing to interact with) ---
        if (leftClick && clickHere && !canUse && !toolsSuppressed && !string.IsNullOrEmpty(prompt))
            WonderHud.Toast(prompt, 2f); // clicked something that can't be used right now: say why
        UpdateTools(grid, kb, pad, leftClick && !clickHere);
    }

    void UpdateTools(TerrainGrid grid, Keyboard kb, Gamepad pad, bool clicked)
    {
        var g = Active;
        var tool = g != null ? g.SelectedTool : null;
        if (grid == null || tool == null || toolsSuppressed) { cursor.SetActive(false); ToolProblem = ""; return; }

        if (Pressed(kb?.rKey) || (pad != null && pad.dpad.right.wasPressedThisFrame))
        {
            g.CycleTool(1);
            tool = g.SelectedTool;
            WonderHud.Toast($"{g.glimmerName}: {tool.name}. {tool.description}", 2.5f);
        }

        var playerCell = grid.WorldToCell(transform.position);
        var cell = TargetCell(grid);
        var ctx = new ToolContext { glimmer = g, grid = grid, cell = cell, playerCell = playerCell };
        bool ok = tool.Check(ctx, out string reason);
        ToolProblem = ok ? "" : reason;

        // Cursor sits on the target's ground, water, or (over the Hush) at your level
        Vector3 pos = grid.CellTop(cell);
        if (grid.HasWater(cell)) pos.y = grid.WaterTopY(cell);
        else if (!grid.Exists(cell)) pos.y = grid.CellTop(playerCell).y;
        cursor.transform.position = pos + Vector3.up * 0.04f;
        cursorRenderer.material.color = ok ? new Color(1f, 1f, 1f) : new Color(0.9f, 0.3f, 0.3f);
        cursor.SetActive(true);

        if (Pressed(kb?.fKey) || (pad != null && pad.buttonWest.wasPressedThisFrame) || clicked)
        {
            if (ok) { tool.Apply(ctx); g.GainXP(1); Tiredness.Spend(g, Tiredness.ToolCost); }
            else WonderHud.Toast(reason, 2.5f);
        }
    }

    /// <summary>
    /// The cell you're working on: under the mouse if it's aiming and within reach, otherwise
    /// the one in front of you. Tools, interacting and building all use it. Cached per frame.
    /// </summary>
    public Vector2Int TargetCell(TerrainGrid grid)
    {
        if (targetFrame == Time.frameCount) return targetCell;
        targetFrame = Time.frameCount;
        var playerCell = grid.WorldToCell(transform.position);
        targetByMouse = MouseCell(grid, out targetCell);
        if (!targetByMouse) targetCell = FrontCell(grid, playerCell);
        return targetCell;
    }

    /// <summary>True while the mouse is aiming (it moved recently) at a cell within reach.</summary>
    public bool AimingWithMouse => targetByMouse;

    bool MouseCell(TerrainGrid grid, out Vector2Int cell)
    {
        cell = default;
        var mouse = Mouse.current;
        if (mouse == null) return false;
        if (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            mouseActiveUntil = Time.unscaledTime + mouseAimSeconds;
        if (Time.unscaledTime > mouseActiveUntil) return false;
        if (Gamepad.current != null && Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.1f) { mouseActiveUntil = -1f; return false; }

        var cam = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : Camera.main;
        if (cam == null) return false;
        var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (RaycastBuilt(ray, grid, out var builtCell)) cell = builtCell;
        else if (!grid.RaycastCell(ray, out cell, out _))
        {
            // Over the Hush (no land yet): aim on the plane at your feet, so Outcrop still works
            var plane = new Plane(Vector3.up, transform.position);
            if (!plane.Raycast(ray, out float t)) return false;
            cell = grid.WorldToCell(ray.GetPoint(t));
        }
        Vector3 c = grid.CellCenter(cell);
        return Combatant.FlatDistance(c, transform.position) <= mouseReach;
    }

    /// <summary>
    /// Did the mouse ray hit something built (a foundation, a wall) before the ground? Then aim
    /// at that cell: on a raised floor, the cell you see is the one you mean.
    /// </summary>
    bool RaycastBuilt(Ray ray, TerrainGrid grid, out Vector2Int cell)
    {
        cell = default;
        float best = float.MaxValue;
        bool found = false;
        foreach (var hit in Physics.RaycastAll(ray, 500f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= best || hit.collider.CompareTag("Player")) continue;
            best = hit.distance;
            bool built = hit.collider.GetComponent<Foundation>() != null || hit.collider.GetComponent<HomePiece>() != null;
            found = built;
            if (built) cell = grid.WorldToCell(hit.point - hit.normal * 0.05f);
        }
        return found;
    }

    /// <summary>The nearest cell in front of the player that isn't the one they stand on.</summary>
    Vector2Int FrontCell(TerrainGrid grid, Vector2Int playerCell)
    {
        Vector3 fwd = transform.forward;
        for (float dist = 0.7f; dist <= 2f; dist += 0.1f)
        {
            var c = grid.WorldToCell(transform.position + fwd * dist);
            if (c != playerCell) return c;
        }
        return playerCell;
    }

    void ReturnHome()
    {
        controller.enabled = false;
        transform.position = spawnPoint;
        controller.enabled = true;
        verticalVelocity = 0f;
        WonderHud.Toast("Back to the hearth.", 1.5f);
    }

    static bool Pressed(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.wasPressedThisFrame;

    static Vector2 ReadMove(Keyboard kb, Gamepad pad)
    {
        Vector2 v = Vector2.zero;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
        }
        if (pad != null) v += pad.leftStick.ReadValue();
        return Vector2.ClampMagnitude(v, 1f);
    }

    /// <summary>
    /// The Interactable in reach that has something to say. Whatever sits on the highlighted
    /// cell (the one in front of you) wins, so E acts on the tile you're looking at; otherwise
    /// the nearest, preferring things in front of you over things behind.
    /// </summary>
    Interactable FindInteractable(out string prompt, out bool canUse)
    {
        prompt = null;
        canUse = false;
        Interactable best = null;
        float bestDist = float.MaxValue;
        targetOnCell = false;

        var grid = TerrainGrid.Instance;
        Vector2Int playerCell = default, front = default;
        if (grid != null)
        {
            playerCell = grid.WorldToCell(transform.position);
            front = TargetCell(grid);
        }

        foreach (var col in Physics.OverlapSphere(transform.position + Vector3.up, interactRadius))
        {
            if (!col.TryGetComponent(out Interactable it)) continue;
            string p = it.GetPrompt(Active, out bool ok);
            if (p == null) continue;

            float d = (col.ClosestPoint(transform.position) - transform.position).sqrMagnitude;
            Vector3 to = it.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f && Vector3.Dot(to.normalized, transform.forward) < 0f) d += 4f; // behind you
            if (grid != null && (front != playerCell || targetByMouse) && grid.WorldToCell(it.transform.position) == front) d = -1f; // the highlighted tile
            if (d < bestDist) { bestDist = d; best = it; prompt = p; canUse = ok; targetOnCell = d < 0f; }
        }
        return best;
    }
}
