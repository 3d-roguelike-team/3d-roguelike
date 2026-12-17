using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Everything our items put on one enemy: the stuck-arrow count, poison (Envy), burning (Hot balls)
    /// and the Wrath curse.
    /// This only tracks the data. Showing it on screen is the job of the separate DebugDisplay folder.
    ///
    /// The crossbow adds this component to an enemy the first time an arrow hits it, so we never have to
    /// edit the enemy prefabs or the Enemies code. Enemies that were never hit don't have it and cost nothing.
    ///
    /// This is the "one debuff tracker per enemy" idea: all timers for one enemy live here, and poison
    /// ticks a few times a second instead of every frame.
    /// </summary>
    public class EnemyAfflictions : MonoBehaviour
    {
        // How often poison deals damage. Larger = cheaper but chunkier damage numbers.
        private const float PoisonTickInterval = 0.5f;

        private IDamageable _target;
        private bool _deathHandled;

        // Stuck arrows. They stay until a cannon blast knocks them out (dislodge). Cannon hits never add to this.
        private int _stuckArrows;

        // Envy poison.
        private AttachmentInventory _poisonSource;
        private float _poisonDamagePerTick;
        private float _poisonEndTime;
        private float _nextPoisonTick;

        // Hot balls burn. Ticks on the same rhythm as poison, but CAN kill (unless the item says otherwise).
        private AttachmentInventory _burnSource;
        private float _burnDamagePerTick;
        private float _burnEndTime;
        private float _nextBurnTick;
        private bool _burnCanKill;

        // Holy cross (Wrath) curse.
        private AttachmentInventory _wrathSource;
        private WrathCurseEffect _wrathEffect;
        private int _wrathStacks;

        public int StuckArrows => _stuckArrows;
        // Poisoned until the last tick inside the duration has landed. Checking the next tick (not the clock)
        // means a 4 s poison always deals all 8 ticks, instead of sometimes missing the final one.
        public bool IsPoisoned => _poisonSource != null && _nextPoisonTick <= _poisonEndTime + 0.001f;
        public bool IsBurning => _burnSource != null && _nextBurnTick <= _burnEndTime + 0.001f;
        public bool IsCursedWithWrath => _wrathEffect != null;

        /// <summary>
        /// Finds this enemy's tracker, or adds one.
        /// </summary>
        public static EnemyAfflictions GetOrAdd(Component enemy)
        {
            if (!enemy.TryGetComponent(out EnemyAfflictions afflictions))
            {
                afflictions = enemy.gameObject.AddComponent<EnemyAfflictions>();
                afflictions._target = enemy as IDamageable;
            }

            return afflictions;
        }

        public void AddStuckArrow()
        {
            _stuckArrows++;
        }

        /// <summary>
        /// Dislodge: knocks every stuck arrow out of this enemy. Returns how many were knocked out.
        /// </summary>
        public int DislodgeAllArrows()
        {
            int count = _stuckArrows;
            _stuckArrows = 0;
            return count;
        }

        /// <summary>
        /// Starts or refreshes a burn (Hot balls). Re-applying resets the timer and uses the newest damage value.
        /// </summary>
        public void ApplyBurn(AttachmentInventory source, float damagePerSecond, float duration, bool canKill)
        {
            bool wasBurning = IsBurning;
            _burnSource = source;
            _burnDamagePerTick = damagePerSecond * PoisonTickInterval;
            _burnEndTime = Time.time + duration;
            _burnCanKill = canKill;

            if (!wasBurning)
            {
                _nextBurnTick = Time.time + PoisonTickInterval;
            }

            CombatEffectEvents.RaiseBurnApplied(this, duration);
        }

        /// <summary>
        /// Starts or refreshes Envy poison. Re-applying resets the timer and uses the newest damage value.
        /// </summary>
        public void ApplyPoison(AttachmentInventory source, float damagePerSecond, float duration)
        {
            bool wasPoisoned = IsPoisoned;
            _poisonSource = source;
            _poisonDamagePerTick = damagePerSecond * PoisonTickInterval;
            _poisonEndTime = Time.time + duration;

            if (!wasPoisoned)
            {
                _nextPoisonTick = Time.time + PoisonTickInterval;
            }

            CombatEffectEvents.RaisePoisonApplied(this, duration);
        }

        /// <summary>
        /// Marks the enemy to explode on death. Uses the Holy cross count from the latest hit.
        /// </summary>
        public void ApplyWrath(AttachmentInventory source, WrathCurseEffect effect, int stacks)
        {
            bool wasCursed = IsCursedWithWrath;
            _wrathSource = source;
            _wrathEffect = effect;
            _wrathStacks = stacks;

            if (!wasCursed)
            {
                CombatEffectEvents.RaiseWrathCursed(this);
            }
        }

        /// <summary>
        /// Wrath's early trigger (a cannon hit): explodes right now, using the Holy cross count the curse was
        /// applied with, and removes the curse so there's no second explosion when the enemy dies.
        /// Returns false if the enemy wasn't cursed.
        /// </summary>
        public bool DetonateWrathNow()
        {
            if (_wrathEffect == null || _wrathSource == null || _deathHandled)
            {
                return false;
            }

            WrathCurseEffect effect = _wrathEffect;
            AttachmentInventory source = _wrathSource;
            int stacks = _wrathStacks;

            // Clear the curse first. The explosion can kill this enemy's neighbours, and if anything
            // re-enters here the curse is already gone, so it can never explode twice.
            _wrathEffect = null;
            _wrathSource = null;
            _wrathStacks = 0;
            CombatEffectEvents.RaiseWrathCurseRemoved(this);

            effect.Explode(source, transform.position, stacks, _target);
            return true;
        }

        /// <summary>
        /// Call right after dealing damage. If the enemy just died, its curses go off.
        /// Safe to call many times; each enemy only "dies" once here.
        /// </summary>
        public void CheckForDeath()
        {
            if (_deathHandled || !TargetExists())
            {
                return;
            }

            if (_target.IsDead)
            {
                HandleDeath();
            }
        }

        private void Update()
        {
            // Catches deaths from damage that didn't come through our items (for example, a teammate's dash).
            CheckForDeath();

            if (_deathHandled)
            {
                return;
            }

            if (IsPoisoned && Time.time >= _nextPoisonTick)
            {
                _nextPoisonTick += PoisonTickInterval;
                // canKill = false: Envy leaves the enemy at 1 health instead of killing it.
                _poisonSource.DealItemDamage(_target, _poisonDamagePerTick, transform.position, false, DamageSource.Poison);
            }

            // The poison tick above can kill through other effects (Wrath), so check again before burning.
            if (!_deathHandled && TargetExists() && !_target.IsDead && IsBurning && Time.time >= _nextBurnTick)
            {
                _nextBurnTick += PoisonTickInterval;
                _burnSource.DealItemDamage(_target, _burnDamagePerTick, transform.position, _burnCanKill, DamageSource.Fire);
            }
        }

        private void OnDestroy()
        {
            // EnemyHealth destroys the enemy at the end of the frame it dies. If we missed the death
            // somehow, handle it now. A scene unloading doesn't count, because IsDead is false then.
            if (!_deathHandled && _target != null && _target.IsDead)
            {
                HandleDeath();
            }
        }

        private void HandleDeath()
        {
            _deathHandled = true;

            if (_wrathEffect != null && _wrathSource != null)
            {
                _wrathEffect.Explode(_wrathSource, transform.position, _wrathStacks, _target);
            }
        }

        private bool TargetExists()
        {
            // Unity's "== null" also catches enemies that were already destroyed.
            return _target != null && (_target as Object) != null;
        }
    }
}
