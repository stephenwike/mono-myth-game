using UnityEngine;

/// <summary>
/// Doubt enemy behavior.
///   Wisp   — quick, fragile; short wind-up then a lunge at one target.
///   Weight — slow, heavy; long wind-up with a red ground circle, then slams everything inside.
/// Enough damage during a wind-up interrupts it, which is what high-Wisdom Glimmers aim for.
/// Blinded Doubts (Steam Burst) can't start attacks. Inside a Glimmer song nobody can attack
/// (wind-ups are soothed away), and Wisps refuse to enter it at all.
/// </summary>
[RequireComponent(typeof(Combatant))]
public class DoubtAI : MonoBehaviour
{
    public enum Kind { Wisp, Weight }
    public Kind kind;

    public bool IsWindingUp => state == State.WindUp;
    public bool IsHeavy => kind == Kind.Weight;
    public Combatant Target => target;
    public Vector3 SlamCenter { get; private set; }
    public float SlamRadius => 3f;

    enum State { Seek, WindUp, Recover }
    State state;
    float stateUntil, nextAttack, nextRetarget;
    Combatant self, target;
    GameObject telegraph;
    Vector3 baseScale;
    Vector3 wanderDir;

    float MoveSpeed => kind == Kind.Wisp ? 2.6f : 1.4f;
    float AttackRange => kind == Kind.Wisp ? 1.5f : 2.2f;
    float WindUpTime => kind == Kind.Wisp ? 0.6f : 1.4f;
    float StaggerThreshold => kind == Kind.Wisp ? 12f : 30f;
    float HoverY => kind == Kind.Wisp ? 0.5f : 0.95f;

    void Start()
    {
        Codex.Unlock("doubts");
        Codex.Unlock(kind == Kind.Wisp ? "doubt.wisp" : "doubt.weight");
    }

    void Awake()
    {
        self = GetComponent<Combatant>();
        baseScale = transform.localScale;
        nextAttack = Time.time + Random.Range(1f, 2.5f);
    }

    void OnDestroy() { if (telegraph != null) Destroy(telegraph); }

    void Update()
    {
        if (self.IsDown) { ClearTelegraph(); return; }
        var grid = TerrainGrid.Instance;

        if (Time.time >= nextRetarget)
        {
            nextRetarget = Time.time + 1f;
            target = Nearest();
        }

        switch (state)
        {
            case State.Seek:
                if (self.IsBlind)
                {
                    // Lost in the steam: drift aimlessly
                    if (Random.value < 0.02f) wanderDir = Random.insideUnitSphere;
                    Move(wanderDir, MoveSpeed * 0.4f);
                    break;
                }
                if (target == null) break;

                // Song: Wisps can't bear to look at it and back away; nobody attacks inside it
                bool soothed = SongField.Covers(transform.position);
                var song = kind == Kind.Wisp ? SongField.NearestThreatening(transform.position, 1f) : null;
                if (song != null)
                {
                    Move(transform.position - song.transform.position, MoveSpeed * 0.8f);
                    break;
                }

                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude > AttackRange * 0.9f) Move(to.normalized, MoveSpeed);
                if (!soothed && to.magnitude <= AttackRange && Time.time >= nextAttack) StartWindUp();
                break;

            case State.WindUp:
                // Visibly gathering itself
                float t = 1f - (stateUntil - Time.time) / WindUpTime;
                transform.localScale = baseScale * (1f + 0.25f * Mathf.Sin(t * Mathf.PI * 6f) * t);
                if (telegraph != null)
                    telegraph.GetComponent<Renderer>().material.color = Color.Lerp(new Color(0.6f, 0.1f, 0.1f), new Color(1f, 0.2f, 0.2f), Mathf.PingPong(Time.time * 6f, 1f));

                if (SongField.Covers(transform.position))
                {
                    CombatHud.Popup(transform.position + Vector3.up * (self.barHeight + 0.6f), "Soothed", new Color(1f, 0.9f, 0.6f));
                    EndWindUp(recover: 1f);
                }
                else if (self.staggerDamage >= StaggerThreshold)
                {
                    CombatHud.Popup(transform.position + Vector3.up * (self.barHeight + 0.6f), "Interrupted!", new Color(1f, 0.9f, 0.4f));
                    if (CombatDirector.Instance != null) CombatDirector.Instance.stats.interrupts++;
                    EndWindUp(recover: 1.5f);
                }
                else if (Time.time >= stateUntil)
                {
                    Strike();
                    EndWindUp(recover: kind == Kind.Wisp ? 0.6f : 1f);
                }
                break;

            case State.Recover:
                if (Time.time >= stateUntil) state = State.Seek;
                break;
        }

        // Stay on the ground; keep apart from other Doubts
        Vector3 p = transform.position;
        foreach (var other in Combatant.Living(Team.Doubt))
        {
            if (other == self) continue;
            Vector3 d = p - other.transform.position; d.y = 0f;
            if (d.sqrMagnitude < 1.4f && d.sqrMagnitude > 0.0001f) p += d.normalized * Time.deltaTime * 1.5f;
        }
        if (grid != null) p.y = grid.SurfaceY(p) + HoverY;
        transform.position = p;
    }

    void Move(Vector3 dir, float speed)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.position += dir.normalized * speed * Time.deltaTime;
    }

    Combatant Nearest()
    {
        Combatant best = null;
        float bestD = float.MaxValue;
        foreach (var c in Combatant.Living(Team.Party))
        {
            float d = Combatant.FlatDistance(c.transform.position, transform.position);
            if (d < bestD) { bestD = d; best = c; }
        }
        return best;
    }

    void StartWindUp()
    {
        state = State.WindUp;
        stateUntil = Time.time + WindUpTime;
        self.staggerDamage = 0f;
        if (kind == Kind.Weight)
        {
            SlamCenter = new Vector3(transform.position.x, 0f, transform.position.z);
            var grid = TerrainGrid.Instance;
            float y = grid != null ? grid.SurfaceY(transform.position) : 0f;
            telegraph = Shapes.Make(PrimitiveType.Cylinder, "SlamWarning", new Vector3(SlamCenter.x, y + 0.03f, SlamCenter.z),
                new Vector3(SlamRadius * 2f, 0.01f, SlamRadius * 2f), new Color(0.8f, 0.15f, 0.15f), collider: false);
        }
    }

    void Strike()
    {
        if (kind == Kind.Wisp)
        {
            if (target != null && !target.IsDown && Combatant.FlatDistance(target.transform.position, transform.position) <= AttackRange + 0.4f)
                target.Damage(8f, self);
            Fx.Burst(transform.position, new Color(0.35f, 0.2f, 0.5f), 12);
        }
        else
        {
            foreach (var c in Combatant.Living(Team.Party))
                if (Combatant.FlatDistance(c.transform.position, SlamCenter) <= SlamRadius)
                    c.Damage(30f, self);
            Fx.Burst(transform.position, new Color(0.25f, 0.15f, 0.35f), 60);
            Fx.Chime(0.05f, 0.5f, 98f, 82.4f);
        }
    }

    void EndWindUp(float recover)
    {
        transform.localScale = baseScale;
        ClearTelegraph();
        state = State.Recover;
        stateUntil = Time.time + recover;
        nextAttack = Time.time + recover + (kind == Kind.Wisp ? 1.2f : 4f);
    }

    void ClearTelegraph()
    {
        if (telegraph != null) Destroy(telegraph);
        telegraph = null;
        if (state == State.WindUp) transform.localScale = baseScale;
    }
}
