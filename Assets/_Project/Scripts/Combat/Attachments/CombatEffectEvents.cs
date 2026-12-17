using System;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>What dealt a hit of damage, so displays can color or label it.</summary>
    public enum DamageSource
    {
        Arrow,
        Lightning,
        Poison,
        Explosion,
        OtherItem,
        Cannon,
        Fire,
        Barbed,
    }

    /// <summary>
    /// Announces item effects as they happen, so visuals (and later sounds) can react
    /// without the item code knowing anything about them.
    ///
    /// The item code only RAISES these. Anything in the EffectVisuals folder LISTENS.
    /// Delete the whole EffectVisuals folder and the items still work exactly the same;
    /// the events just have no listeners. To replace a visual, write your own listener
    /// (or swap the sprites/prefab on the existing one) and leave this file alone.
    /// </summary>
    public static class CombatEffectEvents
    {
        /// <summary>Lightning's first strike, on the enemy the arrow hit. Position = enemy's transform position.</summary>
        public static event Action<Vector3> LightningStruck;

        /// <summary>Lightning jumped from one enemy to the next. Positions = the two enemies' transform positions.</summary>
        public static event Action<Vector3, Vector3> LightningJumped;

        /// <summary>An enemy was poisoned, or its poison was refreshed. Duration is in seconds from now.</summary>
        public static event Action<Component, float> PoisonApplied;

        /// <summary>An enemy was cursed by Holy cross (Wrath) for the first time.</summary>
        public static event Action<Component> WrathCursed;

        /// <summary>An enemy's Wrath curse was used up early (a cannon hit made it explode while still alive).</summary>
        public static event Action<Component> WrathCurseRemoved;

        /// <summary>A cannonball burst. Radius is its splash damage radius in Unity units.</summary>
        public static event Action<Vector3, float> CannonExploded;

        /// <summary>An enemy was set on fire (Hot balls), or its burn was refreshed. Duration is in seconds from now.</summary>
        public static event Action<Component, float> BurnApplied;

        /// <summary>A cannon blast knocked stuck bolts out of an enemy. Count = how many.</summary>
        public static event Action<Component, int> BoltsDislodged;

        /// <summary>
        /// A burning patch appeared on the floor (Hot balls). Center and Normal describe the floor surface
        /// (Normal points up out of a flat floor or a ramp). Radius and Duration in Unity units and seconds.
        /// </summary>
        public static event Action<Vector3, Vector3, float, float> FireZoneStarted;

        /// <summary>A cursed enemy exploded. Radius is the explosion's damage radius in Unity units.</summary>
        public static event Action<Vector3, float> WrathExploded;

        /// <summary>
        /// Something crit. Enemy = who was hit (can be null). Point = where it hit.
        /// IsDouble = a normal crit AND Cross eyes on the same arrow.
        /// Fires for arrows and for item damage (lightning, explosions, poison) that Cross eyes crit.
        /// </summary>
        public static event Action<Component, Vector3, bool> Crit;

        /// <summary>
        /// One separate hit of damage landed: every arrow hit, lightning strike, poison tick and explosion hit.
        /// Damage is the amount actually dealt. Used by damage numbers; nothing in the items depends on it.
        /// </summary>
        public static event Action<Component, Vector3, float, DamageSource, bool> DamageDealt;

        public static void RaiseLightningStruck(Vector3 position) => LightningStruck?.Invoke(position);
        public static void RaiseLightningJumped(Vector3 from, Vector3 to) => LightningJumped?.Invoke(from, to);
        public static void RaisePoisonApplied(Component enemy, float duration) => PoisonApplied?.Invoke(enemy, duration);
        public static void RaiseWrathCursed(Component enemy) => WrathCursed?.Invoke(enemy);
        public static void RaiseWrathCurseRemoved(Component enemy) => WrathCurseRemoved?.Invoke(enemy);
        public static void RaiseBurnApplied(Component enemy, float duration) => BurnApplied?.Invoke(enemy, duration);
        public static void RaiseBoltsDislodged(Component enemy, int count) => BoltsDislodged?.Invoke(enemy, count);
        public static void RaiseFireZoneStarted(Vector3 center, Vector3 normal, float radius, float duration)
            => FireZoneStarted?.Invoke(center, normal, radius, duration);
        public static void RaiseCannonExploded(Vector3 position, float radius) => CannonExploded?.Invoke(position, radius);
        public static void RaiseWrathExploded(Vector3 position, float radius) => WrathExploded?.Invoke(position, radius);
        public static void RaiseCrit(Component enemy, Vector3 point, bool isDouble) => Crit?.Invoke(enemy, point, isDouble);
        public static void RaiseDamageDealt(Component enemy, Vector3 point, float damage, DamageSource source, bool isCrit)
            => DamageDealt?.Invoke(enemy, point, damage, source, isCrit);

        // Static events survive between Play sessions when "Enter Play Mode Options" skips the domain reload.
        // Clearing them here stops old, destroyed listeners from piling up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            LightningStruck = null;
            LightningJumped = null;
            PoisonApplied = null;
            WrathCursed = null;
            WrathExploded = null;
            WrathCurseRemoved = null;
            CannonExploded = null;
            BurnApplied = null;
            BoltsDislodged = null;
            FireZoneStarted = null;
            Crit = null;
            DamageDealt = null;
        }
    }
}
