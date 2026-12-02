# UI & Navigation

*Design + build notes, Dec 2026. Covers everything on screen that helps the player play: HUD, maps, markers, quests, menus, codex, saves. Living document.*

## Principles

1. **Always know what's next and which way it is.** One tracked quest drives the quest box, compass, pip map and a world marker. Never a wall of objectives.
2. **Cozy, not cluttered.** The HUD stays at the corners; the middle of the screen belongs to the world. Every HUD piece can be turned off (Options).
3. **The menu is part of the myth.** The pause menu is the **Mythbook**: the story you're writing. The Codex is its appendix, the Journal its chapters, the Map the domain you've believed into being.
4. **No spoilers.** The map only shows land that exists; markers only appear when their thing is revealed; Codex entries stay "???" until you meet them.
5. **Show the friends.** Party pages show who your Glimmers *are* (trait, path, mood), not just numbers.
6. **Data first, drawing second.** Quests, Codex, markers and resource info are plain data; the gray-box draws them with IMGUI. The final UI (UI Toolkit, real art) replaces only the drawing.

## Layout

| Where | What |
|---|---|
| Top left | Wonder + resources |
| Top center | Compass (markers, quest distance); toasts just below |
| Top right | Pip map, day clock, quest box |
| Bottom left | Pickup notes ("+3 Fiber", "Codex: Wonder") above the companion card (party, XP, tool, next unlock) |
| Bottom center | Interaction prompt; build-mode line above it |
| Bottom | Key hints; **F1** full controls sheet |
| In the world | Quest marker over the target, or an arrow at the screen edge; labels over workers and stations |

## Built (first pass)

| Piece | Behavior |
|---|---|
| **Compass** | ±90° strip; N/E/S/W; ticks for story markers; gold diamond + distance for the quest; pinned to the side when behind you |
| **Pip map** | 36 m around you, north up, your facing arrow, markers; quest/waypoint clamp to the rim as arrows |
| **World marker** | Bobbing diamond + distance over the quest target (and your waypoint); edge arrow when off screen; hides when you're there |
| **Quest box** | Tracked quest, progress n/m, current step + hint |
| **Pickup notes** | Resources, Wonder and Codex unlocks; repeats stack ("+5 Soil") |
| **Mythbook** (Esc / Start) | Pauses the game. Q/E or LB/RB turn pages; J, M, P, I jump to a page |
| — Journal | Active and finished quests, steps (future steps hidden), hints, **Track** |
| — Map | Whole map with legend; hover markers for names; **click to drop a waypoint** (click again to clear) |
| — Party | Heroes: XP, **Path** (level-by-level skill tree: tools and perks, next level highlighted), battle Speed/Wisdom, **equipment slots** (Charm, Focus, Keepsake: designed, not craftable yet). Kindled Glimmers: trait, stats, energy, job, what they're doing, whether they slept in a bed |
| — Inventory | Resource tiles; hover for what it is, where it comes from, what it's for |
| — Codex | Glimmers / World / Doubts / Resources / How it works; unlocks on first meeting; "new" until read |
| — Options | Interface size, terrain look, toggles for compass, pip map, quest box, world markers, pickup notes |
| **Quests** | Ember Isle: *First Light* (the whole slice, 9 steps). Factory sandbox: *Hands to Spare* (13 steps), *A Working Island* (10 steps, untracked at start) |
| **Domain on the map** | Land in your domain, its gold edge, domain over the Hush (where Outcrop can build), land beyond it (dimmed) |

Debug keys moved to F-keys so letters are free for the Mythbook: **F2** materials, **F3** +10 Wonder (factory), **F5** reset.

## Saving (built)

| Piece | Behavior |
|---|---|
| **Slots** | Autosave + 3 manual slots, JSON + PNG thumbnail in `Application.persistentDataPath/saves`. Title = day + tracked quest step ("Day 3 · Hands to Spare: Build a den"); also scene, date, play time |
| **Autosave** | At dawn, after a Manifestation, after each quest step, and on quit. At most every 20 s, never during a cinematic or right after loading. **F6** quick-saves to the autosave slot |
| **Saves page** (Mythbook) | Thumbnail, title, details; Save / Load / Delete (Load, Delete and overwriting ask for a second click) |
| **Loading** | Reloads the save's scene (its bootstrap rebuilds the level), then lays the saved state over it behind a short "Remembering…" fade |
| **What's saved** | Terrain (levels, water, regions, domain, look), inventory, Wonder, party (levels, XP, Bond, tool, active), player position, day + time, level objects, built stations / plots / dens, kindled Glimmers (name, trait, stats, energy, fed, level + experience, job), workshop recipe + contents, water station kind, crop kind per plot, quest steps, tracked quest, waypoint, Codex (found + read), factory stats |
| **Level objects** | Anything interactable that existed when the level was built is matched by type + starting position: the save records whether it's still there, whether it's active, and its own state (`ISaveState`: altar manifested, story heard, crop growing, boss defeated) |
| **Opt-out** | A level can refuse saving (`LevelBootstrap.AllowSaving`); the combat prototype does (never save mid-battle). Loading still works there |
| **Options** | Not in saves: kept in PlayerPrefs between sessions |

Saves from before workshops (with a "Smelter" station) load as the smelter recipe. Not saved yet: a worker's in-progress errand (it starts fresh), crop timers in the old slice crop plot (a growing crop restarts its growth), Instincts (not built). Saves are tied to the level's layout: if a level's code changes where things start, old saves of that level lose those objects' state.

## Later ideas (not decided)

- **Glimmer sense** as a diegetic compass: the active Glimmer tugs toward the goal (a light trail) instead of HUD icons, for a "HUD off" mode.
- **Map stamps:** player-placed icons and notes on the map (the waypoint is the first one).
- **Fast travel** between hearths (late game; not while it would undercut exploring).
- **Codex art** and Drifter / demigod entries; a "people you've met" page.
- **Equipment crafting** at the factory (Charm, Focus, Keepsake); **combo skill trees** fed by factory resources (COMBAT.md).
- **Accessibility:** text size (done via Interface size), high-contrast markers, hold-vs-toggle options, remappable keys.
