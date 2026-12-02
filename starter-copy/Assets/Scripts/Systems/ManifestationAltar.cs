using UnityEngine;

/// <summary>
/// Triggers a Manifestation when enough Wonder + components are present.
/// Placeholder for the "world unfolds" moment.
/// </summary>
public class ManifestationAltar : MonoBehaviour
{
    public int wonderCost = 15;
    public GameObject regionToReveal;
    public Transform cameraTarget;

    public void AttemptManifest()
    {
        if (WonderSystem.Instance == null) return;
        if (!WonderSystem.Instance.TrySpend(wonderCost)) 
        {
            Debug.Log("Not enough Wonder");
            return;
        }

        if (regionToReveal != null)
            regionToReveal.SetActive(true);

        // Simple camera pull-back placeholder
        if (cameraTarget != null && Camera.main != null)
            StartCoroutine(PullBackCamera());

        Debug.Log("Manifestation complete");
    }

    System.Collections.IEnumerator PullBackCamera()
    {
        var cam = Camera.main.transform;
        Vector3 start = cam.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 0.4f;
            cam.position = Vector3.Lerp(start, cameraTarget.position, t);
            cam.LookAt(transform.position);
            yield return null;
        }
    }
}
