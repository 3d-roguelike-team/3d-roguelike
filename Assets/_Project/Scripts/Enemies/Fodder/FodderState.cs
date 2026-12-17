namespace Roguelike.Enemies.Fodder
{
    public enum FodderState
    {
        /// <summary>Placed in a room ahead of the player, standing still until woken (ADR 0004).</summary>
        Asleep,

        /// <summary>Awake but standing still: no target yet, or in melee range waiting on the melee cooldown.</summary>
        Idle,

        /// <summary>Pathing toward the player. The only shielded state.</summary>
        Moving,

        /// <summary>Stopped and winding up the grab.</summary>
        MeleeAttack,

        /// <summary>Stopped and winding up a projectile shot.</summary>
        RangedAttack,

        Dead
    }
}
