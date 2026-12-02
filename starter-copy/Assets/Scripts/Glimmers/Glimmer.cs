using UnityEngine;

/// <summary>
/// Core Glimmer. One ability expressed in three contexts: Field, Hearth, Battle.
/// </summary>
public class Glimmer : MonoBehaviour
{
    public string glimmerName = "Ember";
    public Element element = Element.Fire;

    [Header("Three Faces")]
    public FieldAbility fieldAbility;
    public HearthAbility hearthAbility;
    public BattleAbility battleAbility;

    [Header("State")]
    public float bond = 0f;
    public Instinct currentInstinct;

    public void UseField(Vector3 target) => fieldAbility?.Execute(this, target);
    public void UseHearth() => hearthAbility?.Execute(this);
    public void UseBattle() => battleAbility?.Execute(this);
}

public enum Element { Fire, Water, Earth, Wind, Lightning, Ice, Life, Light, Crystal, Sound, Time, Shadow }

[System.Serializable]
public abstract class FieldAbility
{
    public abstract void Execute(Glimmer owner, Vector3 target);
}

[System.Serializable]
public abstract class HearthAbility
{
    public abstract void Execute(Glimmer owner);
}

[System.Serializable]
public abstract class BattleAbility
{
    public abstract void Execute(Glimmer owner);
}

public enum Instinct { None, Guardian, Opportunist }
