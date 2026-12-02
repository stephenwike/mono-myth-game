using UnityEngine;

/// <summary>
/// Spends Wonder to reveal a new region — the "world unfolds" moment.
/// </summary>
public class ManifestationAltar : MonoBehaviour
{
    public int wonderCost = 15;
    public GameObject regionToReveal;
    public float showcaseSeconds = 3f;

    bool manifested;

    public void AttemptManifest()
    {
        if (manifested || WonderSystem.Instance == null) return;
        if (!WonderSystem.Instance.TrySpend(wonderCost))
        {
            WonderHud.Toast($"Not enough Wonder ({WonderSystem.Instance.currentWonder}/{wonderCost})");
            return;
        }

        manifested = true;
        if (regionToReveal != null)
        {
            regionToReveal.SetActive(true);
            if (Camera.main != null && Camera.main.TryGetComponent(out FollowCamera cam))
                cam.Showcase(regionToReveal.transform.position, showcaseSeconds);
        }
        WonderHud.Toast("The world unfolds… a new meadow appears!");
    }
}
