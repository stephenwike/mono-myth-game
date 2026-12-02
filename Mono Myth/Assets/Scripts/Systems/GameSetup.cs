using UnityEngine;

/// <summary>
/// Shared scaffolding every level needs: systems, light, camera, the player.
/// Levels (the slice, the sandboxes) call these, then build their own terrain and objects.
/// </summary>
public static class GameSetup
{
    public static readonly Color Grass = new Color(0.5f, 0.68f, 0.38f);
    public static readonly Color Dirt = new Color(0.48f, 0.36f, 0.26f);
    public static readonly Color Water = new Color(0.3f, 0.6f, 0.95f);

    public static GameObject CreateSystems()
    {
        var systems = new GameObject("Systems");
        systems.AddComponent<WonderSystem>();
        systems.AddComponent<Inventory>();
        systems.AddComponent<WonderHud>();
        systems.AddComponent<QuestLog>();
        systems.AddComponent<NavHud>();
        systems.AddComponent<GameMenu>();
        systems.AddComponent<SaveSystem>();
        Codex.Unlock("wonder");
        Codex.Unlock("place.hush");
        return systems;
    }

    public static void EnsureLight()
    {
        if (Object.FindAnyObjectByType<Light>() != null) return;
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.2f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    public static Camera EnsureCamera()
    {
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
        return cam;
    }

    /// <summary>Player body + controller standing on the terrain at (x, z), with a follow camera.</summary>
    public static SimpleIslandController CreatePlayer(TerrainGrid grid, Camera cam, float x, float z)
    {
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(x, grid.SurfaceY(new Vector3(x, 0f, z)) + 0.05f, z);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.6f; // one terrain level (0.5 m) is a step; two is a wall
        cc.slopeLimit = 50f;

        var body = Shapes.Make(PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.8f, 0.9f, 0.8f), new Color(0.9f, 0.8f, 0.6f), collider: false);
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var nose = Shapes.Make(PrimitiveType.Cube, "Facing", Vector3.zero, new Vector3(0.2f, 0.2f, 0.3f), Color.black, collider: false);
        nose.transform.SetParent(player.transform, false);
        nose.transform.localPosition = new Vector3(0f, 1.4f, 0.4f);

        var controller = player.AddComponent<SimpleIslandController>();
        controller.cameraTransform = cam.transform;

        if (!cam.TryGetComponent(out FollowCamera follow))
            follow = cam.gameObject.AddComponent<FollowCamera>();
        follow.target = player.transform;
        follow.SnapToTarget();
        return controller;
    }

    public static Glimmer AddGlimmer(SimpleIslandController player, string name, bool makeActive)
    {
        var g = GlimmerLibrary.Create(name, player.transform.position + new Vector3(0.8f, 1.2f, 0f));
        player.AddCompanion(g, makeActive);
        return g;
    }

    /// <summary>Put an object on the terrain at (x, z), `lift` meters above the ground.</summary>
    public static GameObject Place(TerrainGrid grid, GameObject go, float x, float z, float lift)
    {
        var p = new Vector3(x, 0f, z);
        p.y = grid.SurfaceY(p) + lift;
        go.transform.position = p;
        return go;
    }

    public static void AddGlow(GameObject go, Color color)
    {
        var l = go.AddComponent<Light>();
        l.color = color;
        l.range = 5f;
        l.intensity = 2f;
    }
}
