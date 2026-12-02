# Combat

*Design direction, Dec 2026. **Supersedes the turn-based timeline in PITCH §6.5.** Living document: we'll iterate here a lot.*

## Direction

**Real-time party action, not turn-based.** Closer to classic real-time party JRPGs: you fight in real time, your party of Glimmers fights alongside you on its own, and the depth comes from how they work together.

1. **The party fights together in real time.** You play the demigod directly. Glimmers act on their own, guided by Temperament (Bold / Steady / Careful...).
2. **Stats change *how* a fighter behaves, not just numbers.**
   - **Speed**: moves around the battle space faster, recovers from attacks sooner.
   - **Wisdom**: makes smarter choices: better targets, heals before the big hit lands, sets up combos, reads enemy wind-ups.
   - (More stats TBD; each should have a *visible behavioral* effect.)
3. **Combos are the heart of it.** Some Glimmers/characters pair into devastating combos. Pairings improve with levels, and possibly with skill trees and resources.
4. **Instincts stay** (PITCH §6.5): Glimmers learn behaviors from what actually happened in fights. They fit real-time even better, because they appear as emergent AI behavior you can watch. Wisdom could govern how well a Glimmer applies its Instincts.

## Proposals (not yet decided)

- **Combos are fusion in miniature.** PITCH §5 already pairs elements into Fusions (Ember + Loam → Magma, Rill + Gust → Squall). Battle combos could be the short, temporary version of the same pairs. Mastering a combo in battle builds toward permanent Fusion. Example first combo: **Ember + Rill → Steam Burst** (area damage + blinding cloud).
- **Combo trigger:** Glimmers with high Wisdom start combos themselves when the setup is right; the player can also call one with a button when both partners are ready (a shared combo meter).
- **Skill trees feed from the factory:** combo upgrades cost crafted resources, which ties Battle into Automate (PITCH §6.3).
- **Doubts and "kindness as strategy":** if Doubts are fears rather than monsters, a "win" could mean dispelling or calming one, not killing it. That shapes the combat verbs (see open questions).

## Open questions

- **Where do fights happen?**
  - *In the world* (recommended to try first): fight on the terrain you built, with no scene transition. Loam's walls, Rill's water and the land you shaped all matter tactically, so building and combat reinforce each other. Harder: camera, AI pathing on editable terrain.
  - *Separate battle arena* (classic): easier to tune and read, but it disconnects combat from the building that's the game's strongest feeling so far.
- Does the player only ever control the demigod, or can they swap to any party member?
- Party size during battle: 3 Glimmers + you? Larger bench with swapping?
- What does defeating a Doubt look like, given what Doubts *are*? (Depends on enemy design.)
- How do stats grow: per-Glimmer stat curves, player-assigned points, skill trees, or a mix?

## First prototype (built: `Scenes/Combat_Prototype`)

A standalone combat scene: the demigod + Ember + Rill vs. a few Doubts on a small terrain plot.
- Real-time movement and a basic attack for the player.
- Glimmer AI with two visible stat effects: **Speed** (movement and attack rate) and **Wisdom** (target choice; heals or retreats at the right moment).
- One combo: **Steam Burst**, triggered by the AI and by the player.
- Debug sliders for Speed and Wisdom so the behavioral difference can be *seen* side by side.

Success test: *with the same team, raising Wisdom visibly changes how the fight plays out.*

### What's in it

| Piece | Behavior |
|---|---|
| **You** | Space/J swing (arc), C calls a combo when the meter is full |
| **Ember** (AI) | Fire bolts set targets **Burning**; fire on a **Wet** target → **Steam Burst** |
| **Rill** (AI) | Water bolts make targets **Wet** (and douse Burning); heals allies |
| **Wisp** Doubt | Fast and fragile; short wind-up, then a lunge |
| **The Weight** Doubt | Slow and heavy; 1.4 s wind-up with a red ground circle, then a 30-damage slam. Enough damage during the wind-up **interrupts** it |
| **Steam Burst** | Area damage + **Blind** (Doubts can't start attacks). Player-called version is bigger |

**Speed** → move speed (2–8 m/s), attack cooldown (2.2–0.6 s), heal cooldown.
**Wisdom** → reaction time (1.0–0.12 s between decisions); chance to dodge a telegraphed slam (10–95%); targeting (low = nearest, high = interrupt the Weight / protect you / set up Steam / finish weak foes); heal timing (low heals at 30% HP, high at 65% and pre-heals allies standing in a slam circle).
Each Glimmer shows its current intent above its head; wave stats (clear time, damage taken, Steam Bursts, interrupts) let you compare settings on the same wave.

### Release and Glimmer song (Act I battle stage, see ENEMY_AND_CHARACTERS.md)

- The bar over a Doubt is its **Doubt**. Emptying it **releases** the Doubt: it brightens, rises, sighs, and leaves a **mote of light** (touch it: small heal + Wonder).
- **Wonder beats force:** Wonder effects (Glimmer song, Steam Burst's light) empty Doubt **1.5×** faster than hits, shown as gold numbers.
- **Glimmer song (G / left trigger, 12 s cooldown):** nearby Glimmers gather and sing for 1.2 s (no attacks), then a warm **song field** forms around you for 6 s. Radius and strength grow with the number of singers. Inside it, Doubts are soothed over time and **can't attack** (wind-ups are cancelled); **Wisps refuse to enter**.
- **Wise Glimmers start songs themselves** (Wisdom ≥ 6) when two or more Doubts crowd you.

Not yet: Instincts, leveling into stats, more combos, terrain use in combat, neglect shaping the field, released Doubts helping.
