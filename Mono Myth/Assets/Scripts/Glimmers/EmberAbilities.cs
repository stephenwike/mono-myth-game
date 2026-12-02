using UnityEngine;

/// <summary>
/// Ember field ability: burns Burnable things in a radius around the target.
/// </summary>
[System.Serializable]
public class EmberBurnField : FieldAbility
{
    public float radius = 1.5f;

    public override void Execute(Glimmer owner, Component target)
    {
        Vector3 center = target.transform.position;
        int burned = 0;
        foreach (var hit in Physics.OverlapSphere(center, radius))
        {
            if (hit.TryGetComponent(out Burnable b))
            {
                Fx.Burst(b.transform.position, owner.color, 30);
                b.gameObject.SetActive(false);
                burned++;
            }
        }
        if (burned > 0)
            WonderSystem.Instance?.AddWonder(3 * burned, "burned brambles");
    }
}

/// <summary>
/// Ember hearth ability: fuels the hearth for a small trickle of Wonder.
/// </summary>
[System.Serializable]
public class EmberSmeltHearth : HearthAbility
{
    public override void Execute(Glimmer owner, Component station)
    {
        if (station is not Hearth) return;
        Fx.Burst(station.transform.position + Vector3.up * 0.5f, owner.color, 20);
        WonderSystem.Instance?.AddWonder(2, $"{owner.glimmerName} tended the hearth");
    }
}

/// <summary>
/// Ember battle ability stub.
/// </summary>
[System.Serializable]
public class EmberBurnBattle : BattleAbility
{
    public override void Execute(Glimmer owner)
    {
        Debug.Log($"{owner.glimmerName} uses Burn in battle");
        // Later: apply DoT, etc.
    }
}
