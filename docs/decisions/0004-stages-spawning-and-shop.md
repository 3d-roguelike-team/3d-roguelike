# 0004: Stages are 4 combat rooms, a boss and a shop; enemies spawn asleep

- **Status:** Proposed
- **Date:** 2026-12-01
- **Author:** James Shumate (JCoding8127)

## Context
DESIGN.md left rooms per stage and "is the game endless?" open (#32). The generator (#23) and doors (#19) now work, and enemies (base enemy, robot peasant) are close, so we need one agreed shape for a stage, how enemies get into rooms, and how the shop works. Several modules are involved, so the contracts between them need to be clear.

ADR 0003 said Run would own "rooms per stage" through a new Core interface. With a fixed pattern that isn't needed.

## Decision
1. **Stage shape.** Every stage is 4 combat rooms, then a boss room, then a shop room. Stages repeat endlessly; the run ends when the player dies.
2. **Level owns the room sequence.** The generator picks room types by depth (combat ×4, boss, shop, repeat) from `RoomGeneratorDefinition`. This replaces ADR 0003's stage-progress interface. Level raises `StageStarted` when the first room of a stage is entered.
3. **Spawn points and NavMesh are part of the room prefab.** Each room has `EnemySpawnPoint` markers (the boss room has a boss spawn near its centre) and a baked NavMesh (AI Navigation package, already installed).
4. **Enemies spawn asleep, one room ahead.** When the generator places a room it raises a new Core event, `RoomPrepared` (room index, room kind, chosen spawn positions). Enemies spawns the group there, scaled by the current difficulty, standing still. On `RoomEntered` for that index they wake up. When the last one dies, Enemies raises `RoomCleared` and Level opens the exits.
5. **Currency is credited on kill.** Run listens to `EnemyKilled` and adds currency by tier (the boss pays the most). Nothing drops; there's nothing to pick up.
6. **Shop.** The shop room has 3 pillars. Run decides the 3 items and prices and handles buying; the player presses E at a pillar (prompt from UI). One purchase sinks all three pillars. Level opens the shop's exit a few seconds after the player enters, whether or not they buy. Run pauses the timer from `ShopEntered` until the next `RoomEntered`.
7. **New Core contracts** (Core change, 2 approvals): a `RoomKind` enum (Combat, Boss, Shop), the `RoomPrepared` event, and the shop events for "player tried to buy from pillar N" and "item bought". Exact names are settled in that PR.

## Ownership
| Module | Owns |
|---|---|
| Level | Room sequence, spawn point markers, NavMesh in rooms, boss and shop room prefabs, pillars sinking, shop exit timer, doors |
| Enemies | Spawning at the given points, sleeping until entered, boss, raising `RoomCleared` and `EnemyKilled` |
| Run | Currency, shop items and prices, buying, timer pause, difficulty scaling of enemy stats |
| UI | "Press E to buy" prompt and item/price text at pillars, currency on the HUD |
| Combat / Enemies | Blood effects on hits and kills |

## Consequences
- Open question 2 in DESIGN.md is resolved.
- Enemies exist before the player arrives, so rooms ahead can be seen through open doors with their enemies in them, standing still.
- The generator needs a depth counter and room types per depth; boss and shop rooms must be in the room pool.
- One Core PR is needed before Enemies and Run can hook in.
