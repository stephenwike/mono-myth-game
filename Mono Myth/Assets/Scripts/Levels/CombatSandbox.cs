using UnityEngine;

/// <summary>
/// Combat prototype arena: you + Ember + Rill vs. waves of Doubts on open terrain.
/// Success test (docs/COMBAT.md): with the same team, raising Wisdom visibly changes
/// how the fight plays out. Use the sliders (top right), restart the wave (N), compare stats.
/// </summary>
public class CombatSandbox : LevelBootstrap
{
    [Range(1, 10)] public int startSpeed = 5;
    [Range(1, 10)] public int startWisdom = 5;
    public int wispsPerWave = 3;
    public bool includeWeight = true;

    const int G = 4;
    TerrainGrid grid;

    public override bool AllowSaving => false; // never save mid-battle

    protected override void Build()
    {
        var systems = GameSetup.CreateSystems();
        var director = systems.AddComponent<CombatDirector>();
        systems.AddComponent<CombatHud>();
        systems.AddComponent<SandboxDebug>(); // F5 reset, [ ] levels, M materials
        GameSetup.EnsureLight();
        var cam = GameSetup.EnsureCamera();

        grid = TerrainGrid.Create(new Vector2(-20f, -20f), 40, 40, GameSetup.Grass, GameSetup.Dirt, GameSetup.Water);
        grid.PaintRect(-15f, 15f, -15f, 15f, G, 0);
        grid.ClaimRect(-15f, 15f, -15f, 15f, 0);

        // Player
        var player = GameSetup.CreatePlayer(grid, cam, 0f, -8f);
        var you = player.gameObject.AddComponent<Combatant>();
        you.Init("You", Team.Party, 100f, aimHeight: 1f, barHeight: 2.2f);
        you.reviveSeconds = 3f;
        player.gameObject.AddComponent<PlayerFighter>();

        // Party
        AddFighter(GameSetup.AddGlimmer(player, "Ember", makeActive: true), you, power: 9f);
        AddFighter(GameSetup.AddGlimmer(player, "Rill", makeActive: false), you, power: 6f);

        director.spawnWave = SpawnWave;
        director.Begin(3f);

        WonderHud.Toast("Combat prototype. Space attack · C combo · N restart wave · Tab hides the stat panel", 6f);
    }

    void AddFighter(Glimmer g, Combatant player, float power)
    {
        var c = g.gameObject.AddComponent<Combatant>();
        c.Init(g.glimmerName, Team.Party, 60f, aimHeight: 0f, barHeight: 0.6f);
        var f = g.gameObject.AddComponent<GlimmerFighter>();
        f.player = player;
        f.power = power;
        f.speed = startSpeed;
        f.wisdom = startWisdom;
    }

    void SpawnWave(int wave)
    {
        float hpScale = 1f + 0.15f * (wave - 1);
        for (int i = 0; i < wispsPerWave; i++)
            SpawnDoubt(DoubtAI.Kind.Wisp, new Vector3(-5f + i * 5f / Mathf.Max(1, wispsPerWave - 1) * 2f, 0f, 7f + (i % 2)), 40f * hpScale);
        if (includeWeight)
            SpawnDoubt(DoubtAI.Kind.Weight, new Vector3(0f, 0f, 11f), 150f * hpScale);
    }

    void SpawnDoubt(DoubtAI.Kind kind, Vector3 at, float hp)
    {
        bool heavy = kind == DoubtAI.Kind.Weight;
        float size = heavy ? 1.8f : 0.8f;
        var go = Shapes.Make(PrimitiveType.Sphere, heavy ? "The Weight" : "Wisp", at, Vector3.one * size,
            heavy ? new Color(0.18f, 0.12f, 0.25f) : new Color(0.3f, 0.22f, 0.42f), collider: false);
        at.y = grid.SurfaceY(at) + (heavy ? 0.95f : 0.5f);
        go.transform.position = at;

        var c = go.AddComponent<Combatant>();
        c.Init(heavy ? "The Weight" : "Wisp", Team.Doubt, hp, aimHeight: 0f, barHeight: heavy ? 1.4f : 0.8f);
        go.AddComponent<DoubtAI>().kind = kind;
        Fx.Burst(at, new Color(0.4f, 0.3f, 0.55f), 30);
    }
}
