using UnityEngine;

/// <summary>
/// Builds a minimal, playable Ember Isle at runtime.
/// Runs automatically when you press Play in ANY scene (even an empty one) —
/// no setup needed. If you also drop it on a GameObject, it won't double-build.
/// </summary>
public class EmberIsleBootstrap : MonoBehaviour
{
    static bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => built = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBuild()
    {
        if (FindAnyObjectByType<EmberIsleBootstrap>() == null)
            new GameObject("EmberIsleBootstrap").AddComponent<EmberIsleBootstrap>();
    }

    void Awake()
    {
        if (built) { Destroy(gameObject); return; }
        built = true;
        Build();
    }

    void Build()
    {
        // --- Systems ---
        var systems = new GameObject("Systems");
        systems.AddComponent<WonderSystem>();
        systems.AddComponent<WonderHud>();

        // --- Light (only if the scene has none) ---
        if (FindAnyObjectByType<Light>() == null)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        // --- Camera first, so everything else can reference it ---
        Camera cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.enabled = true;
        cam.targetDisplay = 0;
        cam.fieldOfView = 50f;

        // --- Island ---
        var island = Prim(PrimitiveType.Cylinder, "Island", Vector3.zero, new Vector3(20f, 0.4f, 20f), new Color(0.45f, 0.6f, 0.35f));

        // --- Hearth (Ember tends it for a trickle of Wonder) ---
        var hearth = Prim(PrimitiveType.Cylinder, "Hearth", new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f));
        hearth.AddComponent<Hearth>();

        // --- Brambles (Ember burns these for Wonder) ---
        for (int i = 0; i < 5; i++)
        {
            var pos = new Vector3(-4f + i * 1.5f, 0.75f, -4f + (i % 2) * 0.8f);
            var b = Prim(PrimitiveType.Sphere, "Bramble", pos, Vector3.one * 0.8f, new Color(0.25f, 0.35f, 0.15f));
            b.AddComponent<Burnable>();
        }

        // --- Manifestation altar + hidden meadow it reveals ---
        var altarGo = Prim(PrimitiveType.Cube, "ManifestationAltar", new Vector3(5f, 0.9f, -5f), new Vector3(1.2f, 1f, 1.2f), new Color(0.75f, 0.7f, 0.9f));
        var altar = altarGo.AddComponent<ManifestationAltar>();
        altar.wonderCost = 10;

        var meadow = Prim(PrimitiveType.Cylinder, "NewMeadow", new Vector3(14f, 0.2f, -14f), new Vector3(12f, 0.3f, 12f), new Color(0.6f, 0.85f, 0.45f));
        meadow.SetActive(false);
        altar.regionToReveal = meadow;

        // --- Player ---
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 1.5f, 5f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        var body = Prim(PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f), new Color(0.9f, 0.8f, 0.6f));
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var nose = Prim(PrimitiveType.Cube, "Facing", Vector3.zero, new Vector3(0.2f, 0.2f, 0.3f), Color.black);
        Destroy(nose.GetComponent<Collider>());
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0f, 1.4f, 0.4f);

        var controller = player.AddComponent<SimpleIslandController>();
        controller.cameraTransform = cam.transform;

        // --- Ember: the first Glimmer, follows the player ---
        var emberGo = Prim(PrimitiveType.Sphere, "Ember", player.transform.position + new Vector3(0.8f, 1.2f, 0f), Vector3.one * 0.4f, new Color(1f, 0.5f, 0.1f));
        Destroy(emberGo.GetComponent<Collider>());
        var glimmer = emberGo.AddComponent<Glimmer>();
        glimmer.glimmerName = "Ember";
        glimmer.element = Element.Fire;
        glimmer.fieldAbility = new EmberBurnField();
        glimmer.hearthAbility = new EmberSmeltHearth();
        glimmer.battleAbility = new EmberBurnBattle();
        emberGo.AddComponent<GlimmerFollow>().target = player.transform;
        var emberLight = emberGo.AddComponent<Light>();
        emberLight.color = new Color(1f, 0.6f, 0.2f);
        emberLight.range = 4f;
        controller.companion = glimmer;

        // --- Camera rig ---
        if (!cam.TryGetComponent(out FollowCamera follow))
            follow = cam.gameObject.AddComponent<FollowCamera>();
        follow.target = player.transform;
        follow.SnapToTarget();

        Debug.Log("Ember Isle ready. WASD/left stick to move, E/South button to interact.");
    }

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;

        // Unity's Cylinder primitive ships with a CapsuleCollider. On a flat, wide cylinder
        // (like the island) the capsule degenerates into a huge sphere, so swap in a
        // MeshCollider that matches the visible shape.
        if (type == PrimitiveType.Cylinder)
        {
            DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>().convex = true; // a cylinder is already convex
        }
        return go;
    }
}

/// <summary>Marker: Ember's field ability can burn this.</summary>
public class Burnable : MonoBehaviour { }

/// <summary>Marker: where a Glimmer's hearth ability is used. Has a cooldown so it can't be spammed.</summary>
public class Hearth : MonoBehaviour
{
    public float cooldown = 5f;
    float readyAt;
    public bool Ready => Time.time >= readyAt;
    public void Consume() => readyAt = Time.time + cooldown;
}
