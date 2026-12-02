using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Sandbox-only debug keys:
///   [ / ]  active Glimmer level down / up
///   F2     +20 Soil, +10 Stone
///   B      respawn brambles
///   F5     reset the sandbox (reload scene)
/// </summary>
public class SandboxDebug : MonoBehaviour
{
    public static SandboxDebug Instance { get; private set; }
    public GlimmerSandbox sandbox;

    /// <summary>Extra keys a scene adds (shown after the standard ones).</summary>
    public string extraHelp = "";

    public string Help => "Sandbox: [ / ] level · F2 materials" + (sandbox != null ? " · B brambles" : "") + " · F5 reset" + extraHelp;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || GameMenu.IsOpen) return;
        var player = FindAnyObjectByType<SimpleIslandController>();
        var g = player != null ? player.Active : null;

        if (g != null && (kb.rightBracketKey.wasPressedThisFrame || kb.leftBracketKey.wasPressedThisFrame))
        {
            int delta = kb.rightBracketKey.wasPressedThisFrame ? 1 : -1;
            g.SetLevel(g.level + delta);
            WonderHud.Toast($"{g.glimmerName} set to Lv{g.level} (max {g.MaxLevel}).", 2f);
        }

        if (kb.f2Key.wasPressedThisFrame && Inventory.Instance != null)
        {
            Inventory.Instance.Add(Res.Soil, 20);
            Inventory.Instance.Add(Res.Stone, 10);
            WonderHud.Toast("+20 Soil, +10 Stone", 1.5f);
        }

        if (kb.bKey.wasPressedThisFrame && sandbox != null)
        {
            sandbox.RespawnBrambles();
            WonderHud.Toast("Brambles respawned", 1.5f);
        }

        if (kb.f5Key.wasPressedThisFrame)
        {
            var scene = SceneManager.GetActiveScene();
            LevelBootstrap.AllowRebuild();
#if UNITY_EDITOR
            // In the editor, reload by path, so it works even if the scene isn't in Build Settings
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
