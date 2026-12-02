# Enemy & Characters

*Design doc, Dec 2026. Builds on PITCH §4 (Theme), PLAYBOOK §2 (The Lonely), COMBAT.md. Decisions are recorded below; everything else is still a proposal.*

## Decisions (Dec 2026)

| # | Question | Decision |
|---|---|---|
| 1 | Cosmology | **Decided: "You are not the first."** Doubts are forgotten Glimmers, Dreads are the fears that ended older worlds, the Hush is what's left. |
| 2 | Release, not kill | **Direction, kept in ideation:** battle mechanics aren't being finished now; ideas are collected here and in COMBAT.md. Doubt, neglect, release and kindness are core considerations of battle, and **battle evolves through the game** around them (see *How battle evolves*). |
| 3 | Boss is the Glimmer | **Decided (flexible).** A boss-gated Glimmer is that Glimmer **corrupted**: by doubt, despair, hate, or whatever fits that point in the story. Releasing it brings it back. |
| 4 | Neglect pressure | **Folded into 2.** Neglect is one of the forces that shapes battle over time. |
| 5 | Characters | **Decided, expanded:** Drifters, **plus other living demigods with their own domains** (some help, some harm), and later a **"populating your world" arc** with races and their figureheads. |
| 6 | Tone | **Decided: very dark opening with a light at the end of the tunnel.** The game grows toward light and cute; villains and bosses keep dragging it back toward dark, and we hold on, sometimes barely. Reference feel: *Ori*. |

Two questions:
1. **What is the enemy, and what does it want?**
2. **How do characters enter a world that is literally manifesting around the main character?**

They have one shared answer, because the pitch already contains it.

---

## The seed already in the pitch

- Glimmers are **made from belief**: "You didn't find it. You made it, out of a small act of hope." (PITCH §4)
- The Lonely holds "a small empty Glimmer-shaped outline," and a Glimmer later asks "whether the empty shape was **someone who stopped being believed in**." (PLAYBOOK §2)
- NPCs are "**fragments of older gods** who drift in from the Hush and stay if you give them a home." (PITCH §6.4)
- Doubts "gather around **unfinished places**: unmade regions, broken machines, neglected farms." (PITCH §4)

## Cosmology: *You are not the first.* (decided)

**Others woke before you.** Each was a small god in the nothing, and each made Glimmers and built a world. Each one, eventually, **stopped believing it was worth it**. Their worlds came undone and became the Hush.

- **The Hush** is not empty. It's the remains of unfinished creations: soft, quiet, forgotten.
- **Doubts** are **forgotten Glimmers**: beings that were made from belief and then left behind when their maker gave up.
- **Dreads** are **the fears that ended those older worlds**, grown huge with no one left to face them: The Lonely, The Pointless, The Ending, The Unbound (PITCH §4 acts).
- **Characters** are **the older gods themselves**, or what's left of them: fragments drifting in the Hush.
- **The Self** (finale) is the possibility that **you** will be next.

Why this one: it makes the enemy, the characters, Glimmer creation and the four acts **one story**, and it makes "building and caring for the world keeps Dread away" literally true. It also fits the title: one myth, retold by every small god who wakes up.

### Alternatives considered

| Option | Enemy is… | Strength | Problem |
|---|---|---|---|
| **A. Forgotten Glimmers** *(recommended)* | Abandoned creations of earlier gods | Ties enemy, cast, Glimmers and acts together; sympathetic | Must keep it from feeling too sad for a cozy game |
| B. The Hush's immune response | The void resisting new creation | Simple, classic antagonist | Faceless; nothing to feel; doesn't use the pitch's best lines |
| C. Your own fears, externalized | Pieces of the demigod | Strong theme, very personal | World becomes solipsistic; makes other characters hard to justify |

### Tone arc (decided)

The emotional line of the game is **dark → light, with the dark always pushing back**.

- **Opening: very dark.** You wake alone in the nothing, afraid, with no name. The first minutes should feel genuinely bleak: cold, silent, lonely. The first spark (Ember) is the light at the end of the tunnel, and it should land hard because of how dark it was.
- **The long climb: toward light and cute.** As you build, befriend and manifest, the world gets warmer, louder, sillier, more alive. This is most of the game.
- **The pull back: bosses, Dreads and malicious characters.** Each act's threat drags the world back toward dark: colors drain, music thins, companions falter. We hold on, sometimes barely.
- **Never resolved by cuteness alone.** The light wins because of what you built and who stayed, and it should feel earned.

Implications: the PLAYBOOK prologue ("near-silence," "terrified") should be pushed darker; Act transitions and Dread encounters need room to be genuinely heavy; the cute surface is something the player *earns*, not the starting state.

---

## 1. The enemy

### Doubts: what they are and what they want

A Doubt is a Glimmer that was **stopped being believed in**. It still remembers being made, faintly. It's not evil; it's **afraid, and it's lonely**.

**What it wants:** to not be alone in the nothing. That drives everything it does:
- It's **drawn to unfinished and neglected things**: half-built machines, untended farms, unmanifested edges. It recognizes them, because it's unfinished too.
- It **pulls things toward the Hush** (color, sound, your Glimmers) so they'll be like it. That's not cruelty; it's the only company it knows.
- It's **frightened of Wonder**: joy, song and care are what it lost, and they hurt to see.

**Gameplay consequences:**
- **Neglect attracts Doubts; care repels them.** An untended farm or broken machine slowly grays and draws Doubts. A well-kept base doesn't. (This answers the pitch's open question "Does the Hush reclaim neglected land?" with: **lightly**. Land grays and attracts Doubts, but is never deleted.)
- **Wonder is a weapon.** The playbook's singing Glimmers (bright patches a Dread "cannot look at") become a core combat verb, not just a boss gimmick.

### What "defeating" a Doubt means: **Release**

You don't kill a Doubt. You **release** it: you break through its fear long enough for it to remember being loved, and it lets go.

- In combat, the bar over a Doubt is its **Doubt**, not its health. Empty it and the Doubt is *released*: it brightens, sighs, and dissolves into Wonder (the prototype already pays out Wonder on "dispel").
- Damage still works, so combat stays action-y. But **Wonder-based actions empty the bar faster** (Steam Burst's blinding light, Glimmer song, Bond abilities). Kindness is the efficient strategy, not just the nice one (PLAYBOOK: "kindness as strategy").
- Visual language: released Doubts leave **a little light behind**, not a corpse.

### How battle evolves (ideation)

Doubt, neglect, release and kindness aren't one mechanic each. They are **forces that change the battleground as the game goes on**, so combat in Act IV plays differently from combat in the prologue. A first pass at the progression:

| Stage | What's new in battle | Why it fits |
|---|---|---|
| Prologue | Plain survival: you and Ember, damage only, it barely works. Dark and scrappy. | The bleak opening; you don't know how to win yet |
| Act I | **Release** appears: the bar is *Doubt*, Wonder actions (Steam's light, Glimmer song) empty it faster. | You learn that kindness is strength |
| Act I–II | **Neglect shapes the field**: fights near grayed, untended places are harder (Doubts stronger, colors drained); fights in well-kept places favor you. | Your base life matters in battle |
| Act II | **Your terrain is the arena**: Loam walls, Rill floods, buildings as cover. | Building and fighting become one |
| Act II–III | **Released Doubts sometimes help**: a released Wisp might linger to shield a Glimmer or reveal a weak point. | Kindness pays back |
| Act III | **Dread pressure**: Dreads change the rules of a fight (The Ending: things you build in battle crumble; The Pointless: damage doesn't count unless it's *for* someone). | Each Dread is a fear with its own logic |
| Late | **Malicious demigods** fight with their own Glimmers and corrupt yours mid-fight; you win back your own with Bond. | The dark keeps pulling back |

**Status: ideation.** We're not building these yet; add ideas here as they come. The principle is fixed: **each act adds a new way that care, neglect and Doubt shape the fight.**

### Big Doubts guard Glimmers: **the boss *is* the Glimmer** (decided)

You asked that a new Glimmer only become available after you beat what guards it. The twist: **the guardian *is* that Glimmer, corrupted.**

**What corrupted it should fit the story at that point**, not always "doubt":
- **Doubt**: forgotten by an older god who gave up (the default; fits Act I and the cosmology).
- **Despair**: it watched its world end and couldn't stop it (fits The Ending, Act III).
- **Hate / rage**: it was used, taken, or betrayed, perhaps by a **malicious demigod** who takes Glimmers instead of making them (fits the rival demigod arc).
- **Others as the story needs:** emptiness (The Pointless), recklessness (The Unbound).

The corruption shapes the fight's feel and mechanics, and the release is the story beat.

- The Doubt in the annex isn't guarding Loam's spark. **It's Loam**, forgotten by an older god. Releasing it brings Loam back, and Loam chooses to stay with you.
- This keeps the pitch's rule ("you don't catch Glimmers; you create them from your growth"): you don't capture Loam, you **believe in it again**.
- Each Glimmer's boss fight can **reflect the Glimmer**: Doubted Loam walls you in; Doubted Rill floods and drains the arena. The fight teaches you the ability you're about to get.
- Not every Glimmer needs to come this way. Ember is new (made by you); others could be either. Mixing both keeps it fresh.

### Dreads: the act bosses

Each Dread is **the fear that ended one older god's world**, now enormous because no one is left to face it.

| Act | Dread | Ended the world of… | It wants | You beat it by… |
|---|---|---|---|---|
| I | **The Lonely** | a god who made Glimmers but never let anyone close | everyone held apart, safe and alone | staying together: Glimmers singing in unison (PLAYBOOK §2) |
| II | **The Pointless** | a god whose machines ran perfectly and meant nothing | everything optimized and empty | making something *for someone*: production with a purpose |
| III | **The Ending** | a god so afraid of loss they stopped making things | nothing begun, so nothing ends | choosing to make things that won't last (seasons, festivals) |
| IV | **The Unbound** | a god who could do anything and so chose nothing | infinite options, no commitment | committing: permanent Fusion, choices that close doors |
| Finale | **The Self** | *(not yet)* | you, giving up | everything you built and everyone who stayed |

Dreads are never fully shown (PLAYBOOK §2 rules) and are **faced and integrated, not killed**. Each leaves the world changed, not emptied.

---

## 2. Characters in a manifesting world

The problem: if the world appears around you, where do people come from without them feeling like props you also conjured?

### Drifters, plus a few you release (decided)

**Drifters** are fragments of older gods, adrift in the Hush. They aren't made by you; they **arrive**, because something you built **resonates** with who they were.

- **You attract them by building.** Each Drifter is drawn by a specific kind of place: a lighthouse, a working forge, a garden left to grow wild, a library. Build it (often with materials from the factory) and, some time later, a Drifter washes up on your shore.
  - This joins the building, factory and story layers: *what you build decides who comes.*
  - It's the pitch's "stay if you give them a home" made concrete.
- **They remember fragments** of their old worlds, so they carry the lore, and each one knows something about one of the Dreads (because a Dread ended their world).
- **They're old, tired and kind.** They've already given up once. Watching you not give up is their arc: slowly, they start making things again.

**Released characters** (rare, story-critical): some major Doubts were not Glimmers but **people**, older gods who faded almost completely. Releasing one brings back a character instead of a Glimmer. Use for key story moments (e.g. the god whose world The Lonely ended).

### Other demigods (decided)

Not every small god gave up. **Other demigods are alive right now**, each with their **own domain**: their own island or region of the Hush, their own Glimmers, their own idea of what a world should be.

- **Some help.** Allies who trade, teach, visit (fits the pitch's co-op idea of another demigod visiting your world), or send Glimmers to help in a crisis.
- **Some harm.** They're rivals or worse: a demigod who *takes* Glimmers instead of making them; one who feeds Doubts to keep others small; one who has made peace with the Hush and wants you to stop fighting it. These are the **malicious characters** that keep pulling the tone back toward dark.
- **The cosmology makes them meaningful:** every living demigod is somewhere on the path the older gods walked. Allies show what holding on looks like; rivals show what giving up (or giving in) looks like. You could become either.
- Their domains give the map **places that aren't yours**: visits, standoffs, rescues, and eventually border diplomacy.

### Populating your world: races and figureheads (decided, later arc)

Later in the game, your world becomes **populated**: peoples, settlements, cultures. You engage with them through **figureheads**, leaders and voices for each race.

Open questions (needs its own doc):
- **Where do races come from?** Options: born from your world the way Glimmers are born from you (belief made into people); refugees from other demigods' failing domains; descendants of Drifters; or a mix.
- **What's the player's relationship to them?** Patron god, neighbor, or ruler? (Cozy-epic suggests patron and neighbor, not ruler.)
- **How do they tie to the systems?** Likely: they live in what you build, work alongside Glimmers in the factory, have needs that neglect fails, and can be targeted by Doubts and malicious demigods.

### Options compared

| Option | People come from… | Strength | Problem |
|---|---|---|---|
| **Drifters + released** *(recommended)* | the Hush, drawn by what you build; a few freed from Doubts | Real outsiders; ties building to story; supports the cosmology | Need a steady trickle so the world doesn't feel empty early |
| Manifested with the land | each region comes with residents | Easy to populate | They're your creations: hard to make them feel like independent people |
| Only Glimmers | no human-like characters | Focused, simple | Loses dialogue, lore delivery and quests |

### A starter cast (sketches)

| Drifter | Drawn by | Was | Knows about |
|---|---|---|---|
| **The Keeper** | a lighthouse at the Hush's edge | a god who guided others but never let anyone in | The Lonely |
| **Ledger** | a factory line that runs at full efficiency | a god of perfect systems | The Pointless |
| **Old Wick** | a hearth that's kept lit for many days | a god of endings and small candles | The Ending |
| **Vesper** | a garden left untended to grow wild | a god who could make anything and made nothing | The Unbound |

The first Drifter should arrive soon after the first Manifestation (Act I), so the world gets a voice early.

---

## Proposed prototype tie-ins (no code yet)

- **Combat:** ✅ *Prototyped:* Doubt bar, **Release** (light left behind, a sigh), Wonder 1.5× vs force, **Glimmer song**. See COMBAT.md.
- **Slice:** the annex Doubt *is* Loam. Releasing it turns it into Loam, instead of revealing a separate spark.
- **Neglect:** an untended crop plot slowly grays and spawns a Wisp.
- **First Drifter:** build a lighthouse-like structure (once building exists) → The Keeper arrives.

## Still open

1. **Battle evolution mechanics:** the stage table above is a first pass. Which stage should the combat prototype try next? (Suggested: Release + Glimmer song.)
2. **Demigod cast:** who are the first ally and the first rival, and when do we meet them?
3. **Races:** where they come from, and the player's role toward them (needs its own doc).
4. **How dark is "very dark"** in the opening, in concrete terms: length, what the player sees and hears, the moment the light arrives.
