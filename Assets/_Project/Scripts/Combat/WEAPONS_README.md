# Crossbow, cannon and items

## What

Crossbow, cannon (left-arm ability), 12 items and placeholder effect visuals. All new files. No existing scripts, prefabs, scenes or settings are changed.

## Setup

- `Player.prefab` has `Prefabs/Weapons/Weapons_CrossbowCannon.prefab` under **Main Camera**. The old base rifle (`HitscanGun`) was removed; the crossbow replaces it.
- Optional: drag `Prefabs/Effects/EffectVisuals.prefab` into the Run scene. Items work without it, you just won't see the effects.
- Test items: add them to **Weapon_Crossbow > Attachment Inventory > Starting Items** (same item twice = 2 copies).

## Controls

- Crossbow: left mouse (shared Fire action).
- Cannon: **Q** / left bumper. It has its own action, so the input asset is untouched. To use the input asset instead, drag an action into **Cannon Input Driver > Fire Action Override**.

## Tuning

Every number is in the Inspector.

- Weapon stats (damage, fire rate, reload, crit, range): `Data/Weapons/Weapon_Crossbow`, `Weapon_Cannon`
- Cannonball speed, gravity, splash radius: **Cannon Gun** on Weapon_Cannon
- Item name, rarity, weapon (Crossbow / Cannon / Both): `Data/Attachments/Item_*`
- Item numbers (chance, damage, radius, per-copy scaling): `Data/Attachments/Effects/Effect_*`
- Effect art, size, speed: each component's **Look** on the EffectVisuals prefab

## Notes

- Enemy masks include **Default** and layer 7 (Enemy on the robot-peasant branch). Untick Default once every enemy is on the Enemy layer.
- Cannon, ball and effect art are placeholders. Swap them in the Inspector. No item code changes needed.
- New item: extend `AttachmentEffect`, make an Effect asset and an Item asset that lists it, then set its Weapon.
