using UnityEngine;

/// <summary>
/// The little light a released Doubt leaves behind. Touch it (you or a Glimmer) for a
/// small heal and a bit of Wonder: kindness pays back. Fades after a while.
/// </summary>
public class ReleaseMote : MonoBehaviour
{
    public float heal = 6f;
    float endAt, baseY;

    public static void Spawn(Vector3 at)
    {
        var go = Shapes.Make(PrimitiveType.Sphere, "ReleaseMote", at, Vector3.one * 0.25f, new Color(1f, 0.95f, 0.75f), collider: false);
        var l = go.AddComponent<Light>();
        l.color = new Color(1f, 0.9f, 0.6f);
        l.range = 3f;
        l.intensity = 2f;
        var m = go.AddComponent<ReleaseMote>();
        m.endAt = Time.time + 12f;
        m.baseY = at.y;
    }

    void Update()
    {
        if (Time.time > endAt) { Destroy(gameObject); return; }
        var p = transform.position;
        p.y = baseY + Mathf.Sin(Time.time * 2.5f) * 0.15f;
        transform.position = p;

        foreach (var c in Combatant.Living(Team.Party))
        {
            if (Combatant.FlatDistance(c.transform.position, transform.position) > 1.1f) continue;
            c.Heal(heal);
            WonderSystem.Instance?.AddWonder(1, "a released Doubt's light");
            Fx.Burst(transform.position, new Color(1f, 0.95f, 0.75f), 20);
            Destroy(gameObject);
            return;
        }
    }
}
