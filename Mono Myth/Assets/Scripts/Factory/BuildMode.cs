using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Place stations on the terrain grid (docs/FACTORY_AND_FARMING.md §4: snap to the same
/// 1 m grid Loam shapes, and pay in materials, because terrain is a resource).
///
/// Two steps: a build <b>menu</b> to pick what (tabs by category, laid out from BuildCatalog,
/// so it grows with the offerings), then <b>placing</b> it on the cell in front of you.
///
///   B / D-pad up            open the menu · close everything
///   Menu:  Q/E · LB/RB       change tab (or click a tab)
///          WASD · arrows · D-pad / stick   move · mouse hovers
///          F · Enter · Space · A · click   pick it and start placing
///          Esc · B(pad)      close
///   Placing:  F / West / click   place on the target cell (the mouse picks it when it's near you;
///                            otherwise the cell in front) and keep placing, for rows
///             Tab · R · D-pad right   back to the menu
///             1–5            recent blueprints
///             X · North · right-click   take down the house piece / cot / bed you're aiming at
///             Esc · B(pad)   done
/// While building, the Glimmer tool is put away (F and R belong to building).
///
/// The "New friends" tab holds jobs nobody can do yet: they need a kind of Glimmer you
/// haven't met (Wind, Life, Lightning...), so you can see the shape of what's coming.
/// </summary>
[RequireComponent(typeof(SimpleIslandController))]
public class BuildMode : MonoBehaviour
{
    enum State { Off, Menu, Placing }

    const int Cols = 3;
    const int MaxRecent = 5;

    /// <summary>Building at all (menu or placing): Glimmer tools are put away.</summary>
    public bool Active => state != State.Off;
    /// <summary>The menu is up: the player stands still and the Mythbook keys are ignored.</summary>
    public static bool MenuOpen { get; private set; }
    /// <summary>In build mode at all (menu or placing): [X] takes built pieces down.</summary>
    public static bool Building => instanceActive;
    /// <summary>Build mode used Esc (or will): the Mythbook shouldn't open on it this frame.</summary>
    public static bool ClaimsEscape => instanceActive || escFrame == Time.frameCount;
    public static string Line { get; private set; } = "";
    /// <summary>Placing a new foundation: how many steps above the ground (0 or 1).</summary>
    public static int Raise { get; private set; }
    /// <summary>Has the player looked at a job nobody can do yet? (quest step)</summary>
    public static bool SawLockedJob { get; private set; }

    static bool instanceActive;
    static int escFrame = -1;

    State state;
    int tab;
    int index;
    Blueprint current;
    readonly List<Blueprint> recent = new List<Blueprint>();
    float navCooldown;
    Vector2 lastMouse;
    Vector2Int lastPainted = new Vector2Int(int.MinValue, int.MinValue);

    SimpleIslandController player;
    GameObject ghost;
    Renderer ghostRenderer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Line = ""; SawLockedJob = false; MenuOpen = false; instanceActive = false; escFrame = -1; Raise = 0; }

    void Awake()
    {
        player = GetComponent<SimpleIslandController>();
        ghost = Shapes.Make(PrimitiveType.Cube, "BuildGhost", Vector3.zero, Vector3.one, Color.white, collider: false);
        ghostRenderer = ghost.GetComponent<Renderer>();
        ghost.SetActive(false);
    }

    void OnDestroy()
    {
        if (ghost != null) Destroy(ghost);
        Line = "";
        MenuOpen = instanceActive = false;
    }

    List<Blueprint> TabItems => BuildCatalog.In(BuildCatalog.Categories[tab]);

    void SetState(State s)
    {
        state = s;
        MenuOpen = s == State.Menu;
        instanceActive = s != State.Off;
        player.toolsSuppressed = s != State.Off;
        if (s != State.Placing) ShowGhost(false);
        if (s == State.Menu) Line = "";
    }

    // ------------------------------------------------------------ input

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        var grid = TerrainGrid.Instance;
        if (grid == null || FollowCamera.IsCinematic || GameMenu.IsOpen)
        {
            ShowGhost(false);
            if (GameMenu.IsOpen && state == State.Menu) SetState(State.Off);
            return;
        }

        bool toggle = Pressed(kb?.bKey) || (pad != null && pad.dpad.up.wasPressedThisFrame);
        bool back = Pressed(kb?.escapeKey) || (pad != null && pad.buttonEast.wasPressedThisFrame);

        if (state == State.Off)
        {
            if (toggle) OpenMenu();
            return;
        }
        if (toggle || back)
        {
            if (back) escFrame = Time.frameCount;
            SetState(State.Off);
            return;
        }

        if (state == State.Menu) MenuInput(kb, pad);
        else PlacingInput(kb, pad, grid);
    }

    void OpenMenu()
    {
        SetState(State.Menu);
        // Open where you left off: the tab and tile of what you placed last
        if (current != null)
        {
            tab = Mathf.Max(0, System.Array.IndexOf(BuildCatalog.Categories, current.category));
            index = Mathf.Max(0, TabItems.IndexOf(current));
        }
        index = Mathf.Clamp(index, 0, Mathf.Max(0, TabItems.Count - 1));
    }

    void MenuInput(Keyboard kb, Gamepad pad)
    {
        int tabs = BuildCatalog.Categories.Length;
        if (Pressed(kb?.qKey) || (pad != null && pad.leftShoulder.wasPressedThisFrame)) SetTab((tab - 1 + tabs) % tabs);
        if (Pressed(kb?.eKey) || (pad != null && pad.rightShoulder.wasPressedThisFrame)) SetTab((tab + 1) % tabs);

        Vector2Int move = Vector2Int.zero;
        if (Pressed(kb?.aKey) || Pressed(kb?.leftArrowKey) || (pad != null && pad.dpad.left.wasPressedThisFrame)) move.x = -1;
        if (Pressed(kb?.dKey) || Pressed(kb?.rightArrowKey) || (pad != null && pad.dpad.right.wasPressedThisFrame)) move.x = 1;
        if (Pressed(kb?.wKey) || Pressed(kb?.upArrowKey)) move.y = -1;
        if (Pressed(kb?.sKey) || Pressed(kb?.downArrowKey) || (pad != null && pad.dpad.down.wasPressedThisFrame)) move.y = 1;
        if (pad != null && move == Vector2Int.zero)
        {
            var stick = pad.leftStick.ReadValue();
            navCooldown -= Time.unscaledDeltaTime;
            if (stick.magnitude > 0.6f && navCooldown <= 0f)
            {
                navCooldown = 0.22f;
                if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) move.x = stick.x > 0 ? 1 : -1;
                else move.y = stick.y > 0 ? -1 : 1;
            }
            else if (stick.magnitude < 0.3f) navCooldown = 0f;
        }
        if (move != Vector2Int.zero) Move(move);

        bool pick = Pressed(kb?.fKey) || Pressed(kb?.enterKey) || Pressed(kb?.spaceKey) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        if (pick) Pick(index);
    }

    void SetTab(int t)
    {
        tab = t;
        index = 0;
        if (BuildCatalog.Categories[tab] == BuildCatalog.Future) NoticeFuture();
    }

    void Move(Vector2Int m)
    {
        int n = TabItems.Count;
        if (n == 0) return;
        int next = index + m.x + m.y * Cols;
        if (m.x != 0 && (next < 0 || next >= n || next / Cols != index / Cols))
        {
            // Off the end of a row: step to the neighbouring tab
            int tabs = BuildCatalog.Categories.Length;
            SetTab((tab + m.x + tabs) % tabs);
            return;
        }
        index = Mathf.Clamp(next, 0, n - 1);
    }

    void Pick(int i)
    {
        var items = TabItems;
        if (i < 0 || i >= items.Count) return;
        index = i;
        var bp = items[i];
        if (bp.IsFuture) { NoticeFuture(); WonderHud.Toast($"Nobody you know can do this job. It needs a {bp.lockedFor} Glimmer.", 2.5f); return; }
        if (!bp.IsUnlocked) { WonderHud.Toast($"Not yet: {bp.unlockHint}", 2.5f); return; }
        if (bp.craftsInto != null) { CraftOne(bp); return; }
        StartPlacing(bp);
    }

    /// <summary>Crafted things go straight into your pack; the menu stays open to make more.</summary>
    static void CraftOne(Blueprint bp)
    {
        var inv = Inventory.Instance;
        if (inv == null) return;
        if (!bp.Affordable) { WonderHud.Toast($"Needs {CostText(bp)}.", 2f); return; }
        foreach (var (res, n) in bp.cost) inv.TrySpend(res, n);
        inv.Add(bp.craftsInto, 1);
        Fx.Chime(0.07f, 0.3f, 523.25f, 783.99f);
        WonderHud.Toast($"Made a {bp.name}. You have {inv.Count(bp.craftsInto)}.", 2f);
    }

    void StartPlacing(Blueprint bp)
    {
        current = bp;
        recent.Remove(bp);
        recent.Insert(0, bp);
        if (recent.Count > MaxRecent) recent.RemoveAt(recent.Count - 1);
        SetState(State.Placing);
    }

    static void NoticeFuture()
    {
        if (SawLockedJob) return;
        SawLockedJob = true;
        Codex.Unlock("unknown-jobs");
    }

    void PlacingInput(Keyboard kb, Gamepad pad, TerrainGrid grid)
    {
        if (Pressed(kb?.tabKey) || Pressed(kb?.rKey) || (pad != null && pad.dpad.right.wasPressedThisFrame)) { OpenMenu(); return; }
        if (kb != null)
        {
            var digits = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key };
            for (int i = 0; i < digits.Length && i < recent.Count; i++)
                if (digits[i].wasPressedThisFrame && recent[i].IsUnlocked) { StartPlacing(recent[i]); break; }
        }

        var bp = current;
        var cell = player.TargetCell(grid);
        var mouse = Mouse.current;

        // A new floor can start one step up (mouse wheel / Page Up / Page Down)
        if (bp.foundation)
        {
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (wheel > 0.1f || Pressed(kb?.pageUpKey)) Raise = 1;
            if (wheel < -0.1f || Pressed(kb?.pageDownKey)) Raise = 0;
        }

        bool ok = CanPlace(grid, cell, bp, out string problem);

        Vector3 top;
        if (bp.foundation)
        {
            top = grid.CellTop(cell);
            top.y = Foundation.FloorFor(grid, cell, Raise) * TerrainGrid.LevelHeight + Foundation.Thickness - bp.ghostScale.y;
        }
        else top = Foundation.Surface(grid, cell);
        ghost.transform.localScale = bp.ghostScale;
        ghost.transform.position = top + Vector3.up * (bp.ghostScale.y * 0.5f + 0.02f + Mathf.Sin(Time.time * 4f) * 0.03f);
        ghostRenderer.material.color = ok ? Color.Lerp(bp.ghostColor, Color.white, 0.35f) : new Color(0.85f, 0.3f, 0.3f);
        ShowGhost(true);

        string recentText = recent.Count > 1 ? "   1–" + recent.Count + " recent" : "";
        string floorText = bp.foundation ? $"   floor height {Foundation.FloorFor(grid, cell, Raise)}" + (Foundation.At(cell) == null && Raise > 0 ? " (raised)" : "") + " · wheel / PgUp raise" : "";
        string paintText = bp.paint ? " (hold to sweep)" : "";
        Line = $"Placing <b>{bp.name}</b> ({CostText(bp)})" + (ok ? $"   [F] place{paintText}" : $"   <color=#FF9A8A>{problem}</color>") + floorText + $"   [Tab] menu{recentText} · [X] take down · [B] done";

        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && player.AimingWithMouse;
        bool pressed = Pressed(kb?.fKey) || (pad != null && pad.buttonWest.wasPressedThisFrame) || click;
        // Sweeping: holding the button over new cells keeps placing (floors, walls); failures stay quiet
        bool held = bp.paint && ((kb != null && kb.fKey.isPressed) || (pad != null && pad.buttonWest.isPressed)
                                 || (mouse != null && mouse.leftButton.isPressed && player.AimingWithMouse));
        if (pressed) lastPainted = new Vector2Int(int.MinValue, int.MinValue);
        bool sweep = !pressed && held && cell != lastPainted;
        if (!pressed && !sweep) return;
        if (!ok)
        {
            if (pressed) WonderHud.Toast(problem, 2f);
            if (sweep) lastPainted = cell;
            return;
        }
        lastPainted = cell;
        foreach (var (res, count) in bp.cost) Inventory.Instance?.TrySpend(res, count);
        var built = bp.build(grid, cell);
        StartCoroutine(Fx.PopIn(built.transform, sweep ? 0.15f : 0.35f));
        player.StepOutOf(built);
        Fx.Burst(top + Vector3.up * 0.5f, bp.ghostColor, sweep ? 8 : 30);
        if (sweep) Fx.Chime(0.04f, 0.15f, 523.25f);
        else
        {
            Fx.Chime(0.08f, 0.4f, 392f, 523.25f, 659.25f);
            WonderHud.Toast($"Built a {bp.name}.", 2f);
        }
    }

    static bool Pressed(UnityEngine.InputSystem.Controls.KeyControl key) => key != null && key.wasPressedThisFrame;

    void ShowGhost(bool on)
    {
        if (ghost != null && ghost.activeSelf != on) ghost.SetActive(on);
        if (!on && state != State.Placing) Line = "";
    }

    // ------------------------------------------------------------ the menu

    void OnGUI()
    {
        if (state != State.Menu || GameMenu.IsOpen) return;
        GUI.depth = 5;
        var size = UiKit.Begin();
        float W = size.x, H = size.y;

        const float tileW = 168f, tileH = 66f, gap = 8f, detailW = 300f;
        float gridW = Cols * tileW + (Cols - 1) * gap;
        float panelW = gridW + detailW + 48f, panelH = 380f;
        var panel = new Rect(W / 2f - panelW / 2f, H - panelH - 120f, panelW, panelH);
        UiKit.Panel(panel, 0.78f);
        UiKit.Outline(panel, new Color(1f, 0.83f, 0.45f, 0.35f));

        var e = Event.current;
        bool mouseMoved = (e.mousePosition - lastMouse).sqrMagnitude > 1f;
        if (e.type == EventType.Repaint) lastMouse = e.mousePosition;

        // Tabs
        float x = panel.x + 16f, y = panel.y + 12f;
        GUI.Label(new Rect(x, y, 80, 28), UiKit.Tint("Build", UiKit.Gold), UiKit.Text(20, bold: true));
        float tx = x + 80f;
        for (int t = 0; t < BuildCatalog.Categories.Length; t++)
        {
            string cat = BuildCatalog.Categories[t];
            var tr = new Rect(tx, y, 118f, 28f);
            bool on = t == tab;
            UiKit.Fill(tr, on ? new Color(1f, 0.83f, 0.45f, 0.25f) : new Color(1f, 1f, 1f, 0.06f));
            if (on) UiKit.Outline(tr, new Color(1f, 0.83f, 0.45f, 0.7f));
            int count = BuildCatalog.In(cat).Count;
            GUI.Label(tr, $"{cat} <color=#999999>{count}</color>", UiKit.Text(14, bold: on, anchor: TextAnchor.MiddleCenter));
            if (e.type == EventType.MouseDown && tr.Contains(e.mousePosition)) { SetTab(t); e.Use(); }
            tx += 124f;
        }
        GUI.Label(new Rect(panel.xMax - 160f, y + 4, 144, 22), "<color=#999999>Q / E  ·  LB / RB</color>", UiKit.Text(12, anchor: TextAnchor.MiddleRight));

        // Tiles
        var items = TabItems;
        float gx = panel.x + 16f, gy = panel.y + 54f;
        for (int i = 0; i < items.Count; i++)
        {
            var bp = items[i];
            var r = new Rect(gx + (i % Cols) * (tileW + gap), gy + (i / Cols) * (tileH + gap), tileW, tileH);
            if (r.Contains(e.mousePosition))
            {
                if (mouseMoved && e.type == EventType.Repaint && index != i) { index = i; if (bp.IsFuture) NoticeFuture(); }
                if (e.type == EventType.MouseDown) { e.Use(); Pick(i); return; }
            }
            DrawTile(r, bp, i == index);
        }
        if (items.Count == 0) GUI.Label(new Rect(gx, gy, gridW, 30), "<color=#999999>Nothing here yet.</color>", UiKit.Text(15));

        // Details
        if (index >= 0 && index < items.Count)
            DrawDetails(new Rect(panel.x + gridW + 32f, gy, detailW, panelH - 66f), items[index]);

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, panelW, 22),
            "<color=#BBBBBB>WASD / D-pad move · [F] / Enter / A pick · click to pick · [B] / Esc close</color>",
            UiKit.Text(13, anchor: TextAnchor.MiddleCenter));
    }

    static void DrawTile(Rect r, Blueprint bp, bool selected)
    {
        bool unlocked = bp.IsUnlocked;
        bool afford = bp.Affordable;
        UiKit.Fill(r, selected ? new Color(1f, 0.83f, 0.45f, 0.18f) : new Color(1f, 1f, 1f, 0.05f));
        UiKit.Outline(r, selected ? UiKit.Gold : new Color(1f, 1f, 1f, 0.18f), selected ? 2f : 1f);

        // Swatch: the thing's color (gray when you can't build it yet)
        var sw = new Rect(r.x + 8, r.y + 10, 14, 14);
        UiKit.Fill(sw, unlocked ? bp.ghostColor : new Color(0.4f, 0.4f, 0.45f));

        string title = unlocked ? $"<b>{bp.name}</b>" : $"<color=#888888><b>{bp.name}</b></color>";
        GUI.Label(new Rect(r.x + 28, r.y + 6, r.width - 34, 22), title, UiKit.Text(15));

        string sub;
        if (bp.IsFuture) sub = $"<color=#FFD27A>needs a {bp.lockedFor} Glimmer</color>";
        else if (!unlocked) sub = "<color=#FFD27A>not yet</color>";
        else sub = afford ? $"<color=#CCCCCC>{CostText(bp)}</color>" : $"<color=#FF9A8A>{CostText(bp)}</color>";
        GUI.Label(new Rect(r.x + 8, r.y + 34, r.width - 14, 24), sub, UiKit.Text(13));
    }

    static void DrawDetails(Rect d, Blueprint bp)
    {
        float y = d.y;
        GUI.Label(new Rect(d.x, y, d.width, 26), UiKit.Tint(bp.name, UiKit.Gold), UiKit.Text(19, bold: true)); y += 28;
        var whatStyle = UiKit.Text(14, wrap: true);
        float h = whatStyle.CalcHeight(new GUIContent(bp.what), d.width);
        GUI.Label(new Rect(d.x, y, d.width, h), bp.what, whatStyle); y += h + 10;

        if (bp.worker != null)
        {
            string who = bp.worker == "any" ? "any Glimmer (hauling)" : $"a {bp.worker} Glimmer";
            GUI.Label(new Rect(d.x, y, d.width, 20), $"<color=#BBBBBB>Worked by</color> {who}", UiKit.Text(14)); y += 22;
        }
        else if (!bp.IsFuture && bp.category != BuildCatalog.House && bp.category != BuildCatalog.Craft && bp.category != BuildCatalog.Home)
        {
            GUI.Label(new Rect(d.x, y, d.width, 20), "<color=#BBBBBB>Runs on its own</color>", UiKit.Text(14)); y += 22;
        }

        if (bp.cost.Length > 0)
        {
            GUI.Label(new Rect(d.x, y, d.width, 20), "<color=#BBBBBB>Cost</color>", UiKit.Text(14)); y += 20;
            var inv = Inventory.Instance;
            foreach (var (res, n) in bp.cost)
            {
                int have = inv != null ? inv.Count(res) : n;
                var info = ResourceInfo.Get(res);
                UiKit.Fill(new Rect(d.x + 4, y + 5, 10, 10), info.color);
                string c = have >= n ? "#DDDDDD" : "#FF9A8A";
                GUI.Label(new Rect(d.x + 20, y, d.width - 20, 20), $"<color={c}>{n} {info.name}</color>  <color=#888888>(have {have})</color>", UiKit.Text(14));
                y += 20;
            }
            y += 6;
        }

        string status;
        if (bp.IsFuture) status = $"<color=#FFD27A>Nobody you know can do this job. Somewhere out there is a {bp.lockedFor} Glimmer who could.</color>";
        else if (!bp.IsUnlocked) status = $"<color=#FFD27A>Not yet: {bp.unlockHint}</color>";
        else if (!bp.Affordable) status = "<color=#FF9A8A>You can't afford it yet (you can still pick it to look at the spot).</color>";
        else if (bp.craftsInto != null) status = $"<color=#9FE09F>[F] to make one (you have {(Inventory.Instance != null ? Inventory.Instance.Count(bp.craftsInto) : 0)}).</color>";
        else status = "<color=#9FE09F>Ready to build. [F] to pick it.</color>";
        GUI.Label(new Rect(d.x, y, d.width, 60), status, UiKit.Text(14, wrap: true));
    }

    // ------------------------------------------------------------ placement rules

    static bool CanPlace(TerrainGrid grid, Vector2Int cell, Blueprint bp, out string problem)
    {
        problem = null;
        if (bp.lockedFor != null) { problem = $"Needs a {bp.lockedFor} Glimmer."; return false; }
        if (!bp.IsUnlocked) { problem = $"Not yet: {bp.unlockHint}"; return false; }
        if (!bp.footprint)
        {
            if (!grid.Exists(cell)) { problem = "No ground there."; return false; }
            if (!grid.Claimed(cell)) { problem = "Outside your domain."; return false; }
            if (grid.HasWater(cell)) { problem = "Can't build in water."; return false; }
            if (HomePiece.At(cell) != null) { problem = "Something's already built there."; return false; }
            // Building on top of a foundation is fine; a foundation itself needs the cell clear
            if (grid.IsBlocked(cell, out string blocked, ignoreFoundations: !bp.foundation)) { problem = blocked; return false; }
        }
        if (bp.rule != null && (problem = bp.rule(grid, cell)) != null) return false;
        foreach (var (res, count) in bp.cost)
        {
            int have = Inventory.Instance != null ? Inventory.Instance.Count(res) : 0;
            if (have < count) { problem = $"Needs {count} {ResourceInfo.Get(res).name} (you have {have})."; return false; }
        }
        return true;
    }

    static string CostText(Blueprint bp)
    {
        if (bp.cost.Length == 0) return "free";
        var parts = new List<string>();
        foreach (var (res, count) in bp.cost) parts.Add($"{count} {ResourceInfo.Get(res).name}");
        return string.Join(", ", parts);
    }

}
