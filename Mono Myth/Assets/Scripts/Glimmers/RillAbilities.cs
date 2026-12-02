using UnityEngine;

/// <summary>
/// Rill field ability: raises water at a spring to form a bridge.
/// </summary>
[System.Serializable]
public class RillWaterBridgeField : FieldAbility
{
    public override void Execute(Glimmer owner, Component target)
    {
        if (target is WaterSpring spring)
            spring.RaiseBridge(owner);
    }
}

/// <summary>
/// Rill hearth ability: irrigates a crop plot so it grows on its own.
/// </summary>
[System.Serializable]
public class RillIrrigateHearth : HearthAbility
{
    public override void Execute(Glimmer owner, Component station)
    {
        if (station is CropPlot plot)
        {
            Fx.Burst(plot.transform.position + Vector3.up * 0.3f, owner.color, 25);
            plot.Irrigate();
        }
    }
}

/// <summary>
/// Rill battle ability stub: heal + timeline pushback (see PITCH §5).
/// </summary>
[System.Serializable]
public class RillTideBattle : BattleAbility
{
    public override void Execute(Glimmer owner)
    {
        Debug.Log($"{owner.glimmerName} heals and pushes enemies back on the timeline");
    }
}
