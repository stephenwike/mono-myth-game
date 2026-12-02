# Mono-Myth

Cozy-epic adventure / sandbox / automation / life-sim / tactical RPG hybrid.

## Docs
- [PITCH.md](PITCH.md) — full design pitch
- [docs/PLAYBOOK.md](docs/PLAYBOOK.md) — playable loops and scene scripts

## POC
- [poc/ember-isle.html](poc/ember-isle.html) — browser gray-box of the opening (open in any browser)

## Unity

The Unity project is the **`Mono Myth/`** folder. Open that folder in Unity Hub (not the repo root).
Editor version: **Unity 6000.6.11f1**, URP, new Input System.

### Running the gray-box
1. First time only: menu **Mono Myth → Create or Open Ember Isle Scene** (creates `Assets/Scenes/EmberIsle.unity` and sets it as the build scene).
2. Press **Play**. The island is built at runtime by `EmberIsleBootstrap`, so it works in any scene, even an empty one.

**Controls:** WASD / left stick to move · **E** / South button to interact · **Q** / shoulder buttons to switch Glimmer.

**Loop:** Ember burns brambles and tends the hearth → spend 10 Wonder at the altar → the meadow unfolds → answer Rill's spark → Rill irrigates the crop plot and raises a water bridge to the islet.

### Scripts (`Mono Myth/Assets/Scripts/`)
| Folder | What's there |
|---|---|
| `EmberIsleBootstrap.cs` | Builds the whole gray-box level in code |
| `Glimmers/` | `Glimmer` (three faces: Field / Hearth / Battle), per-Glimmer abilities, `GlimmerLibrary` (add new Glimmers here), follow behavior |
| `Interaction/` | `Interactable` base + world objects (bramble, hearth, crop plot, spring, spark, bloom) |
| `Player/` | Controller: movement, Glimmer party, interaction |
| `Systems/` | Wonder, Manifestation altar, camera, HUD, `Fx` (procedural particles / chimes / pop-in), `Shapes` |

To add a Glimmer: write its three ability classes, then add a case to `GlimmerLibrary.Create`. To add something to interact with, subclass `Interactable`.
