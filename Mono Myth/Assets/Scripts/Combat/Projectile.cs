using UnityEngine;

/// <summary>A homing elemental bolt (Ember's fire, Rill's water).</summary>
public class Projectile : MonoBehaviour
{
    Combatant target, source;
    float damage, comboMultiplier, dieAt;
    Element? element;
    Color color;
    const float Speed = 14f;

    public static void Fire(Vector3 from, Combatant target, Combatant source, float damage, Element? element, Color color, float comboMultiplier = 1f)
    {
        float size = comboMultiplier > 1f ? 0.4f : 0.22f;
        var go = Shapes.Make(PrimitiveType.Sphere, "Bolt", from, Vector3.one * size, color, collider: false);
        var light = go.AddComponent<Light>();
        light.color = color;
        light.range = 2.5f;
        var p = go.AddComponent<Projectile>();
        p.target = target;
        p.source = source;
        p.damage = damage;
        p.element = element;
        p.color = color;
        p.comboMultiplier = comboMultiplier;
        p.dieAt = Time.time + 4f;
    }

    void Update()
    {
        if (target == null || target.IsDown || Time.time > dieAt) { Destroy(gameObject); return; }

        Vector3 aim = target.AimPoint;
        transform.position = Vector3.MoveTowards(transform.position, aim, Speed * Time.deltaTime);
        if ((transform.position - aim).sqrMagnitude < 0.16f)
        {
            target.Damage(damage, source, element, comboMultiplier);
            Fx.Burst(aim, color, 10);
            Destroy(gameObject);
        }
    }
}
