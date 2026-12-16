using System;
using System.Collections.Generic;
using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// The items the player is holding, and how many of each. Put it on the same object as the CrossbowGun.
    /// The cannon is optional: drag it into Cannon and items set to Cannon or Both work with it too.
    ///
    /// How stacking works: we store "item -> count". When the count changes, we remove every bonus
    /// and re-add it for the new count. That only happens on pickup, so it never costs anything during a fight.
    /// </summary>
    public class AttachmentInventory : MonoBehaviour
    {
        [SerializeField] private CrossbowGun _crossbow;

        // Optional. The left-arm cannon. Leave empty and everything works exactly as before (crossbow only).
        [SerializeField] private CannonGun _cannon;

        [Header("Testing")]
        // Items given at the start, so you can test them before drops and the shop exist.
        // Add the same item twice to test 2 stacks.
        [SerializeField] private List<AttachmentDefinition> _startingItems = new List<AttachmentDefinition>();

        // Item -> how many copies are held.
        private readonly Dictionary<AttachmentDefinition, int> _stacks = new Dictionary<AttachmentDefinition, int>();

        // Items that have effects, cached per weapon as plain lists so the per-hit loops don't touch the dictionary.
        private readonly List<AttachmentDefinition> _crossbowEffectItems = new List<AttachmentDefinition>();
        private readonly List<AttachmentDefinition> _cannonEffectItems = new List<AttachmentDefinition>();

        public CrossbowGun Crossbow => _crossbow;
        public CannonGun Cannon => _cannon;

        // Raised after any pickup or removal, for a future item bar UI.
        public event Action Changed;

        // Fired after an item (lightning, poison, explosions...) damages an enemy. Item code doesn't need it;
        // it's there so things like a damage readout or hit effects can react without the items knowing about them.
        public event Action<Component> ItemDamageDealt;

        private void Start()
        {
            // Start (not Awake) so the crossbow has finished setting up its stats first.
            foreach (AttachmentDefinition item in _startingItems)
            {
                if (item != null)
                {
                    Add(item);
                }
            }
        }

        private void OnEnable()
        {
            if (_crossbow != null)
            {
                _crossbow.ArrowHitEnemy += OnArrowHitEnemy;
            }

            if (_cannon != null)
            {
                _cannon.CannonHitEnemy += OnCannonHitEnemy;
                _cannon.BoltsDislodged += OnBoltsDislodged;
                _cannon.Blasted += OnCannonBlast;
            }
        }

        private void OnDisable()
        {
            if (_crossbow != null)
            {
                _crossbow.ArrowHitEnemy -= OnArrowHitEnemy;
            }

            if (_cannon != null)
            {
                _cannon.CannonHitEnemy -= OnCannonHitEnemy;
                _cannon.BoltsDislodged -= OnBoltsDislodged;
                _cannon.Blasted -= OnCannonBlast;
            }
        }

        public int GetStacks(AttachmentDefinition item)
        {
            return item != null && _stacks.TryGetValue(item, out int count) ? count : 0;
        }

        /// <summary>
        /// Whether this item should still appear in drops and the shop.
        /// False once it hits its max stacks or one of its effects says more copies would do nothing.
        /// </summary>
        public bool CanStillDrop(AttachmentDefinition item)
        {
            int stacks = GetStacks(item);

            if (item.MaxStacks > 0 && stacks >= item.MaxStacks)
            {
                return false;
            }

            foreach (AttachmentEffect effect in item.Effects)
            {
                if (effect != null && effect.IsMaxedOut(this, stacks))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Picks up one copy of an item. Returns false if the player can't hold another.
        /// </summary>
        public bool Add(AttachmentDefinition item)
        {
            if (item == null || (item.MaxStacks > 0 && GetStacks(item) >= item.MaxStacks))
            {
                return false;
            }

            _stacks[item] = GetStacks(item) + 1;
            Rebuild();
            return true;
        }

        /// <summary>
        /// Removes one copy (for example, a Promise ring that was used up).
        /// </summary>
        public bool Remove(AttachmentDefinition item)
        {
            int stacks = GetStacks(item);
            if (stacks == 0)
            {
                return false;
            }

            if (stacks == 1)
            {
                _stacks.Remove(item);
                // Its stat modifiers have to be removed here, because Rebuild only visits items still held.
                _crossbow.Stats.RemoveAllFrom(item);
                if (_cannon != null)
                {
                    _cannon.Stats.RemoveAllFrom(item);
                }
            }
            else
            {
                _stacks[item] = stacks - 1;
            }

            Rebuild();
            return true;
        }

        /// <summary>
        /// Recomputes every bonus from scratch for the current stack counts.
        /// </summary>
        private void Rebuild()
        {
            _crossbow.Modifiers.Reset();
            if (_cannon != null)
            {
                // Cannon bonuses from items are rebuilt from scratch below, like the crossbow's modifiers.
                _cannon.ResetItemModifiers();
            }

            _crossbowEffectItems.Clear();
            _cannonEffectItems.Clear();

            foreach (KeyValuePair<AttachmentDefinition, int> entry in _stacks)
            {
                AttachmentDefinition item = entry.Key;
                int stacks = entry.Value;

                // The item itself is the "source", so all of its modifiers can be removed together.
                // Stat modifiers only go on the weapon(s) the item is set to.
                ApplyStatModifiers(_crossbow.Stats, item, stacks, item.Weapon.IncludesCrossbow());
                if (_cannon != null)
                {
                    ApplyStatModifiers(_cannon.Stats, item, stacks, item.Weapon.IncludesCannon());
                }

                if (item.Effects.Length > 0)
                {
                    if (item.Weapon.IncludesCrossbow())
                    {
                        _crossbowEffectItems.Add(item);
                    }

                    if (item.Weapon.IncludesCannon())
                    {
                        _cannonEffectItems.Add(item);
                    }

                    foreach (AttachmentEffect effect in item.Effects)
                    {
                        if (effect != null)
                        {
                            effect.Apply(this, stacks);
                        }
                    }
                }
            }

            // Cross eyes ring covers ALL damage, and Metal limbs boosts ALL crits,
            // so the cannon uses the same Cross eyes chance and crit bonus as the crossbow.
            if (_cannon != null)
            {
                _cannon.CrossEyesChance = _crossbow.Modifiers.CrossEyesChance;
                _cannon.BonusCritMultiplier = _crossbow.Modifiers.BonusCritMultiplier;
            }

            Changed?.Invoke();
        }

        private static void ApplyStatModifiers(StatBlock stats, AttachmentDefinition item, int stacks, bool applies)
        {
            stats.RemoveAllFrom(item);
            if (!applies)
            {
                return;
            }

            foreach (StatModifier mod in item.ModifiersPerStack)
            {
                stats.AddModifier(new StatModifier(mod.Stat, mod.Kind, mod.Value * stacks), item);
            }
        }

        private void OnCannonHitEnemy(CannonHit hit)
        {
            for (int i = 0; i < _cannonEffectItems.Count; i++)
            {
                AttachmentDefinition item = _cannonEffectItems[i];
                int stacks = _stacks[item];
                foreach (AttachmentEffect effect in item.Effects)
                {
                    if (effect != null)
                    {
                        effect.OnCannonHit(this, hit, stacks);
                    }
                }
            }
        }

        private void OnBoltsDislodged(CannonHit hit, int bolts)
        {
            for (int i = 0; i < _cannonEffectItems.Count; i++)
            {
                AttachmentDefinition item = _cannonEffectItems[i];
                int stacks = _stacks[item];
                foreach (AttachmentEffect effect in item.Effects)
                {
                    if (effect != null)
                    {
                        effect.OnBoltsDislodged(this, hit, bolts, stacks);
                    }
                }
            }
        }

        private void OnCannonBlast(Vector3 center, float radius)
        {
            for (int i = 0; i < _cannonEffectItems.Count; i++)
            {
                AttachmentDefinition item = _cannonEffectItems[i];
                int stacks = _stacks[item];
                foreach (AttachmentEffect effect in item.Effects)
                {
                    if (effect != null)
                    {
                        effect.OnCannonBlast(this, center, radius, stacks);
                    }
                }
            }
        }

        private void OnArrowHitEnemy(ArrowHit hit)
        {
            for (int i = 0; i < _crossbowEffectItems.Count; i++)
            {
                AttachmentDefinition item = _crossbowEffectItems[i];
                int stacks = _stacks[item];
                foreach (AttachmentEffect effect in item.Effects)
                {
                    if (effect != null)
                    {
                        effect.OnArrowHit(this, hit, stacks);
                    }
                }
            }
        }

        /// <summary>
        /// Deals damage from an item (lightning, explosions, poison) rather than from an arrow.
        /// Cross eyes ring can crit it. If canKill is false the enemy is left at 1 health at the lowest (Envy).
        /// Source only labels the hit for displays like damage numbers; it doesn't change the damage.
        /// </summary>
        public void DealItemDamage(IDamageable target, float damage, Vector3 point, bool canKill,
            DamageSource source = DamageSource.OtherItem)
        {
            if (target == null || target.IsDead || damage <= 0f)
            {
                return;
            }

            float damageBeforeCrossEyes = damage;
            damage = _crossbow.ApplyCrossEyes(damage);
            bool isCrossEyesCrit = damage > damageBeforeCrossEyes;

            if (!canKill)
            {
                damage = Mathf.Min(damage, target.CurrentHealth - 1f);
                if (damage <= 0f)
                {
                    return;
                }
            }

            // Announced only once the hit is sure to land, so no crit pops up on a hit that "can't kill" cancelled.
            if (isCrossEyesCrit)
            {
                CombatEffectEvents.RaiseCrit(target as Component, point, false);
            }

            target.TakeDamage(damage, point, Vector3.up, this);

            if (target is Component damagedEnemy)
            {
                ItemDamageDealt?.Invoke(damagedEnemy);
                CombatEffectEvents.RaiseDamageDealt(damagedEnemy, point, damage, source, isCrossEyesCrit);
            }

            // If that killed it, let its curses (like Wrath) go off right away.
            if (target.IsDead && target is Component component &&
                component.TryGetComponent(out EnemyAfflictions afflictions))
            {
                afflictions.CheckForDeath();
            }
        }
    }
}
