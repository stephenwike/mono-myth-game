using UnityEngine;

/// <summary>
/// Makes a Glimmer hover beside its companion with a gentle bob.
/// </summary>
public class GlimmerFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0.8f, 1.6f, -0.3f);
    public float followSharpness = 5f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2.5f;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = target.TransformPoint(offset) + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
    }
}
