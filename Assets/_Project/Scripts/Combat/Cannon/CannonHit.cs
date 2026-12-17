using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// Everything an item needs to know about one cannonball hitting one enemy.
    /// One cannonball produces one of these for the enemy it hit directly AND one for every enemy in the blast.
    /// Cannon hits never count as bolts: they don't add to an enemy's stuck-arrow count.
    /// </summary>
    public readonly struct CannonHit
    {
        // The enemy that was hit (its health component).
        public readonly IDamageable Target;

        // The same enemy as a Unity component, so items can find its GameObject and position.
        public readonly Component TargetComponent;

        // Where the cannonball burst (the center of the blast), not the enemy's position.
        public readonly Vector3 BlastCenter;

        // Final damage the blast dealt to this enemy, after crits. The same base for every enemy in the blast.
        public readonly float Damage;

        public readonly bool IsCrit;

        // True for the enemy the ball actually struck. Damage is the same either way; this is only info for items.
        public readonly bool IsDirectHit;

        // How many crossbow bolts were stuck in this enemy when the cannon hit it.
        // The future sins use this: Greed / Lust / Pride roll at (per-shot chance x bolts stuck).
        public readonly int StuckBolts;

        public CannonHit(IDamageable target, Component targetComponent, Vector3 blastCenter, float damage,
            bool isCrit, bool isDirectHit, int stuckBolts)
        {
            Target = target;
            TargetComponent = targetComponent;
            BlastCenter = blastCenter;
            Damage = damage;
            IsCrit = isCrit;
            IsDirectHit = isDirectHit;
            StuckBolts = stuckBolts;
        }
    }
}
