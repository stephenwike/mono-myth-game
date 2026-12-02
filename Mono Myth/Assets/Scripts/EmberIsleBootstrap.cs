using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Drop this on an empty GameObject in an empty scene and press Play.
/// Builds a minimal Ember Isle for testing the loop.
/// </summary>
public class EmberIsleBootstrap : MonoBehaviour
{
    void Start()
    {
        // Systems
        var systems = new GameObject("Systems");
        systems.AddComponent<WonderSystem>();

        // Island
        var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        island.name = "Island";
        island.transform.localScale = new Vector3(16f, 0.4f, 16f);
        island.transform.position = Vector3.zero;

        // Hearth
        var hearth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hearth.name = "Hearth";
        hearth.transform.localScale = new Vector3(1.5f, 0.3f, 1.5f);
        hearth.transform.position = new Vector3(0, 0.5f, 0);

        // Ember
        var emberGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        emberGo.name = "Ember";
        emberGo.transform.localScale = Vector3.one * 0.4f;
        emberGo.transform.position = new Vector3(0.5f, 1.2f, 0.3f);
        var glimmer = emberGo.AddComponent<Glimmer>();
        glimmer.glimmerName = "Ember";
        glimmer.element = Element.Fire;
        glimmer.fieldAbility = new EmberBurnField();
        glimmer.hearthAbility = new EmberSmeltHearth();
        glimmer.battleAbility = new EmberBurnBattle();

        // Brambles (burnable)
        for (int i = 0; i < 5; i++)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bramble";
            b.tag = "Burnable";
            b.transform.localScale = Vector3.one * 0.6f;
            b.transform.position = new Vector3(-4f + i * 0.8f, 0.6f, -3f);
        }

        // Player
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, 1.5f, 6f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        var pi = player.AddComponent<PlayerInput>();
        pi.actions = Resources.Load<InputActionAsset>("InputSystem_Actions"); // or assign in inspector; fallback below
        if (pi.actions == null)
        {
            // Try to find the asset that was imported at project root
            var assets = Resources.FindObjectsOfTypeAll<InputActionAsset>();
            if (assets.Length > 0) pi.actions = assets[0];
        }
        pi.defaultActionMap = "Player";
        player.AddComponent<SimpleIslandController>();

        // Camera — guarantee a Main Camera that renders to Display 1
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.enabled = true;
        cam.targetDisplay = 0; // Display 1
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.transform.position = new Vector3(0, 12f, -10f);
        cam.transform.LookAt(Vector3.zero);
        cam.fieldOfView = 60f;

        // Manifestation altar + hidden meadow
        var altarGo = new GameObject("ManifestationAltar");
        altarGo.transform.position = new Vector3(-2f, 0.5f, -6f);
        var altar = altarGo.AddComponent<ManifestationAltar>();
        altar.wonderCost = 10;

        var meadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        meadow.name = "NewMeadow";
        meadow.transform.localScale = new Vector3(10f, 0.3f, 10f);
        meadow.transform.position = new Vector3(-8f, 0.2f, -12f);
        meadow.SetActive(false);
        altar.regionToReveal = meadow;

        var camTarget = new GameObject("CamTarget").transform;
        camTarget.position = new Vector3(-4f, 12f, -4f);
        altar.cameraTarget = camTarget;

        Debug.Log("Ember Isle bootstrapped. WASD to move, E to interact with Ember or Altar.");
    }
}
