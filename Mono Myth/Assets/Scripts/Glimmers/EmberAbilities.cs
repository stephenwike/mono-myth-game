using UnityEngine;

/// <summary>
/// Ember field ability: burns Burnable things in a radius around the target point.
/// </summary>
[System.Serializable]
public class EmberBurnField : FieldAbility
{
    public float radius = 1.5f;

    public override void Execute(Glimmer owner, Vector3 target)
    {
        int burned = 0;
        foreach (var hit in Physics.OverlapSphere(target, radius))
        {
            if (hit.TryGetComponent(out Burnable _))
            {
                hit.gameObject.SetActive(false);
                burned++;
            }
        }
        if (burned > 0)
            WonderSystem.Instance?.AddWonder(3 * burned, "burned brambles");
        Debug.Log($"{owner.glimmerName} burned {burned} bramble(s)");
    }
}

/// <summary>
/// Ember hearth ability: fuels the hearth for a small trickle of Wonder.
/// </summary>
[System.Serializable]
public class EmberSmeltHearth : HearthAbility
{
    public override void Execute(Glimmer owner)
    {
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
