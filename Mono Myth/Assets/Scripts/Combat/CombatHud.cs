using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Combat overlay (IMGUI, placeholder): health bars + intents over heads, floating numbers,
/// the combo meter, wave stats, and a debug panel to change each Glimmer's Speed and Wisdom live.
/// </summary>
public class CombatHud : MonoBehaviour
{
    struct Pop { public Vector3 pos; public string text; public Color color; public float born; public bool big; }
    static readonly List<Pop> pops = new List<Pop>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => pops.Clear();

    public static void Popup(Vector3 world, string text, Color color, bool big = false)
    {
        pops.Add(new Pop { pos = world + Random.insideUnitSphere * 0.2f, text = text, color = color, born = Time.time, big = big });
    }

    public float uiScale = 1.25f;
    GUIStyle label, small, bigText, panel;
    bool showPanel = true;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || GameMenu.IsOpen) return;
        if (kb.nKey.wasPressedThisFrame) CombatDirector.Instance?.StartWaveNow();
        if (kb.tabKey.wasPressedThisFrame) showPanel = !showPanel;
    }

    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, richText = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            bigText = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            panel = new GUIStyle(GUI.skin.label) { fontSize = 17, richText = true };
            foreach (var st in new[] { label, small, panel }) st.normal.textColor = Color.white;
        }

        float scale = Mathf.Max(0.5f, Screen.height / 720f * uiScale);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float W = Screen.width / scale, H = Screen.height / scale;
        var cam = Camera.main;
        if (cam == null) return;

        // ---- Over-head bars and intents ----
        foreach (var c in Combatant.All)
        {
            if (!ToGui(cam, c.transform.position + Vector3.up * c.barHeight, scale, out Vector2 p)) continue;
            float w = c.team == Team.Doubt && c.maxHp > 100f ? 80f : 56f;
            Rect back = new Rect(p.x - w / 2f, p.y, w, 7f);
            Fill(back, new Color(0f, 0f, 0f, 0.6f));
            Color hpColor = c.team == Team.Party ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.75f, 0.55f, 1f);
            if (c.IsDown) hpColor = Color.gray;
            Fill(new Rect(back.x + 1, back.y + 1, (w - 2) * c.Hp01, 5f), hpColor);

            string status = (c.IsWet ? "<color=#66B3FF>Wet</color> " : "") + (c.IsBurning ? "<color=#FF8833>Burning</color> " : "") + (c.IsBlind ? "<color=#DDDDDD>Blind</color>" : "");
            if (status.Length > 0) GUI.Label(new Rect(p.x - 80, p.y + 7, 160, 18), status, label);

            if (c.TryGetComponent(out GlimmerFighter f) && !string.IsNullOrEmpty(f.Intent))
                GUI.Label(new Rect(p.x - 140, p.y - 22, 280, 20), $"<b>{c.displayName}:</b> {f.Intent}", label);
        }

        // ---- Floating numbers ----
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var pop = pops[i];
            float age = Time.time - pop.born;
            float life = pop.big ? 1.8f : 1f;
            if (age > life) { pops.RemoveAt(i); continue; }
            if (!ToGui(cam, pop.pos + Vector3.up * age * 0.8f, scale, out Vector2 p)) continue;
            var style = pop.big ? bigText : label;
            var old = style.normal.textColor;
            style.normal.textColor = new Color(pop.color.r, pop.color.g, pop.color.b, 1f - age / life);
            GUI.Label(new Rect(p.x - 200, p.y - 15, 400, 30), pop.text, style);
            style.normal.textColor = old;
        }

        var dir = CombatDirector.Instance;
        if (dir == null) return;

        // ---- Combo meter (bottom center) ----
        float mw = 320f;
        Rect meter = new Rect(Mathf.Max(W / 2f - mw / 2f, 500f), H - 150f, mw, 14f); // clear of the companion card (bottom left)
        Fill(meter, new Color(0f, 0f, 0f, 0.6f));
        bool full = dir.Meter >= CombatDirector.MeterMax;
        Fill(new Rect(meter.x + 2, meter.y + 2, (mw - 4) * dir.Meter / CombatDirector.MeterMax, 10f),
            full ? Color.Lerp(new Color(1f, 0.9f, 0.4f), Color.white, Mathf.PingPong(Time.time * 3f, 1f)) : new Color(0.9f, 0.75f, 0.3f));
        GUI.Label(new Rect(meter.x, meter.y - 22, mw, 20),
            full ? "<b>COMBO READY: [C] Steam Burst</b>" : "Combo meter", label);
        float songIn = dir.SongReadyIn;
        GUI.Label(new Rect(meter.x, meter.y + 16, mw, 20),
            songIn <= 0f ? "<b><color=#FFE08A>[G] Sing: ready</color></b>" : $"[G] Sing in {songIn:0}s", label);

        // ---- Wave stats + controls (top right) ----
        var s = dir.stats;
        float px = W - 360f;
        Fill(new Rect(px - 10, 10, 360, showPanel ? 330 : 150), new Color(0f, 0f, 0f, 0.4f));
        string now = dir.WaveActive ? $"{Time.time - s.start:0.0}s" : "between waves";
        string last = s.lastClearSeconds >= 0
            ? $"Last wave: <b>{s.lastClearSeconds:0.0}s</b> · dmg {s.lastDamageTaken:0} · steam {s.lastSteamBursts} · songs {s.lastSongs} · interrupts {s.lastInterrupts}"
            : "Last clear: n/a";
        GUI.Label(new Rect(px, 14, 350, 22), $"<b>Wave {s.wave}</b>  ({now})", panel);
        GUI.Label(new Rect(px, 36, 350, 22), $"Dmg taken {s.damageTaken:0} · Released {s.released} · Steam {s.steamBursts} · Songs {s.songs}", small);
        GUI.Label(new Rect(px, 56, 350, 40), last, small);
        GUI.Label(new Rect(px, 96, 350, 44), "<i>Purple bar = Doubt: empty it to Release. Gold numbers = Wonder.\nSpace attack · C combo · G sing · N wave · Tab panel</i>", small);

        if (!showPanel) return;

        // ---- Stat sliders ----
        float y = 146f;
        var fighters = FindObjectsByType<GlimmerFighter>();
        System.Array.Sort(fighters, (a, b) => string.CompareOrdinal(a.name, b.name)); // stable order
        foreach (var f in fighters)
        {
            var g = f.GetComponent<Glimmer>();
            GUI.Label(new Rect(px, y, 350, 22), $"<b><color=#{ColorUtility.ToHtmlStringRGB(g.color)}>{g.glimmerName}</color></b>", panel);
            y += 22f;
            f.speed = StatSlider(px, y, "Speed", f.speed); y += 24f;
            f.wisdom = StatSlider(px, y, "Wisdom", f.wisdom); y += 30f;
        }
        if (GUI.Button(new Rect(px, y, 110, 26), "All stats 1")) SetAll(1);
        if (GUI.Button(new Rect(px + 120, y, 110, 26), "All stats 10")) SetAll(10);
        if (GUI.Button(new Rect(px + 240, y, 100, 26), "Restart wave")) dir.StartWaveNow();
    }

    int StatSlider(float x, float y, string name, int value)
    {
        GUI.Label(new Rect(x, y - 2, 70, 22), name, small);
        float v = GUI.HorizontalSlider(new Rect(x + 72, y + 4, 220, 16), value, 1f, 10f);
        GUI.Label(new Rect(x + 300, y - 2, 40, 22), Mathf.RoundToInt(v).ToString(), small);
        return Mathf.RoundToInt(v);
    }

    static void SetAll(int v)
    {
        foreach (var f in FindObjectsByType<GlimmerFighter>()) { f.speed = v; f.wisdom = v; }
    }

    static bool ToGui(Camera cam, Vector3 world, float scale, out Vector2 gui)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        gui = new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
        return sp.z > 0f;
    }

    static void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
