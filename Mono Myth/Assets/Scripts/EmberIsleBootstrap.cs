using UnityEngine;

/// <summary>
/// Builds a gray-box Ember Isle at runtime. Runs automatically when you press
/// Play in ANY scene (even an empty one). If you also drop it on a GameObject,
/// it won't double-build.
///
/// Layout (camera looks toward +Z):
///   Ember Isle (origin) — hearth, brambles, altar
///   → land bridge (unfolds on Manifest) →
///   Verdant meadow (+Z) — Rill's spark, crop plot, dry spring
///   → water bridge (Rill raises it) →
///   Islet — a Wonder bloom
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

    static readonly Color Grass = new Color(0.45f, 0.6f, 0.35f);
    static readonly Color MeadowGrass = new Color(0.6f, 0.85f, 0.45f);
    static readonly Color Water = new Color(0.3f, 0.6f, 0.95f);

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

        // --- Camera ---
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
        cam.farClipPlane = 300f;

        // ================= Ember Isle =================
        // All walkable tops sit at y = 0.4
        Shapes.Make(PrimitiveType.Cylinder, "Island", Vector3.zero, new Vector3(20f, 0.4f, 20f), Grass);

        Shapes.Make(PrimitiveType.Cylinder, "Hearth", new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.3f, 1.5f), new Color(0.5f, 0.3f, 0.2f))
            .AddComponent<Hearth>();

        for (int i = 0; i < 5; i++)
        {
            var pos = new Vector3(-5f + i * 1.5f, 0.75f, -5f + (i % 2) * 0.8f);
            Shapes.Make(PrimitiveType.Sphere, "Bramble", pos, Vector3.one * 0.8f, new Color(0.25f, 0.35f, 0.15f))
                .AddComponent<Burnable>();
        }

        var altar = Shapes.Make(PrimitiveType.Cube, "ManifestationAltar", new Vector3(4f, 0.9f, 6f), new Vector3(1.2f, 1f, 1.2f), new Color(0.75f, 0.7f, 0.9f))
            .AddComponent<ManifestationAltar>();
        altar.wonderCost = 10;

        // ================= Verdant meadow (revealed by Manifestation) =================
        // Every direct child of this root pops in, nearest-to-altar first.
        var region = new GameObject("Region_VerdantMeadow");
        Transform R(GameObject go) { go.transform.SetParent(region.transform, true); return go.transform; }

        R(Shapes.Make(PrimitiveType.Cube, "LandBridge", new Vector3(0f, 0.2f, 13.5f), new Vector3(3f, 0.4f, 8f), MeadowGrass));
        R(Shapes.Make(PrimitiveType.Cylinder, "Meadow", new Vector3(0f, 0f, 24f), new Vector3(14f, 0.4f, 14f), MeadowGrass));

        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var flower = Shapes.Make(PrimitiveType.Sphere, "Flower", new Vector3(Mathf.Cos(a) * 5f, 0.55f, 24f + Mathf.Sin(a) * 5f),
                Vector3.one * 0.3f, Color.HSVToRGB(i / 6f, 0.4f, 1f), collider: false);
            R(flower);
        }

        // Rill's spark — the "distant spark" from the playbook
        var spark = Shapes.Make(PrimitiveType.Sphere, "RillSpark", new Vector3(2.5f, 1.3f, 25f), Vector3.one * 0.35f, Water);
        var sparkLight = spark.AddComponent<Light>();
        sparkLight.color = Water;
        sparkLight.range = 5f;
        sparkLight.intensity = 2f;
        spark.AddComponent<GlimmerSpark>().glimmerName = "Rill";
        R(spark);

        R(Shapes.Make(PrimitiveType.Cube, "CropPlot", new Vector3(-3f, 0.45f, 22f), new Vector3(2f, 0.1f, 2f), Color.white))
            .gameObject.AddComponent<CropPlot>();

        // Dry spring at the far edge; the islet beyond needs a water bridge
        var spring = Shapes.Make(PrimitiveType.Cylinder, "DrySpring", new Vector3(0f, 0.6f, 30f), new Vector3(1.2f, 0.2f, 1.2f), new Color(0.55f, 0.55f, 0.6f))
            .AddComponent<WaterSpring>();
        R(spring.gameObject);

        R(Shapes.Make(PrimitiveType.Cylinder, "Islet", new Vector3(0f, 0f, 37f), new Vector3(7f, 0.4f, 7f), MeadowGrass));
        var bloom = Shapes.Make(PrimitiveType.Sphere, "WonderBloom", new Vector3(0f, 0.9f, 37.5f), Vector3.one * 0.6f, new Color(1f, 0.7f, 0.95f));
        bloom.AddComponent<WonderBloom>();
        R(bloom);

        region.SetActive(false);
        altar.regionToReveal = region;

        // Water bridge is NOT part of the region — Rill raises it
        var waterBridge = Shapes.Make(PrimitiveType.Cube, "WaterBridge", new Vector3(0f, 0.2f, 32.25f), new Vector3(2.5f, 0.4f, 3.5f), Water);
        waterBridge.SetActive(false);
        spring.bridge = waterBridge;

        // ================= Player + Ember =================
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 1.5f, -3f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);

        var body = Shapes.Make(PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f), new Color(0.9f, 0.8f, 0.6f), collider: false);
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var nose = Shapes.Make(PrimitiveType.Cube, "Facing", Vector3.zero, new Vector3(0.2f, 0.2f, 0.3f), Color.black, collider: false);
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0f, 1.4f, 0.4f);

        var controller = player.AddComponent<SimpleIslandController>();
        controller.cameraTransform = cam.transform;
        controller.AddCompanion(GlimmerLibrary.Create("Ember", player.transform.position + new Vector3(0.8f, 1.2f, 0f)), makeActive: true);

        // --- Camera rig ---
        if (!cam.TryGetComponent(out FollowCamera follow))
            follow = cam.gameObject.AddComponent<FollowCamera>();
        follow.target = player.transform;
        follow.SnapToTarget();

        Debug.Log("Ember Isle ready. WASD/left stick to move, E/South to interact, Q/shoulders to switch Glimmer.");
    }
}
