using UnityEngine;

/// <summary>
/// Three-quarter follow camera. Can temporarily pull back to showcase a point
/// (used by Manifestation), then returns to the player.
/// </summary>
public class FollowCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 10f, -9f);
    public float smoothTime = 0.25f;

    Vector3 velocity;
    Vector3? showcasePoint;
    float showcaseUntil;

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
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 focus = target.position + Vector3.up;
        Vector3 desired = target.position + offset;

        if (showcasePoint.HasValue)
        {
            if (Time.time < showcaseUntil)
            {
                // Frame both the player and the revealed point, pulled further back
                focus = Vector3.Lerp(focus, showcasePoint.Value, 0.5f);
                desired = focus + offset * 2f;
            }
            else showcasePoint = null;
        }

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(focus - transform.position), 1f - Mathf.Exp(-8f * Time.deltaTime));
    }
}
