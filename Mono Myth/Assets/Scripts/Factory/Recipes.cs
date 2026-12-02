using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a workshop makes: inputs → outputs, how long one batch takes, and which kind of
/// Glimmer can do the work. Adding a station is adding a recipe here (plus a blueprint in
/// BuildCatalog). Recipes that need an element none of your Glimmers have yet are the
/// "jobs nobody can do": they show up locked in build mode (docs/FACTORY_AND_FARMING.md, Job board).
/// </summary>
public class Recipe
{
    public string id;           // stable: saves refer to it
    public string station;      // the workshop's name
    public string verb;         // what the worker is doing ("Smelting")
    public Element element;
    public (string res, int count)[] inputs = new (string, int)[0];
    public (string res, int count)[] outputs;
    public float seconds = 8f;
    public Color color = Color.gray;
    public Vector3 size = new Vector3(0.9f, 1f, 0.9f);
    public string handHint;     // shown when it's loaded and waiting for a hand

    public string Describe()
    {
        var ins = new List<string>();
        foreach (var (res, n) in inputs) ins.Add($"{n} {ResourceInfo.Get(res).name}");
        var outs = new List<string>();
        foreach (var (res, n) in outputs) outs.Add($"{n} {ResourceInfo.Get(res).name}");
        return (ins.Count > 0 ? string.Join(" + ", ins) : "nothing") + " → " + string.Join(" + ", outs);
    }
}

public static class Recipes
{
    public const string Smelter = "smelter", Kitchen = "kitchen", Quarry = "quarry";

    public static readonly List<Recipe> All = new List<Recipe>
    {
        new Recipe
        {
            id = Smelter, station = "Smelter", verb = "Smelting", element = Element.Fire,
            inputs = new[] { (Res.Stone, 1) }, outputs = new[] { (Res.Warmstone, 1) }, seconds = 8f,
            color = new Color(0.38f, 0.34f, 0.32f), handHint = "Fire it with Ember",
        },
        new Recipe
        {
            id = Kitchen, station = "Kitchen", verb = "Cooking", element = Element.Fire,
            inputs = new[] { (Res.Sunroot, 2) }, outputs = new[] { (Res.Meal, 1) }, seconds = 6f,
            color = new Color(0.62f, 0.42f, 0.3f), size = new Vector3(0.9f, 0.7f, 0.9f), handHint = "Cook with Ember",
        },
        new Recipe
        {
            id = Quarry, station = "Quarry", verb = "Quarrying", element = Element.Earth,
            outputs = new[] { (Res.Stone, 1) }, seconds = 10f,
            color = new Color(0.5f, 0.5f, 0.54f), size = new Vector3(0.9f, 0.5f, 0.9f), handHint = "Work it with Loam",
        },
    };

    public static Recipe Get(string id) => All.Find(r => r.id == id);
}
