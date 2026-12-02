using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Mono Myth → Scenes → ...
/// Each item creates its scene under Assets/Scenes (if missing), opens it, and makes sure
/// it's in Build Settings (needed for the sandbox F5 reset). The slice stays scene 0.
/// </summary>
public static class MonoMythSetup
{
    const string Folder = "Assets/Scenes";

    [MenuItem("Mono Myth/Scenes/Ember Isle (slice)", priority = 0)]
    static void EmberIsle() => CreateOrOpen("EmberIsle", go => go.AddComponent<EmberIsleBootstrap>());

    [MenuItem("Mono Myth/Scenes/Sandbox - Ember", priority = 20)]
    static void SandboxEmber() => Sandbox("Ember");

    [MenuItem("Mono Myth/Scenes/Sandbox - Rill", priority = 21)]
    static void SandboxRill() => Sandbox("Rill");

    [MenuItem("Mono Myth/Scenes/Sandbox - Loam", priority = 22)]
    static void SandboxLoam() => Sandbox("Loam");

    [MenuItem("Mono Myth/Scenes/Sandbox - All Glimmers", priority = 40)]
    static void SandboxAll() => CreateOrOpen("Sandbox_All", go =>
        go.AddComponent<GlimmerSandbox>().glimmers = new[] { "Ember", "Rill", "Loam" });

    [MenuItem("Mono Myth/Scenes/Combat Prototype", priority = 60)]
    static void Combat() => CreateOrOpen("Combat_Prototype", go => go.AddComponent<CombatSandbox>());

    [MenuItem("Mono Myth/Scenes/Factory Sandbox", priority = 61)]
    static void Factory() => CreateOrOpen("Factory_Sandbox", go => go.AddComponent<FactorySandbox>());

    [MenuItem("Mono Myth/Scenes/Building Sandbox (free build)", priority = 62)]
    static void Building() => CreateOrOpen("Building_Sandbox", go => go.AddComponent<BuildSandbox>());

    static void Sandbox(string glimmer) => CreateOrOpen("Sandbox_" + glimmer, go =>
        go.AddComponent<GlimmerSandbox>().glimmers = new[] { glimmer });

    static void CreateOrOpen(string sceneName, Action<GameObject> configure)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = $"{Folder}/{sceneName}.unity";

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
        else
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            configure(new GameObject("LevelBootstrap"));
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"Created {path}. Press Play.");
        }

        AddToBuild(path);
    }

    static void AddToBuild(string path)
    {
        var scenes = EditorBuildSettings.scenes
            .Where(s => !string.IsNullOrEmpty(s.path) && System.IO.File.Exists(s.path))
            .ToList();
        if (scenes.All(s => s.path != path))
            scenes.Add(new EditorBuildSettingsScene(path, true));

        // Keep the slice first so a build boots into it
        const string slice = Folder + "/EmberIsle.unity";
        scenes = scenes.OrderBy(s => s.path == slice ? 0 : 1).ToList();
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
