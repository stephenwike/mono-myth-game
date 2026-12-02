using UnityEngine;

/// <summary>
/// Makes a Glimmer hover beside its companion with a gentle bob.
/// The active Glimmer floats a little closer and larger.
/// </summary>
public class GlimmerFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0.8f, 1.6f, -0.3f);
    public bool isActive;
    public float followSharpness = 5f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2.5f;

    Vector3 baseScale;
    float phase;

    void Awake()
    {
        baseScale = transform.localScale;
        phase = Random.value * Mathf.PI * 2f;
    }

    void LateUpdate()
    {
        float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (isActive ? 1.3f : 1f), t);

        if (target == null)
        {
            // Unclaimed: just bob in place
            transform.position += Vector3.up * (Mathf.Cos(Time.time * bobSpeed + phase) * bobHeight * bobSpeed * Time.deltaTime);
            return;
        }

        Vector3 o = isActive ? new Vector3(offset.x * 0.7f, offset.y + 0.2f, 0.4f) : offset;
        // Tired Glimmers sink, shrink a little and bob lazily
        float tired = 0f;
        if (Tiredness.Enabled && TryGetComponent(out Glimmer g)) tired = Mathf.Clamp01((0.4f - g.energy) / 0.4f);
        o.y -= tired * 0.7f;
        transform.localScale *= 1f - tired * 0.2f * t;
        phase += Time.deltaTime * bobSpeed * -tired * 0.6f;
        Vector3 desired = target.TransformPoint(o) + Vector3.up * Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
        transform.position = Vector3.Lerp(transform.position, desired, t);
    }
}
