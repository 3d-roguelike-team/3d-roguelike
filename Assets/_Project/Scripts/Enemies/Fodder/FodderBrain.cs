namespace Roguelike.Enemies.Fodder
{
    /// <summary>
    /// The Fodder's decision rules, kept free of Unity objects so they can be tested in EditMode.
    /// </summary>
    public static class FodderBrain
    {
        /// <summary>
        /// Picks what an awake Fodder with a target should do next.
        /// Up close it grabs (or holds still while the grab cools down). Outside melee range it stops to shoot when
        /// it can see the player and the shot is ready; otherwise it closes in.
        /// </summary>
        public static FodderState ChooseState(
            float distance,
            float meleeRange,
            float rangedRange,
            bool hasLineOfSight,
            bool meleeReady,
            bool rangedReady)
        {
            if (distance <= meleeRange)
            {
                return meleeReady ? FodderState.MeleeAttack : FodderState.Idle;
            }

            if (distance <= rangedRange && hasLineOfSight && rangedReady)
            {
                return FodderState.RangedAttack;
            }

            return FodderState.Moving;
        }

        /// <summary>DESIGN.md 5.1: shielded only while in the move state.</summary>
        public static bool IsShielded(FodderState state)
        {
            return state == FodderState.Moving;
        }

        public static float IncomingDamageMultiplier(FodderState state, float movingDamageTakenMultiplier)
        {
            return IsShielded(state) ? movingDamageTakenMultiplier : 1f;
        }
    }
}
