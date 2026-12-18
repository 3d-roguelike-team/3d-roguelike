# Game Design Document

> **Status:** Living document. Anything marked **TBD** is undecided. Anything under [Open Questions](#9-open-questions) needs a team decision before someone builds it.
> To change a design decision, edit this file in a PR. Don't settle it in chat and leave this file out of date.

## 1. Pitch

A **first-person, techno-medieval roguelike shooter**. You fight through procedurally built castle and dungeon rooms against robot peasants and their elite leaders. A clock that never stops keeps making the enemies harder. Gun attachments are your build. When you die you lose your build, but the items you've unlocked can keep appearing in future runs.

- **Genre:** First-person shooter roguelike ("shoot 'em up")
- **Tone / setting:** Techno-medieval. Medieval architecture and characters with robotic and technological parts.
- **Engine:** Unity **6000.5.9f1**
- **Team:** 5 developers

### Design pillars
1. **Pressure through time.** The timer always pushes you forward. Taking it slow has a cost.
2. **Your gun is your build.** Attachments change how you shoot *and* your stats (health, speed, damage, …).
3. **Clean slate, growing pool.** Your power resets every run, so every run starts equal. The only thing that carries over is **unlocks**: new items that can now appear. They add variety, not strength.
4. **Movement is a weapon.** Sliding, dashing and jumping are central to staying alive, not extras.

---

## 2. Core Loop

```
Start Run ─► Combat ×4 ─► Boss Room ─► Shop Room ─► next stage (Combat ×4 ─► Boss ─► Shop ─► ...)
                │             │        (timer paused)
                └─ each kill adds currency
Die at any point ─► Run wiped ─► Restart
```

A **stage** is 4 combat rooms, then a boss room, then a shop room (ADR 0004). Stages repeat **endlessly**, getting harder, until you die.

1. **Enter a room.** Its enemies were already spawned, standing still. They wake up when you walk in. The run timer is running.
2. **Clear the room.** Kill every enemy. Each kill adds currency straight to your total (no pickups). The exits open.
3. **Choose a doorway.** A room has 1 or more exits, and every exit leads forward. The room you came from locks behind you.
4. **Room 5 is the boss room.** A big arena with the boss near its center. Killing the boss pays a lot of currency.
5. **Room 6 is the shop.** The timer pauses. Three pillars each offer one item: buy one and all three sink. The exit opens a few seconds after you enter, so buying is optional.
6. **Next stage.** Walking into the next room resumes the timer and starts the next stage.
7. **Die.** The run resets completely: stats, attachments and currency. Unlocks you earned stay (see 6.4). Start a new run.

---

## 3. Player Character

### 3.1 Controller
| Action | Input (default) | Notes |
|---|---|---|
| Move | WASD | Base movement is already fast. No sprint (#7) |
| Dash | Shift | Movement ability, see 3.2 |
| Jump | Space | |
| Slide | Left Ctrl | Movement ability, see 3.2 |
| Look | Mouse | First-person camera |
| Fire | LMB | Hitscan (raycast) |
| Utility | TBD | See 3.3 |
| Interact | E (TBD) | Shop, doors, pickups |

All input goes through **Unity's Input System package** using one shared `InputActions` asset (see ARCHITECTURE.md).

### 3.2 Movement abilities
Decided in #7. All tuning lives in `PlayerMovementDefinition`, and each ability has an on/off checkbox there.

- **Slide (Left Ctrl):** works from any movement. Keeps or boosts momentum, can be steered, speeds up downhill and slows uphill, and lowers the player's hitbox. Duration and cooldown exist as tunables (currently off).
- **Dash (Shift):** a short, fast burst in the held direction. Ground cooldown, one dash in the air (refilled by double jump and wall jump). Jumping out of a dash keeps its speed.
- **Double jump:** one extra jump in the air.
- **Wall jump:** push off a nearby wall, once per airtime.
- **Ground slam:** in the code but **disabled**. Utility candidate (see 3.3).

### 3.3 Utility
- **TBD.** Candidates: grenade, shield, grapple, ground slam. (Dash is now a movement ability, see 3.2.)

### 3.4 Base stats
Every stat lives in the shared stat system so attachments can change any of them.

| Stat | Base | Notes |
|---|---|---|
| MaxHealth | TBD |
| MoveSpeed | TBD | Base movement speed|
| Damage | TBD | Per shot |
| FireRate | TBD | Shots per second |
| MagazineSize | TBD |
| ReloadTime | TBD |
| CritChance | TBD |

### 3.5 Stat Modifiers
Each stat can be modified (by attachments and stats)
There are three types of modifiers:
Applied in order
1: Flat: These are flat values added to the base value of each stat
2: Percent Add: Added percentage that adds the percent value to sum of base and flat (+100% on sum of 30 = 60, +200% of 30 = 90, etc)
3: Percent Mult: Multiplies the final stat value

The final calculation for each stat: [Base + sum(Flat)] * [1 + sum(PercentAdd)] * (1 + PercentMult)
Example: Base = 100, Flat = 50, Percent Add = 2.5, Percent Mult = 1
(100 + 50) * (1 + 2.5) * (1 + 1) = 150 * 3.5 * 2 = 1050
---

## 4. Weapons & Items

### 4.1 Gun
- **Hitscan** (raycast) to start. Projectile weapons can come later behind the same `IWeapon` interface.
- One gun with attachment slots. Multiple guns are **TBD**.

### 4.2 Attachments
- An attachment changes **weapon behavior** (spread, pierce, fire mode, …) and/or **stats** (health, speed, damage, …).
- **Rarity:** Common, Uncommon, Rare.
- Each attachment is a **ScriptableObject** asset, so designers can add one without writing code.
- Stacking rules (do duplicates stack? slot limits?) are **TBD**.

| Rarity | Drop weight | Shop price | Power budget |
|---|---|---|---|
| Common | TBD | TBD | Small, single-stat |
| Uncommon | TBD | TBD | Moderate or 2 stats |
| Rare | TBD | TBD | Strong or changes behavior |

### 4.3 Currency and loot
- **Every kill adds currency** straight to the player's total. Nothing drops on the floor, so there's nothing to walk over. The boss pays much more than normal enemies. Amounts are set per enemy tier (TBD by Run and Enemies).
- Currency is spent in the Shop Room (6.5).
- Item drops from rooms: TBD.

### 4.4 Items (built)
Items stack with no cap, so every extra copy makes an item stronger. Each item is set to work with the Crossbow, the Cannon or Both. All numbers are tunable on the item's effect asset.

**Crits:** the crossbow has a 5% base crit chance and the cannon has 0%. All crits use one multiplier: 2x, +0.25x per Metal Limbs. If a hit crits normally *and* through Cross Eyes Ring, that's a **double crit** (multiplier applied twice).

#### Crossbow items
| Item | What it does | Per copy |
|---|---|---|
| **Golden String** | Fire faster | +10% fire rate |
| **Rabbit's Foot** | More crits (crossbow only) | +5% crit chance, max 100% |
| **Metal Limbs** | Crits hit harder, on everything | +0.25x crit multiplier |
| **Cross Eyes Ring** | Any damage can crit, from any source | +3.33% chance, max 100% |
| **High Caliber Arrows** | Arrows pierce enemies (not walls). Each pierced enemy counts as its own hit for other items | +1 enemy pierced |
| **Lightning Bolt** | Hits can call lightning that chains between nearby enemies (8 units per jump) | +10% chance. 7.5 damage, +5 per extra copy. +1 jump every 2 copies |

#### Sin items (both weapons)
| Item | What it does | Per copy |
|---|---|---|
| **Poison Tipped (Envy)** | Poisons enemies down to 1 health (never kills). **Cannon:** spreads the poison to everyone near the blast | Starts at 2% max health/s for 4 s. +1%/s and +1 s per extra copy |
| **Holy Cross (Wrath)** | Curses enemies so they explode on death. Explosions chain into other cursed enemies. **Cannon:** cursed enemies explode right away | Radius 2, +1 up to 5, then +0.5 up to 8. Damage 20, +10 per extra copy |

#### Cannon items
The cannon fires a slow ball (1 shot, 5 s reload) that explodes for 50 damage. The blast knocks out every bolt stuck in the enemies it hits.

| Item | What it does | Per copy |
|---|---|---|
| **Barbed Tips** | Knocked-out bolts deal damage based on your arrow damage | 1/3 of an arrow per bolt, +1/4 per extra copy |
| **Exploding Balls** | Bigger, stronger blasts | +1.5 radius (+1 per extra copy), x1.1 blast damage |
| **Hot Balls** | Sets enemies on fire and leaves burning patches on the floor for 5 s | Burn 7.5/s, +3.5. Patch 15/s, +7 |
| **Ricochet Balls** | The ball can bounce and explode again, triggering everything each time | 30% chance, +10% per extra copy. Max 12 bounces |

---

## 5. Enemies

| Type | Description | Behavior |
|---|---|---|
| **Fodder: Robot Peasant** (with cap) | Basic, plentiful | Dual-range robot drone: melee attack up close, ranged attack (fires a `FodderProjectile`) at distance. **Shielded while moving** — takes 0.5× damage. See 5.1. |
| **Elite / Lead** | Stronger, leads groups | TBD: buffs nearby fodder? ranged? |
| **Boss: Mangler** | End-of-stage encounter in every boss room (room 5 of each stage). Spawns near the arena's center. Art: `Mangler.aseprite`, `ManglerProjectile.aseprite`. | Ranged. Circles the player, stops to fire fans of orbs, gets a ring attack below half health. **Shielded while moving**, like the Fodder. See 5.2. |

- Enemies use `NavMeshAgent` (AI Navigation package) for pathing. Every room prefab has its NavMesh baked in.
- Enemy health, speed and damage are multiplied by the current **difficulty** value (see 6.2).
- Enemies **spawn asleep**: they are placed when their room is generated and stand still until the player enters that room (6.3).
- Hits and kills show **blood** effects.

### 5.1 Fodder behavior (resolved)

The Fodder is a robot drone with two attacks and a movement defense state:

- **Ranged attack:** when the player is outside melee range, it stops and fires a `FodderProjectile` (own sprite/animation). Has its own cooldown.
- **Melee attack:** when the player is within melee range, it uses the close-range "grab" attack.
- **Shielded while moving:** whenever the drone is in its move state (pathing toward or repositioning relative to the player) it is partially shielded and takes **0.5× incoming damage**. While stopped to attack (melee or ranged) it is unshielded and takes full damage. This rewards the player for catching it mid-attack.
- Both attacks and the move/shielded state have art/animations already drafted (`Fodder.aseprite`, `FodderProjectile.aseprite`).
- The shield multiplier and both ranges/cooldowns/damage values are **tuning**, so they live in the `EnemyDefinition` asset, not hardcoded.

### 5.2 Mangler boss behavior

The Mangler is the boss of every boss room. It fights at range and has no melee attack (there's no melee art).

- **Movement:** it keeps a middle distance from the player (about 15–30 m) and keeps circling to new spots around them, so it's never glued to the player and never runs away.
- **Volley:** when its attack is ready and it can see the player, it stops and fires an aimed fan of **3 orbs** (`ManglerProjectile`). Orbs are slower and bigger than Fodder shots: they're meant to be dodged with dash, slide and jumps.
- **Phase 2 (at or below 50% health, permanent):** volleys become **5 orbs**, cooldowns get shorter, and it moves faster. Some attacks become a **ring** of orbs fired in every direction, low to the ground, which the player jumps over or blocks with the arena's centre cylinder. If the player hides out of sight in phase 2, it always fires a ring.
- **Shielded while moving:** it takes **0.5× damage** while moving and full damage while winding up an attack, the same rule as the Fodder (5.1).
- Every number above (distances, orb counts, spread, cooldowns, phase threshold, ring chance, shield) is **tuning** in the `Enemy_Mangler` asset.
- **Later, maybe:** a HUD boss health bar (needs a Core event for UI), a melee attack once there's art.

---

## 6. Progression & Difficulty

### 6.1 Run structure
- **Stage** = 4 combat rooms, then a **Boss Room**, then a **Shop Room** (ADR 0004).
- Stages repeat **endlessly**. There is no final stage: the run ends when you die.

### 6.2 Timer & difficulty
- One **run timer** counts up from the start of the run.
- **Difficulty = f(run time, stages completed).** Both push it up. The exact formula and curve are TBD and live in a `DifficultyCurve` asset.
- The timer and difficulty **freeze in the Shop Room**: from entering the shop until entering the next room.

### 6.3 Enemy spawning
- Every room prefab has **spawn point markers**. The boss room has a boss spawn near its center.
- When a room is **generated** (one room ahead of the player), it picks which spawn points to use and its enemies are spawned there, **asleep**. They wake when the player **enters** the room.
- Difficulty, read at spawn time, decides **how many** enemies, **which types** (the elite chance rises), and their **health, speed and damage multipliers**.
- A room is **cleared** when all its enemies are dead. Then its exits open.
- Because difficulty keeps rising with time, playing slowly makes every *later* room harder. That's how the timer pressures you.
- (Possible later addition: reinforcements if you stay in a room too long. Not in MVP.)

### 6.4 Death & meta-progression
This follows the usual roguelike model: **your power resets, the item pool grows.**

| On death you **lose** | On death you **keep** |
|---|---|
| All stats and stat upgrades | **Unlocked items**: attachments that are now allowed to drop or appear in the shop |
| All equipped attachments | (Later, maybe: run stats/records shown in a menu) |
| All currency | |

- Every run starts with the **same base character**. Unlocks never make you stronger at the start of a run. They only add **variety** to what can show up.
- A new player starts with a **starter pool** of Common attachments. Uncommon and Rare items mostly need to be unlocked.
- **How you unlock items: TBD.** Options include picking up an item for the first time, reaching stage N, killing an elite or boss, or achievements.
- Unlocks are saved to disk and survive quitting the game.
- After death: show a run summary and any new unlocks, then restart (or go to the main menu, TBD).

### 6.5 Shop Room
- Comes after every boss room. The timer is paused from entering the shop until entering the next room.
- **Three pillars**, each showing one item with its price. Walking up to a pillar shows a prompt; press **E** to buy.
- Buying one item **sinks all three pillars** into the floor: one purchase per shop.
- The exit **opens a few seconds after you enter**, whether or not you buy, so you're never stuck if you can't afford anything. The door shuts behind you as usual.

---

## 7. Levels

- **Indoor procedural rooms** with a **castle / dungeon** theme.
- Rooms are **hand-built prefabs** that a generator stitches together at runtime. They are not fully procedural geometry.
- Each room prefab declares its **doorway sockets** (position plus facing).
- A cleared room can have **1 or more doorways**, and every doorway leads forward. There are **no dead ends**.
- The room you came from **locks behind you**. There is no backtracking.
- Rooms are generated as you go (ADR 0003), in a fixed pattern per stage: 4 combat rooms, a boss room, a shop room (ADR 0004).
- Room types: `Combat`, `Boss`, `Shop`. (Later, maybe `Treasure`.)
- Combat rooms are large (roughly 50 to 170 m across) with platforms, ramps, pillars and cover for movement. Some are one-way ramp halls that go downhill, so the castle descends as you go.
- The **Boss Room** is a big, mostly empty arena with a cylinder in the center.
- Every room prefab contains its doorway sockets, enemy spawn points and a baked NavMesh.

---

## 8. Scope / Milestones

| Milestone | Goal |
|---|---|
| **M0: Skeleton** | Project setup, folders, assembly definitions, bootstrap scene, input asset |
| **M1: Greybox loop** | Move, shoot a dummy, one room, door to next room, die and restart |
| **M2: Core run** | Room generator, timer and difficulty, fodder enemy, loot, shop room |
| **M3: Build depth** | Attachments (all 3 rarities), elite enemy, slide, utility |
| **M4: Polish** | Art pass, audio, UI, balancing |
| **Stretch** | Boss, multiple guns, more room types |

---

## 9. Open Questions

> Settle these as a team. Record the answer here, and add an ADR in `docs/decisions/` if it affects code structure.

**Open**
1. What is the utility ability?
2. ~~How many rooms per stage? Is the game endless?~~ Resolved below.
3. What unlocks an item permanently? (See 6.4.)
4. What is the difficulty formula: how much do time and stages each count?
5. ~~Can you slide without sprinting?~~ Resolved below.
6. Do we have reloading and ammo, or infinite ammo?
7. Do duplicate attachments stack? How many slots?
8. ~~Can you backtrack out of a dead end, or is it a trap?~~ Resolved below.

**Resolved**
- ~~Rooms per stage, endless or not~~ → 4 combat rooms, a boss room and a shop room per stage. Stages repeat endlessly until you die (ADR 0004).
- ~~Backtracking and dead ends~~ → No backtracking: the room you came from locks behind you, and every exit leads forward, so there are no dead ends (ADR 0003).
- ~~Permanent unlocks vs. full wipe~~ → The run's power wipes fully, and unlocks only expand the item pool (6.4, ADR 0002).
- ~~Slide input~~ → Left Ctrl.
- ~~Can you slide without sprinting?~~ → Yes. There is no sprint; slide works from any movement (#7).
- ~~Which extra movement abilities stay~~ → Dash (Shift), double jump and wall jump stay. Ground slam is disabled for now (#7).
- ~~Continuous spawning vs. waves~~ → A set group of enemies per room, chosen on entry from difficulty (time + stages). Cleared when all are dead (6.3).
