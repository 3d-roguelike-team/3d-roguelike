using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat
{
    /// <summary>
    /// Everything an item needs to know about one arrow hitting one enemy.
    /// A piercing arrow produces one of these per enemy it passes through.
    /// </summary>
    public readonly struct ArrowHit
    {
        // The enemy that was hit (its health component).
        public readonly IDamageable Target;

        // The same enemy as a Unity component, so items can find its GameObject and position.
        public readonly Component TargetComponent;

        public readonly Vector3 Point;
        public readonly Vector3 Normal;

        // Final damage this arrow dealt to this enemy, after crits and weakpoints.
        public readonly float Damage;

        public readonly bool IsCrit;

        // 0 for the first enemy the arrow hits, 1 for the second (pierced) enemy, and so on.
        public readonly int PierceIndex;

        public ArrowHit(IDamageable target, Component targetComponent, Vector3 point, Vector3 normal,
            float damage, bool isCrit, int pierceIndex)
        {
            Target = target;
            TargetComponent = targetComponent;
            Point = point;
            Normal = normal;
            Damage = damage;
            IsCrit = isCrit;
            PierceIndex = pierceIndex;
        }
    }
}
