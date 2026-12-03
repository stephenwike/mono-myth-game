# Homes & Rest

*Design + build notes, Dec 2026. Builds on PITCH §6.4 (Tend: NPCs "stay if you give them a home"), FACTORY_AND_FARMING.md (dens, beds, mood) and ENEMY_AND_CHARACTERS.md (Drifters arrive because something you built resonates with them). Living document: options carry recommendations; nothing is decided until marked.*

## What this layer is for

Homes give the cozy half of the game somewhere to live. They:

1. **Make rest matter, gently.** Everyone gets tired. Looking after your household (and yourself) is the efficient choice, never a punishment.
2. **Give building a heart.** The factory makes things; homes are where they go. Warmstone walls, a bed you built, a kitchen by the farm.
3. **Draw people in.** A house that fits a Drifter is how a Drifter comes to stay (ENEMY_AND_CHARACTERS.md). Rooms become the language for "what kind of place is this?"
4. **Stay out of the way.** Like production, homes are a supporting layer: quick to make something good enough, deep for players who love decorating.

## Principles

- **Hints, not meters.** Tiredness shows on bodies: you slump and slow, Glimmers dim, sink and bob lazily, yawns. The energy bars are a development aid (Options → "Energy gauges") and come out of the final game.
- **Nothing is lost.** Being exhausted slows you and stops a Glimmer's tools; it never hurts, drops items or ends the day against your will.
- **A ladder of rest.** Something quick and portable early (a sleeping bag), something sturdier (a cot), then the real thing (a bed in a house you built). Each step is clearly better.
- **Piece by piece, or a shortcut.** Houses are made of the same grid pieces as everything else. Templates (Hut, Cottage) place a batch of those pieces; afterwards it's an ordinary house you can change.
- **The game checks the house for you.** You don't paint "room" zones: close in a space with walls and a door, and it *becomes* a house (it gets a roof).

## Built (first pass, Factory sandbox)

| Piece | Behavior |
|---|---|
| **Energy** | You and your hero Glimmers, 0..1. Drains about 75% per in-game day awake, plus a little per tool use (Glimmer 1.5%, you a third of that) and Hearth work (3%). Days are 90 s in the sandbox |
| **Hints** | Below 45 / 25 / 10%: a yawn line each. Below 35% you slump and sway; below 30% you walk slower (down to 55%). Glimmers below 40% sink, shrink a little and bob lazily; their light dims below 50%. **Nobody is ever too tired to act:** below 30% a character's level slips back, and at 0% it works like a level-1 one (fewer tools, smaller reach; the HUD shows "Lv3→1 (tired)"). Kindled workers too: a worn-out worker loses its level bonuses and perks and slows, but keeps working |
| **Sleeping** | Fade to "Zzz…". At night (or late evening) you sleep till dawn; by day it's a nap (a few hours). Restores you and your Glimmers. Autosaves after |
| **Sleeping bag** | Crafted (build menu → Craft tab): 3 Fiber, into your pack. [Z] / D-pad down sleeps anywhere; used up. Restores 60% |
| **Cot** | Home tab: 3 Fiber, 1 Soil. [E] to sleep; three nights, then it wears out. Restores 85%. Fixed where placed; take it down for 1 Fiber |
| **Foundations** | House tab: 1 Stone a cell. A level floor to build on (rules below). Hold the button and sweep to lay a run; walls sweep too. Loam can't dig or heap under one. [X] in build mode takes one up (1 Stone back) once nothing stands on it |
| **Walls, doors** | House tab: Earth wall (2 Soil), Stone wall (2 Stone), Door (2 Fiber, 1 Soil): one cell each, **on a foundation**. Walls are 1.6 m, solid; a door is an open frame that lines itself up with its walls |
| **Houses** | Floor cells closed in on all four sides by walls/doors, with at least one door, **every floor cell a foundation at one height**, at most 40 cells. A closed space that isn't a house yet says why ("Almost a house: the floor needs a foundation under every cell"). A closed room gets a thatched **roof** (hidden while you're inside). First house: toast + Codex |
| **Templates** | Hut (1×1 floor, 3×3 footprint) and Cottage (3×3 floor, 5×5 footprint): a foundation under the whole footprint (level with its highest ground), a ring of earth walls, the door on the side facing you. Cost = its pieces (Hut: 9 Stone, 15 Soil, 2 Fiber). The footprint must follow the foundation rules. Placed by footprint; then edit wall by wall |
| **Bed** | Home tab: 4 Fiber, 2 Soil; can only be placed inside a house (and only works while the house is closed). [E] restores fully and you wake **well rested** (you tire 30% slower until you drop below half). Kindled workers sleep in house beds too: faster than a den (1/16 vs 1/25 per second), and they prefer them |
| **Taking down** | In build mode, [X] on a wall, door, cot or bed removes it for about half its cost (a cot: 1 Fiber) |
| **Mouse aim** | Aims at what you see: a raised floor or a wall under the mouse is the target, not the ground beneath it. While the mouse moves (and 4 s after), the cell under it within 3.2 m is the target for tools, [E]/[X] and placing; otherwise the cell in front of you. **Left-click** acts on it (interact with what's there, or use your tool; places while building), **right-click** is the second action (X). A click out of reach says "Too far away" |
| **Building Sandbox** | `Scenes/Building_Sandbox` (Mono Myth → Scenes → Building Sandbox): a big flat plot with a pond, a hill and a stone pit. Everything is free and unlocked, Glimmers are max level, Wonder never runs out (kindle at the hearth), no tiredness, 5-minute days |
| **Quest** | *A Place to Sleep* (Journal): sleeping bag → sleep → cot → foundation → house → bed → sleep in it |
| **Saved** | Your and your Glimmers' energy, well rested, every foundation (and its floor height), every house piece (cot nights left), nights slept counters |

Not yet: tiredness in the slice (it's off outside the sandbox until there are places to sleep there), the player choosing *when* morning comes, furniture beyond beds, room types, Drifters moving in, upkeep.

## Foundations: building on uneven ground

The land is a grid of levels (0.5 m steps), and Loam reshapes it. Buildings need something steadier. The rules:

| Rule | Why |
|---|---|
| **A foundation is one cell of level floor** at a floor height (a terrain level) | Everything built stands on something flat and predictable |
| **Joined foundations share one height.** A new one next to a floor takes that floor's height | A house's floor is always level, without you doing anything |
| **It can bridge ground up to one step below it** (a plinth fills the gap) | Gentle slopes are fine; the floor stays walkable (a step up is under 0.6 m) |
| **It can't go where the ground is higher than the floor, or more than one step lower** | That's where Loam comes in: dig the bump down or heap the hollow up |
| **A first foundation sits at the ground's level; the mouse wheel / Page Up raises it one step** | A raised floor on purpose (a porch, a house on a terrace) |
| **Walls, doors and beds need a foundation; a house's floor must be foundation, one height** | "Is it a house?" has a simple, visible answer |
| **Workshops, chests, dens, cots, water stations can stand on bare ground or a foundation** | Not everything needs a house; things on a foundation sit on top of it |
| **Loam can't dig or heap under a foundation** | What you've built doesn't get undermined by accident |

### Loam: Smooth (planned)
A Loam tool (a level-up unlock) that **levels an area to one height**: aim at a cell, and the cells around it (3×3, later 5×5) dig down or heap up to match it, spending or giving earth for the difference. One action turns a bumpy patch into a building site; it's the natural partner to foundations. Variants worth trying: *Smooth to the highest* (never digs) and *Smooth to the lowest* (never heaps); a drag-to-select rectangle.

### Later
- **Stilts and piers** (deeper gaps, over water), maybe a Water or Wind Glimmer job.
- **Steps / stairs** between floors at different heights, and a second storey.
- **Foundation materials:** Stone now; Warmstone floors keep a house warm.

## Options for what's next

### 1. Room types (recommended next)
A room's **contents** decide what it is, checked the same way houses are:
- **Bedroom**: a bed. **Kitchen**: a kitchen workshop inside. **Workshop**: any workshop. **Storeroom**: a chest. **Shrine / study / lighthouse lamp room**: later, for Drifters.
- A room type gives a small, cozy bonus (a kitchen room cooks a bit faster; a bedroom shared by two Glimmers who get along makes them sing together).
- *Why recommended:* it's the bridge to Drifters ("a lighthouse with a lamp room draws the Keeper") without new systems: just rules over the rooms we already find.

### 2. Furniture and comfort
Rugs, lamps (Lightning, later), shelves, a table, flowers from the farm. Each adds **comfort** to its room; comfort makes rest better (a cozier room restores faster, wakes you "well rested" for longer). Pure decoration counts, so decorating is never wasted.

### 3. Drifters move in
A house that matches a Drifter's taste (room types + materials + where it stands) is what draws them. They need a bed of their own and visit the rooms they love. This is the PITCH "stay if you give them a home" moment.

### 4. Materials that mean something
Earth walls are cheap and cozy; Stone walls are sturdy; **Warmstone walls** keep a house warm (better rest in cold places, no fire needed); timber, glass (with new Glimmers) later. Mixed houses are normal.

### 5. Bigger houses
Multiple rooms sharing walls (already works: each closed space is its own room), interior doors, a second floor (needs stairs and a different check), Loam-shaped foundations.

## Decisions for you

1. **Tiredness everywhere?** Turn it on in the slice too once there's somewhere to sleep there (the hearth corner could give you a bedroll)?
2. **Sleep skips time** to dawn at night, or should sleep take a fixed number of hours?
3. **Room types next** (recommended), or furniture/comfort first?
4. **Templates:** keep a small set (Hut, Cottage), or let players **save their own** house as a template to place again?
5. **Workers in houses:** share houses with you, or a separate "household" house for kindled Glimmers?
