using System.Collections;
using UnityEngine;

/// <summary>
/// Spends Wonder to reveal a new region: the "world unfolds" moment (PLAYBOOK §1, 13:30).
/// The region's terrain rises out of the Hush in a wave spreading from the altar, and the
/// region's objects pop up as the wave reaches them, each with a rising music-box note,
/// while the camera pulls back. Revealing a region also claims it for building.
/// </summary>
public class ManifestationAltar : Interactable, ISaveState
{
    public int wonderCost = 15;
    public int regionId = 1;
    [Tooltip("Objects that appear with the region (each direct child pops in)")]
    public GameObject regionObjects;
    public float unfoldSpeed = 9f; // meters per second the wave travels

    bool manifested;
    public bool Manifested => manifested;
    [Tooltip("Codex entry unlocked when the region has risen (optional).")]
    public string codexPlace = "place.meadow";

    void Start() => MapMarker.Add(gameObject, MarkerKind.Altar, "Manifestation altar");

    public string CaptureState() => manifested ? "manifested" : "";

    /// <summary>Loading a save: the land is already restored; just bring its objects back, no show.</summary>
    public void RestoreState(string state)
    {
        if (state != "manifested" || manifested) return;
        manifested = true;
        if (TryGetComponent(out MapMarker marker)) Destroy(marker);
        if (regionObjects != null) regionObjects.SetActive(true);
    }

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = !manifested;
        if (manifested) return null;
        int have = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        return have >= wonderCost
            ? $"[E] Manifest ({wonderCost} Wonder)"
            : $"[E] Manifest: needs {wonderCost} Wonder ({have}/{wonderCost})";
    }

    public override void Interact(Glimmer active)
    {
        if (manifested || WonderSystem.Instance == null) return;
        if (!WonderSystem.Instance.TrySpend(wonderCost))
        {
            WonderHud.Toast($"Not enough Wonder ({WonderSystem.Instance.currentWonder}/{wonderCost})");
            return;
        }
        manifested = true;
        if (TryGetComponent(out MapMarker marker)) Destroy(marker);
        Codex.Unlock("manifestation");
        Codex.Unlock("domain");
        StartCoroutine(Unfold());
    }

    IEnumerator Unfold()
    {
        Fx.Burst(transform.position + Vector3.up, new Color(0.85f, 0.75f, 1f), 60);

        var grid = TerrainGrid.Instance;
        float landSeconds = grid != null ? grid.Unfold(regionId, transform.position, unfoldSpeed) : 0f;

        // Objects: hide, then pop each in when the wave reaches it
        Transform[] pieces = new Transform[0];
        Vector3 center = transform.position;
        if (regionObjects != null)
        {
            var root = regionObjects.transform;
            pieces = new Transform[root.childCount];
            center = Vector3.zero;
            for (int i = 0; i < pieces.Length; i++) { pieces[i] = root.GetChild(i); center += pieces[i].position; }
            if (pieces.Length > 0) center /= pieces.Length;
            System.Array.Sort(pieces, (a, b) => Dist(a).CompareTo(Dist(b)));
            foreach (var p in pieces) p.gameObject.SetActive(false);
            regionObjects.SetActive(true);
        }

        if (Camera.main != null && Camera.main.TryGetComponent(out FollowCamera cam))
            cam.Showcase(center, landSeconds + 2f);

        // C major pentatonic, rising with distance
        float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f, 1174.66f, 1318.5f };
        for (int i = 0; i < pieces.Length; i++)
        {
            float delay = Dist(pieces[i]) / unfoldSpeed + 0.3f;
            StartCoroutine(Fx.PopIn(pieces[i], 0.6f, delay));
            StartCoroutine(After(delay, pieces[i], scale[i % scale.Length]));
        }

        yield return new WaitForSeconds(landSeconds + 0.5f);
        Fx.Chime(0.14f, 0.7f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f);
        WonderHud.Toast("The world unfolds… something sparks in the new meadow.", 4f);
        if (!string.IsNullOrEmpty(codexPlace)) Codex.Unlock(codexPlace);
        SaveSystem.Instance?.RequestAutosave();
    }

    float Dist(Transform t)
    {
        var a = t.position - transform.position;
        a.y = 0f;
        return a.magnitude;
    }

    static IEnumerator After(float delay, Transform piece, float note)
    {
        yield return new WaitForSeconds(delay);
        Fx.Burst(piece.position + Vector3.up * 0.3f, new Color(0.7f, 1f, 0.6f), 20);
        Fx.Chime(0.1f, 0.4f, note);
    }
}
