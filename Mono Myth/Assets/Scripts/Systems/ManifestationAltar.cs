using System.Collections;
using UnityEngine;

/// <summary>
/// Spends Wonder to reveal a new region — the "world unfolds" moment (PLAYBOOK §1, 13:30).
/// The region's children pop up one after another like a pop-up book, nearest first,
/// while the camera pulls back and a music-box arpeggio plays.
/// </summary>
public class ManifestationAltar : Interactable
{
    public int wonderCost = 15;
    public GameObject regionToReveal;
    public float showcaseSeconds = 4.5f;

    bool manifested;

    public override string GetPrompt(Glimmer active, out bool canUse)
    {
        canUse = !manifested;
        if (manifested) return null;
        int have = WonderSystem.Instance != null ? WonderSystem.Instance.currentWonder : 0;
        return have >= wonderCost
            ? $"[E] Manifest ({wonderCost} Wonder)"
            : $"[E] Manifest — needs {wonderCost} Wonder ({have}/{wonderCost})";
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
        StartCoroutine(Unfold());
    }

    IEnumerator Unfold()
    {
        Fx.Burst(transform.position + Vector3.up, new Color(0.85f, 0.75f, 1f), 60);
        if (regionToReveal == null) yield break;

        // Find the region's center for the camera
        var region = regionToReveal.transform;
        Vector3 center = Vector3.zero;
        foreach (Transform c in region) center += c.position;
        if (region.childCount > 0) center /= region.childCount;

        if (Camera.main != null && Camera.main.TryGetComponent(out FollowCamera cam))
            cam.Showcase(center, showcaseSeconds);

        // Hide every piece, then reveal nearest-to-altar first
        var pieces = new Transform[region.childCount];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = region.GetChild(i);
        System.Array.Sort(pieces, (a, b) =>
            (a.position - transform.position).sqrMagnitude.CompareTo((b.position - transform.position).sqrMagnitude));
        foreach (var p in pieces) p.gameObject.SetActive(false);
        regionToReveal.SetActive(true);

        yield return new WaitForSeconds(0.6f); // let the camera start moving

        // C major pentatonic, rising — one note per piece
        float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f, 1174.66f, 1318.5f };
        float step = Mathf.Min(0.35f, (showcaseSeconds - 1.8f) / Mathf.Max(1, pieces.Length));
        for (int i = 0; i < pieces.Length; i++)
        {
            StartCoroutine(Fx.PopIn(pieces[i], 0.6f));
            Fx.Burst(pieces[i].position + Vector3.up * 0.3f, new Color(0.7f, 1f, 0.6f), 20);
            Fx.Chime(0.1f, 0.4f, scale[i % scale.Length]);
            yield return new WaitForSeconds(step);
        }

        yield return new WaitForSeconds(0.5f);
        Fx.Chime(0.14f, 0.7f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f);
        WonderHud.Toast("The world unfolds… something sparks in the new meadow.", 4f);
    }
}
