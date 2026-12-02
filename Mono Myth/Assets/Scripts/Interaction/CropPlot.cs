using UnityEngine;

/// <summary>
/// A plot a water Glimmer irrigates. It then grows on its own; harvest for Wonder.
/// Dry → (Rill irrigates) → Growing → Ripe → (harvest) → Dry.
/// </summary>
public class CropPlot : Interactable, ISaveState
{
    public float growSeconds = 6f;
    public int harvestWonder = 4;

    enum State { Dry, Growing, Ripe }
    State state;
    float growStart;
    Transform crop;
    Renderer soil, cropRenderer;

    static readonly Color DrySoil = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color WetSoil = new Color(0.25f, 0.17f, 0.1f);
    static readonly Color Sprout = new Color(0.3f, 0.75f, 0.3f);
    static readonly Color RipeColor = new Color(1f, 0.8f, 0.25f);

    void Awake()
    {
        soil = GetComponent<Renderer>();
        crop = Shapes.Make(PrimitiveType.Sphere, "Crop", transform.position, Vector3.zero, Sprout, collider: false).transform;
        crop.SetParent(transform, true);
        cropRenderer = crop.GetComponent<Renderer>();
        crop.gameObject.SetActive(false);
        if (soil != null) soil.material.color = DrySoil;
    }

    public string CaptureState() => ((int)state).ToString();

    public void RestoreState(string s)
    {
        if (!int.TryParse(s, out int v) || v == 0) return;
        Irrigate();
        if (v == 2) growStart = Time.time - growSeconds; // ripens on the next frame
    }

    public void Irrigate()
    {
        if (state != State.Dry) return;
        state = State.Growing;
        growStart = Time.time;
        if (soil != null) soil.material.color = WetSoil;
        crop.gameObject.SetActive(true);
        cropRenderer.material.color = Sprout;
    }

    void Update()
    {
        if (state != State.Growing) return;
        float t = Mathf.Clamp01((Time.time - growStart) / growSeconds);
        float size = Mathf.Lerp(0.1f, 0.7f, t);
        crop.localScale = new Vector3(size / transform.lossyScale.x, size / transform.lossyScale.y, size / transform.lossyScale.z);
        crop.position = transform.position + Vector3.up * size * 0.5f;
        if (t >= 1f)
        {
            state = State.Ripe;
            cropRenderer.material.color = RipeColor;
            Fx.Burst(crop.position, RipeColor, 15);
        }
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        switch (state)
        {
            case State.Ripe: canUse = true; return $"[E] Harvest (+{harvestWonder} Wonder)";
            case State.Growing: canUse = false; return "Growing…";
            default: return NeedsElement(active, Element.Water, "Irrigate plot", out canUse);
        }
    }

    public override void Interact(Glimmer active)
    {
        if (state == State.Ripe)
        {
            Fx.Burst(crop.position, RipeColor, 30);
            WonderSystem.Instance?.AddWonder(harvestWonder, "harvest");
            crop.gameObject.SetActive(false);
            if (soil != null) soil.material.color = DrySoil;
            state = State.Dry;
        }
        else if (state == State.Dry)
        {
            active.UseHearth(this);
        }
    }
}
