# Glimmer Progression & Story Gating

*Design direction, Dec 2026. Extends PITCH §5 (Glimmers) and §6.2 (Shape).*

## The rule

**The story unfolds as you build your world, and Glimmers are the keys.**

1. **Abilities are tools, not puzzle keys.** A Glimmer's Field abilities work *anywhere in claimed land*, not just at marked spots. Rill can raise water in any basin you've made; Loam can dig anywhere you've claimed. Puzzles are built from the same rules players use freely.
2. **Gating happens at the Glimmer.** The next plot point is unreachable without the right friend. The terrain itself enforces this: a sealed trench, a gap in the Hush, a cliff.
3. **You earn a Glimmer by beating what holds it.** Each new Glimmer's spark is guarded (a boss, a Doubt). Win → spark is free → new friend → the world opens further.
4. **Glimmers grow by being used.** Using an ability earns XP; levels unlock new abilities and bigger versions of old ones (wider radius, more water, building outward/upward/downward). Abilities get short, evocative names (*Dig*, *Outcrop*, *Broad Strokes*), not "Earth Lv2".
5. **Abilities span every system.** One Glimmer's kit covers world building (Field), automation and farming (Hearth), and combat (Battle). XP from any face levels the Glimmer.

## Growth curves (gray-box values)

| Glimmer | Lv1 | Lv2 | Lv3 |
|---|---|---|---|
| **Ember** (Fire) | *Kindle*: burn brambles | *Wildfire*: wider Kindle | |
| **Rill** (Water) | *Well* / *Drain*: raise or lower a contained body of water (16 cells) | *Deeper Wells*: 40 cells | *Torrent*: 100 cells |
| **Loam** (Earth) | *Dig* / *Heap*: lower or raise ground one step | *Outcrop*: build new ground out into the Hush | *Broad Strokes*: Dig/Heap shape 3×3 |

XP: +1 per successful tool use, +2 per Hearth job (fueling, irrigating).
Water is **access**. You float in it, so flooding a trench lets you swim across, and flooding a walled basin lifts you to a ledge. Water must be contained or it "spills into the Hush."

## The gray-box slice

```
Ember Isle ── Ember: burn brambles, tend hearth → Wonder
   │  Manifest (10 Wonder): the meadow rises out of the Hush
Verdant Meadow ── Rill's spark. Irrigating crops levels Rill to Lv2
   │  sealed 2 m trench (26 cells): too big for Lv1 Rill; Lv2 floods it, swim across
Annex ── a Doubt guards Loam's spark   ← boss → Glimmer gate
   │  4-cell gap in the Hush: Loam Lv2 Outcrop builds across
Islet ── Wonder bloom + the next story beat
```

## Terrain is a resource (decided)

Shaping land is not free. **Dig gives you what you remove; building spends it.** The dirt you dig becomes the bridge you build, which ties the Sandbox layer to the Factory layer.

| Action | Effect (gray-box values) |
|---|---|
| Dig | +1 **Soil** per cell (upper ground) or +1 **Stone** (bottom metre, levels ≤ 2) |
| Heap | −1 earth per cell (Soil first, then Stone) |
| Outcrop | −2 earth per new cell |
| Kindle / burn brambles | +1 **Ash** each (future: fertilizer) |

Next questions: do Soil and Stone build *different* things (Stone for walls/structures)? Does the factory refine them (Stone → Warmstone via Ember, per PLAYBOOK)?

## World model (terrain)

- Grid of 1 m cells, each with an integer ground level (0.5 m steps) and an optional water level.
- One level is a step you can walk up; two or more is a wall.
- **Wonder expands your domain; Loam expands the terrain.** Spending Wonder (Manifestation) grows your **domain**: the reach of your belief, where your Glimmers' powers work. In code this is the **claim**. Inside the domain, Loam physically makes and reshapes land (Heap, Outcrop, bridges over the Hush). So Wonder decides *how far* your world can go, and Loam decides *what's actually there*.
- **Regions** are revealed by Manifestation (the land rises in a wave). A Manifestation can claim more domain than it reveals (e.g. the Hush gap), leaving empty domain for Loam to build into.
- "Domain" is the same word other demigods use (ENEMY_AND_CHARACTERS.md): theirs are places that aren't yours, and the borders between domains are where you'll meet them.
- **Look: open question.** The same data renders *blocky* (Minecraft-like columns) or *smooth* (gentle slopes between adjacent levels, cliffs kept). Toggle with **T** in play. PITCH §6.2 currently says "smooth finish, not cubes".

## Open questions

- Final terrain look: blocky, smooth, or smooth with visible grid accents?
- Does a level-up ever *require* grinding, or should story beats always naturally provide enough XP? (The slice requires 2 irrigations before the trench.)
- Boss fights: timeline battles (PITCH §6.5) are not built; `BossGate` is an instant-win placeholder.
- Can Glimmer abilities ever *un-claim* or damage the world (e.g. Drain a lake a town depends on)?
- Tunnels/overhangs (Loam's "tunnel" in PITCH) need true 3D voxels; the current grid is height-per-cell.
