using UnityEngine;

/// <summary>
/// Core Glimmer. One ability expressed in three contexts: Field, Hearth, Battle.
/// </summary>
public class Glimmer : MonoBehaviour
{
    public string glimmerName = "Ember";
    public Element element = Element.Fire;
    public Color color = Color.white;

    [Header("Three Faces")]
    [SerializeReference] public FieldAbility fieldAbility;
    [SerializeReference] public HearthAbility hearthAbility;
    [SerializeReference] public BattleAbility battleAbility;

    [Header("State")]
    public float bond = 0f;
    public Instinct currentInstinct;

    /// <summary>Field face: act on something in the world (burn it, bridge it...).</summary>
    public void UseField(Component target) => fieldAbility?.Execute(this, target);
    /// <summary>Hearth face: work a station (fuel a hearth, irrigate a plot...).</summary>
    public void UseHearth(Component station) => hearthAbility?.Execute(this, station);
    /// <summary>Battle face.</summary>
    public void UseBattle() => battleAbility?.Execute(this);
}

public enum Element { Fire, Water, Earth, Wind, Lightning, Ice, Life, Light, Crystal, Sound, Time, Shadow }

[System.Serializable]
public abstract class FieldAbility
{
    public abstract void Execute(Glimmer owner, Component target);
}

[System.Serializable]
public abstract class HearthAbility
{
    public abstract void Execute(Glimmer owner, Component station);
}

[System.Serializable]
public abstract class BattleAbility
{
    public abstract void Execute(Glimmer owner);
}

public enum Instinct { None, Guardian, Opportunist }
