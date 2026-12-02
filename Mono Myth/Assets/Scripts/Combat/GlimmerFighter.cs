using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A Glimmer fighting on its own beside the player. Stats change HOW it fights:
///
///   Speed (1–10)  → move speed, attack rate, heal rate
///   Wisdom (1–10) → reaction time (how often it re-thinks),
///                   target choice (interrupt the Weight, protect the player, set up Steam,
///                   finish weak foes; low Wisdom just picks the nearest),
///                   dodging telegraphed slams, heal timing (early and pre-emptive vs. late),
///                   and starting a Glimmer song on its own when Doubts crowd the player
///
/// The current decision is shown above its head (Intent) so the difference is visible.
/// Outside combat it hands control back to GlimmerFollow.
/// </summary>
[RequireComponent(typeof(Glimmer), typeof(Combatant))]
public class GlimmerFighter : MonoBehaviour
{
    [Range(1, 10)] public int speed = 5;
    [Range(1, 10)] public int wisdom = 5;
    public float power = 8f;
    public Combatant player;

    public string Intent { get; private set; } = "";

    Glimmer glimmer;
    Combatant self;
    GlimmerFollow follow;
    Combatant target, healTarget;
    Vector3 moveGoal;
    float nextDecision, nextAttack, nextHeal;
    float singUntil;
    Transform singAround;
    float singSlotAngle; // where around you this Glimmer stands to sing (set in Awake)
    readonly HashSet<DoubtAI> rolledDodge = new HashSet<DoubtAI>();
    readonly HashSet<DoubtAI> willDodge = new HashSet<DoubtAI>();

    float Spd01 => (speed - 1) / 9f;
    float Wis01 => (wisdom - 1) / 9f;
    public float MoveSpeed => Mathf.Lerp(2f, 8f, Spd01);
    public float AttackCooldown => Mathf.Lerp(2.2f, 0.6f, Spd01);
    public float HealCooldown => Mathf.Lerp(8f, 4f, Spd01);
    public float ReactionTime => Mathf.Lerp(1.0f, 0.12f, Wis01);
    public bool IsHealer => glimmer.element == Element.Water;
    public Combatant CurrentTarget => target;

    const float AttackRange = 6f;
    const float Hover = 1.3f;
    const float EngageRange = 18f;

    void Awake()
    {
        glimmer = GetComponent<Glimmer>();
        self = GetComponent<Combatant>();
        follow = GetComponent<GlimmerFollow>();
        singSlotAngle = Random.Range(0f, 360f);
    }

    void Update()
    {
        var grid = TerrainGrid.Instance;
        float ground = grid != null ? grid.SurfaceY(transform.position) : 0f;

        if (self.IsDown)
        {
            Intent = "Down…";
            if (follow != null) follow.enabled = false;
            var p = transform.position;
            p.y = Mathf.MoveTowards(p.y, ground + 0.25f, 3f * Time.deltaTime);
            transform.position = p;
            return;
        }

        if (!EnemiesNear())
        {
            if (follow != null) follow.enabled = true;
            Intent = "";
            target = healTarget = null;
            return;
        }
        if (follow != null) follow.enabled = false;

        if (Time.time < singUntil && singAround != null)
        {
            // Gather close and sing: no attacks while the song is forming
            Intent = "Singing";
            Vector3 slot = singAround.position + Quaternion.Euler(0f, singSlotAngle, 0f) * Vector3.forward * 1.3f;
            Vector3 sp = Vector3.MoveTowards(transform.position, new Vector3(slot.x, transform.position.y, slot.z), MoveSpeed * 1.5f * Time.deltaTime);
            sp.y = Mathf.Lerp(sp.y, ground + Hover + 0.4f + Mathf.Sin(Time.time * 8f) * 0.2f, 6f * Time.deltaTime);
            transform.position = sp;
            if (Random.value < 0.15f) Fx.Burst(transform.position, new Color(1f, 0.9f, 0.6f), 2);
            return;
        }

        if (Time.time >= nextDecision)
        {
            Decide();
            nextDecision = Time.time + ReactionTime;
        }

        // Move (hovering)
        Vector3 pos = transform.position;
        Vector3 goal = new Vector3(moveGoal.x, pos.y, moveGoal.z);
        pos = Vector3.MoveTowards(pos, goal, MoveSpeed * Time.deltaTime);
        pos.y = Mathf.Lerp(pos.y, ground + Hover + Mathf.Sin(Time.time * 3f) * 0.1f, 5f * Time.deltaTime);
        transform.position = pos;

        // Act
        if (healTarget != null && !healTarget.IsDown && Time.time >= nextHeal)
        {
            healTarget.Heal(Mathf.Lerp(15f, 30f, Wis01));
            Fx.Burst(healTarget.AimPoint, new Color(0.5f, 1f, 0.8f), 25);
            nextHeal = Time.time + HealCooldown;
            healTarget = null;
        }
        else if (target != null && !target.IsDown && Time.time >= nextAttack &&
                 Combatant.FlatDistance(target.transform.position, transform.position) <= AttackRange + 1f)
        {
            Projectile.Fire(transform.position, target, self, power, glimmer.element, glimmer.color);
            nextAttack = Time.time + AttackCooldown;
        }
    }

    bool EnemiesNear()
    {
        Vector3 anchor = player != null ? player.transform.position : transform.position;
        foreach (var d in Combatant.Living(Team.Doubt))
            if (Combatant.FlatDistance(d.transform.position, anchor) < EngageRange) return true;
        return false;
    }

    /// <summary>Stop fighting, gather near `around`, and sing (CombatDirector.TrySing).</summary>
    public void BeginSinging(Transform around, float seconds)
    {
        singAround = around;
        singUntil = Time.time + seconds;
        healTarget = null;
    }

    /// <summary>Fire a combo-strength bolt right now (player-called combos).</summary>
    public void ForceCast(Combatant at, float comboMultiplier)
    {
        if (self.IsDown || at == null) return;
        Projectile.Fire(transform.position, at, self, power, glimmer.element, glimmer.color, comboMultiplier);
        nextAttack = Time.time + AttackCooldown;
        target = at;
    }

    // ------------------------------------------------------------- the brain

    void Decide()
    {
        var doubts = new List<DoubtAI>();
        foreach (var c in Combatant.Living(Team.Doubt))
            if (c.TryGetComponent(out DoubtAI ai)) doubts.Add(ai);

        // Forget slams that are over
        rolledDodge.RemoveWhere(d => d == null || !d.IsWindingUp);
        willDodge.RemoveWhere(d => d == null || !d.IsWindingUp);

        // 1. Dodge telegraphed slams. Wise Glimmers almost always notice; foolish ones rarely do.
        foreach (var d in doubts)
        {
            if (!d.IsHeavy || !d.IsWindingUp) continue;
            if (Combatant.FlatDistance(transform.position, d.SlamCenter) > d.SlamRadius + 0.5f) continue;
            if (rolledDodge.Add(d) && Random.value < Mathf.Lerp(0.1f, 0.95f, Wis01)) willDodge.Add(d);
            if (willDodge.Contains(d))
            {
                Vector3 away = transform.position - d.SlamCenter; away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                away.y = 0f;
                moveGoal = d.SlamCenter + away.normalized * (d.SlamRadius + 1.5f);
                Intent = "Dodging slam!";
                return;
            }
        }

        // 2. Healer: who needs help?
        healTarget = null;
        if (IsHealer && Time.time >= nextHeal - ReactionTime)
        {
            float threshold = Mathf.Lerp(0.3f, 0.65f, Wis01);
            Combatant best = null;
            float bestHp = 1f;
            foreach (var ally in Combatant.Living(Team.Party))
            {
                float hp = ally.Hp01;
                bool threatened = Wis01 > 0.5f && UnderSlam(ally, doubts) && hp < 0.85f; // wise: heal before the hit lands
                if ((hp < threshold || threatened) && hp < bestHp) { best = ally; bestHp = hp; }
            }
            if (best != null)
            {
                healTarget = best;
                moveGoal = best.transform.position + (transform.position - best.transform.position).normalized * 2.5f;
                Intent = UnderSlam(best, doubts) ? $"Shielding {best.displayName}" : $"Healing {best.displayName}";
                return;
            }
        }

        // 3. Wise Glimmers start a song on their own when Doubts crowd around you
        var director = CombatDirector.Instance;
        if (director != null && player != null && Wis01 >= 0.55f && director.SongReadyIn <= 0f)
        {
            int crowding = 0;
            foreach (var d in doubts)
                if (Combatant.FlatDistance(d.transform.position, player.transform.position) <= 5f) crowding++;
            if (crowding >= 2 && Random.value < Wis01 * 0.35f && director.TrySing(player.transform, glimmer.glimmerName))
                return;
        }

        // 4. Choose a target
        if (doubts.Count == 0) { target = null; Intent = ""; return; }

        DoubtAI pick;
        string why;
        if (Random.value > Wis01) // impulsive: nearest
        {
            pick = NearestDoubt(doubts);
            why = "Attacking nearest";
        }
        else
        {
            pick = null; why = "";
            float bestScore = float.MinValue;
            Combatant emberTarget = EmberPartnerTarget();
            foreach (var d in doubts)
            {
                var c = d.GetComponent<Combatant>();
                float dist = Combatant.FlatDistance(c.transform.position, transform.position);
                float score = -dist * 0.3f;
                string reason = "Attacking nearest";

                if (d.IsHeavy && d.IsWindingUp) { score += 8f; reason = "Interrupting the Weight"; }
                if (d.Target == player && !d.IsHeavy) { score += 3f; if (reason == "Attacking nearest") reason = "Protecting you"; }
                if (glimmer.element == Element.Fire && c.IsWet) { score += 6f; reason = "Igniting the soaked one: Steam!"; }
                if (glimmer.element == Element.Water && c == emberTarget && !c.IsWet) { score += 5f; reason = "Soaking Ember's target: Steam setup"; }
                score += (1f - c.Hp01) * 3f;

                if (score > bestScore) { bestScore = score; pick = d; why = reason; }
            }
        }

        target = pick.GetComponent<Combatant>();
        Intent = why;

        // Stand off at range, staying near the player
        Vector3 fromTarget = transform.position - target.transform.position; fromTarget.y = 0f;
        if (fromTarget.sqrMagnitude < 0.01f) fromTarget = Vector3.back;
        moveGoal = target.transform.position + fromTarget.normalized * AttackRange * 0.7f;
        if (player != null && Combatant.FlatDistance(moveGoal, player.transform.position) > 10f)
            moveGoal = Vector3.Lerp(moveGoal, player.transform.position, 0.5f);
    }

    DoubtAI NearestDoubt(List<DoubtAI> doubts)
    {
        DoubtAI best = null;
        float bestD = float.MaxValue;
        foreach (var d in doubts)
        {
            float dist = Combatant.FlatDistance(d.transform.position, transform.position);
            if (dist < bestD) { bestD = dist; best = d; }
        }
        return best;
    }

    static bool UnderSlam(Combatant c, List<DoubtAI> doubts)
    {
        foreach (var d in doubts)
            if (d.IsHeavy && d.IsWindingUp && Combatant.FlatDistance(c.transform.position, d.SlamCenter) <= d.SlamRadius)
                return true;
        return false;
    }

    Combatant EmberPartnerTarget()
    {
        foreach (var f in FindObjectsByType<GlimmerFighter>())
            if (f != this && f.glimmer.element == Element.Fire) return f.CurrentTarget;
        return null;
    }
}
