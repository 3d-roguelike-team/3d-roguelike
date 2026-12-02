# 0003: Rooms are generated as you go, with no backtracking

- **Status:** Proposed
- **Date:** 2026-12-01
- **Author:** James Shumate (JCoding8127)

## Context
DESIGN.md §7 says rooms are hand-built prefabs that a generator stitches together by doorway sockets. The team also agreed that the room you came from locks behind you, so there's no reason to keep old rooms around. Before building the room prefab (#18), the doors (#19) and the generator (#23), we need one agreed approach so they fit together.

Locking rooms behind you also rules out dead ends: a branch with no way forward would trap the player.

## Decision
1. **Generate as you go.** Only the current room and the next room(s) exist. When a room is cleared, the generator spawns one next room per exit, lined up so the new room's entrance socket sits on the exit socket, facing the opposite way. Walking through a doorway makes that room current. The door behind you locks, and the previous room and any unchosen next rooms are destroyed.
2. **No dead ends.** Every exit leads forward. Variety comes from room types (for example reward rooms later), not from branches that stop.
3. **No overlaps.** Each room prefab declares a bounds box. A candidate room is rejected if it overlaps the current room or another candidate, and the generator tries another room or entrance. If nothing fits an exit, that exit stays closed. Every room must end up with at least one open exit.
4. **Seeded.** Each run has one seed, and all generation uses it, so the same seed always builds the same rooms. This makes bugs reproducible and the rules testable in EditMode tests.
5. **Building standards.**
   - Doorways are 5.25 m wide and 7 m tall, and walls are 16 m tall.
   - A doorway socket sits at the bottom-center of the opening, on the outer face of the wall, with its forward axis pointing out of the room.
   - Rooms are built on a 1 m grid.
6. **What a room prefab contains:** a `Room` component (its doorways and bounds), markers for enemy spawn points, and a NavMesh baked into the prefab. Rooms use realtime lights or light probes, because baked lightmaps don't carry over to rooms spawned at runtime.
7. **Module boundaries.**
   - **Level** owns rooms, doors, the generator and room-clear detection, and publishes `RoomEntered` and `RoomCleared`.
   - **Run** owns stage progress (rooms per stage, when the shop comes). Level reads it through a small Core interface via `Services`, added in a later Core PR.

## Consequences
- Few objects exist at once, and walking through a door is seamless, so movement momentum carries between rooms.
- The generator needs an overlap check, and room authors must follow the building standards or rooms won't connect.
- DESIGN.md loses dead ends (§2, §7, open question 8).
- A new Core interface for stage progress is needed (2 approvals).
- No baked lighting in rooms for now.
