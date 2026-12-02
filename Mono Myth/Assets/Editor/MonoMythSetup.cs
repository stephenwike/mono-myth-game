using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Mono Myth → Create / Open Ember Isle Scene.
/// Creates Assets/Scenes/EmberIsle.unity (an empty scene with the bootstrap),
/// opens it, and makes it the only scene in Build Settings.
/// </summary>
public static class MonoMythSetup
{
    const string ScenePath = "Assets/Scenes/EmberIsle.unity";

    [MenuItem("Mono Myth/Create or Open Ember Isle Scene")]
    static void CreateOrOpenScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        else
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("EmberIsleBootstrap").AddComponent<EmberIsleBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Created {ScenePath}. Press Play.");
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
