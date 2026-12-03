# Mono-Myth

Cozy-epic adventure / sandbox / automation / life-sim / tactical RPG hybrid.

## Docs
- [PITCH.md](PITCH.md) — full design pitch
- [docs/PLAYBOOK.md](docs/PLAYBOOK.md) — playable loops and scene scripts
- [docs/GLIMMER_PROGRESSION.md](docs/GLIMMER_PROGRESSION.md) — Glimmer leveling, tools, and how Glimmers gate the story
- [docs/COMBAT.md](docs/COMBAT.md) — real-time party combat direction (supersedes PITCH §6.5)
- [docs/HOMES.md](docs/HOMES.md) — tiredness and sleep, sleeping bags, cots, houses (walls, doors, templates), beds
- [docs/ENEMY_AND_CHARACTERS.md](docs/ENEMY_AND_CHARACTERS.md) — cosmology, Doubts and Dreads, Drifters and demigods, tone arc
- [docs/FACTORY_AND_FARMING.md](docs/FACTORY_AND_FARMING.md) — workforce, jobs, logistics, farming (draft)
- [docs/UI_AND_NAVIGATION.md](docs/UI_AND_NAVIGATION.md) — HUD, compass, maps, quests, the Mythbook menu, Codex, saves

## POC
- [poc/ember-isle.html](poc/ember-isle.html) — browser gray-box of the opening (open in any browser)

## Unity

The Unity project is the **`Mono Myth/`** folder. Open that folder in Unity Hub (not the repo root).
Editor version: **Unity 6000.6.11f1**, URP, new Input System.

### Running it
Use the **Mono Myth → Scenes** menu. Each item creates its scene under `Assets/Scenes` (first time), opens it, and adds it to Build Settings. Then press **Play**.

| Scene | What it is |
|---|---|
| **Ember Isle (slice)** | The integrated story slice (also what an empty scene builds) |
| **Sandbox - Ember / Rill / Loam** | One Glimmer on a big flat test plot with labeled features for each ability. Develop abilities in isolation here. |
| **Sandbox - All Glimmers** | Same plot, whole party |
| **Factory Sandbox** | Farming + the first production chain: till, plant, water, harvest fiber; dig Stone; build workshops (smelter, kitchen, quarry); irrigation, Sunroot and Meals; kindle Glimmers with Wonder and give them jobs; day/night; locked jobs for Glimmers you haven't met. Two quests walk you through it. See [docs/FACTORY_AND_FARMING.md](docs/FACTORY_AND_FARMING.md) |
| **Building Sandbox** | Free building: everything unlocked and free, max-level Glimmers, endless Wonder for kindling, a pond, a hill and a stone pit. For trying houses, workshops and layouts. See [docs/HOMES.md](docs/HOMES.md) |
| **Combat Prototype** | Real-time party combat: you + Ember + Rill vs. Doubt waves, with live Speed/Wisdom sliders. See [docs/COMBAT.md](docs/COMBAT.md) |

Sandbox debug keys: **[ / ]** active Glimmer level down/up · **F2** +20 Soil +10 Stone · **B** respawn brambles · **F5** reset. A sandbox's starting Glimmers, level and Soil are set on its `GlimmerSandbox` component.

**Controls:** WASD / left stick move · **E** / South interact · **X** / North second action (assign a worker, kindle) · **B** / D-pad up build menu · **mouse** aims at a nearby cell, **left-click** acts on it (interact or use the tool), **right-click** = X · **Z** / D-pad down sleep on a sleeping bag · **F** / West use tool · **R** / D-pad right next tool · **Q** / shoulders switch Glimmer · **T** blocky/smooth terrain · **Backspace** / Select return home · **F1** controls sheet.

**Mythbook (menu):** **Esc** / Start opens it and pauses · **Q / E** or LB / RB turn pages · **J** journal · **M** map (click to drop a waypoint) · **P** party · **I** inventory. Codex, Saves and Options are pages too. **F6** quick save. Autosaves at dawn, after a Manifestation, after each quest step and on quit. The HUD has a compass, pip map, quest box and a marker pointing at your current goal.

**Slice:** Ember burns brambles and tends the hearth → spend 10 Wonder at the altar → the meadow rises → answer Rill's spark → irrigate crops until Rill reaches Lv2 → flood the sealed trench and swim across → face the Doubt guarding Loam's spark → dig/heap until Loam reaches Lv2 → Outcrop across the Hush to the islet.

### Scripts (`Mono Myth/Assets/Scripts/`)
| Folder | What's there |
|---|---|
| `Levels/` | `LevelBootstrap` base; `EmberIsleBootstrap` (the slice), `GlimmerSandbox` + `SandboxDebug`, `CombatSandbox`, `FactorySandbox` |
| `Glimmers/` | `Glimmer` (Field tools / Hearth / Battle, XP + levels), `GlimmerTool` + per-Glimmer tools, `GlimmerLibrary` (add new Glimmers here), follow behavior |
| `Interaction/` | `Interactable` base + world objects (bramble, hearth, crop plot, spark, boss gate, story beat, bloom) |
| `Factory/` | `DayClock`, `Worker` (kindled Glimmers: jobs, energy, traits, songs), `Station` base + `Workshop` (runs a `Recipe` from `Recipes`), `StorageChest` (haulers), `WateringPost`; `FarmPlot`, `Den`, `BuildMode` (menu + placing) + `BuildCatalog` (everything buildable) |
| `Home/` | `Tiredness` (energy, hints, sleep, dev gauges), `Beds` (worker beds), `Foundation` (level floors, uneven-ground rules), `HomePiece` (walls, doors, beds, cots), `Houses` (room detection, roofs, templates) |
| `Combat/` | `Combatant` (health, elements, Steam reactions), `GlimmerFighter` (stat-driven AI), `DoubtAI`, `PlayerFighter`, `CombatDirector` (waves, combos), `CombatHud` |
| `World/` | `TerrainGrid`: editable cell terrain + water, blocky/smooth meshing, Manifestation reveal |
| `Player/` | Controller: movement, Glimmer party, interaction |
| `UI/` | `GameMenu` (the Mythbook), `NavHud` (compass, pip map, quest box, world markers), `QuestLog`, `Codex`, `MapMarker`, `MapTexture`, `ResourceInfo`, `Settings`, `UiKit` |
| `Systems/` | `SaveSystem` + `SaveData` (slots, autosave, load = rebuild + restore), `GameSetup` (shared player/camera/systems), Wonder, `Inventory` (terrain is a resource), Manifestation altar, camera, HUD, `Fx`, `Shapes` |

To add a Glimmer: write its tools (subclass `GlimmerTool`) and Hearth/Battle abilities, then add a case to `GlimmerLibrary.Create` with its XP curve. To add something to interact with, subclass `Interactable`.
