using UnityEngine;

/// <summary>
/// Ember-specific field ability: burns brambles / targets in a radius.
/// </summary>
[System.Serializable]
public class EmberBurnField : FieldAbility
{
    public float radius = 2.5f;
    public LayerMask burnableMask;

    public override void Execute(Glimmer owner, Vector3 target)
    {
        Collider[] hits = Physics.OverlapSphere(target, radius, burnableMask);
        foreach (var hit in hits)
        {
            // Simple demo: disable or destroy burnable objects
            if (hit.CompareTag("Burnable"))
            {
                hit.gameObject.SetActive(false);
                WonderSystem.Instance?.AddWonder(3, "burned brambles");
            }
        }
        Debug.Log($"{owner.glimmerName} burned at {target}");
    }
}

/// <summary>
/// Ember hearth ability: fuels nearby smelters / adds heat.
/// </summary>
[System.Serializable]
public class EmberSmeltHearth : HearthAbility
{
    public override void Execute(Glimmer owner)
    {
        // Placeholder: just generate a little Wonder and log
        WonderSystem.Instance?.AddWonder(2, "Ember tending hearth");
        Debug.Log($"{owner.glimmerName} is fueling the hearth");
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
