using UnityEngine;

/// <summary>
/// Three-quarter follow camera. Can detach for a short cinematic showcase
/// (used by Manifestation); player control is locked while IsCinematic is true.
/// </summary>
public class FollowCamera : MonoBehaviour
{
    public static bool IsCinematic { get; private set; }

    public Transform target;
    public Vector3 offset = new Vector3(0f, 10f, -9f);
    public float smoothTime = 0.25f;
    [Tooltip("How far up/back the camera pulls during a showcase, as a multiple of offset.")]
    public float showcasePullBack = 2.4f;

    Vector3 velocity;
    Vector3 showcasePoint;
    float showcaseUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => IsCinematic = false;

    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = target.position + offset;
        transform.LookAt(target.position + Vector3.up);
    }

    public void Showcase(Vector3 point, float seconds)
    {
        showcasePoint = point;
        showcaseUntil = Time.time + seconds;
        IsCinematic = true;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 focus = target.position + Vector3.up;
        Vector3 desired = target.position + offset;
        float smooth = smoothTime;

        if (IsCinematic)
        {
            if (Time.time < showcaseUntil)
            {
                // Slow pull back and up, framing both the player and what's unfolding
                focus = Vector3.Lerp(focus, showcasePoint, 0.6f);
                desired = focus + offset * showcasePullBack;
                smooth = 1.2f;
            }
            else IsCinematic = false;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smooth);
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(focus - transform.position), 1f - Mathf.Exp(-(IsCinematic ? 2.5f : 8f) * Time.deltaTime));
    }

    void OnDestroy() => IsCinematic = false;
}
