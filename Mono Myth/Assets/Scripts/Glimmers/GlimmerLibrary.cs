using UnityEngine;

/// <summary>
/// Builds known Glimmers (body, light, abilities). One place to add new friends.
/// </summary>
public static class GlimmerLibrary
{
    public static Glimmer Create(string name, Vector3 position)
    {
        switch (name)
        {
            case "Ember":
                return Build(name, Element.Fire, new Color(1f, 0.5f, 0.1f), position,
                    new EmberBurnField(), new EmberSmeltHearth(), new EmberBurnBattle());
            case "Rill":
                return Build(name, Element.Water, new Color(0.25f, 0.6f, 1f), position,
                    new RillWaterBridgeField(), new RillIrrigateHearth(), new RillTideBattle());
            default:
                Debug.LogError($"Unknown Glimmer '{name}'");
                return null;
        }
    }

    static Glimmer Build(string name, Element element, Color color, Vector3 pos,
        FieldAbility field, HearthAbility hearth, BattleAbility battle)
    {
        var go = Shapes.Make(PrimitiveType.Sphere, name, pos, Vector3.one * 0.4f, color, collider: false);

        var light = go.AddComponent<Light>();
        light.color = color;
        light.range = 4f;

        var g = go.AddComponent<Glimmer>();
        g.glimmerName = name;
        g.element = element;
        g.color = color;
        g.fieldAbility = field;
        g.hearthAbility = hearth;
        g.battleAbility = battle;
        go.AddComponent<GlimmerFollow>();
        return g;
    }
}
