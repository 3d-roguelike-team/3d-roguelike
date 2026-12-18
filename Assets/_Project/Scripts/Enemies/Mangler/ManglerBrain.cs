namespace Roguelike.Enemies.Mangler
{
    /// <summary>
    /// The Mangler's decision rules and orb patterns, kept free of Unity objects so they can be tested in EditMode.
    /// </summary>
    public static class ManglerBrain
    {
        /// <summary>
        /// Picks what an awake Mangler with a target should do next.
        /// It keeps moving until its attack is ready. Then, in phase 2, it fires a ring on a roll under
        /// <paramref name="ringChance"/>. Otherwise it fires a volley if it can see the player in range.
        /// In phase 2 a hidden player gets a ring instead, to flush them out; in phase 1 it keeps moving.
        /// </summary>
        /// <param name="ringRoll">A random number from 0 to 1, rolled once per decision.</param>
        public static ManglerState ChooseState(
            float distance,
            float volleyRange,
            bool hasLineOfSight,
            bool attackReady,
            bool phaseTwo,
            float ringRoll,
            float ringChance)
        {
            if (!attackReady)
            {
                return ManglerState.Moving;
            }

            if (phaseTwo && ringRoll < ringChance)
            {
                return ManglerState.Ring;
            }

            if (hasLineOfSight && distance <= volleyRange)
            {
                return ManglerState.Volley;
            }

            return phaseTwo ? ManglerState.Ring : ManglerState.Moving;
        }

        /// <summary>Phase 2 starts once health is at or below the given fraction of max.</summary>
        public static bool IsPhaseTwo(float currentHealth, float maxHealth, float phaseTwoHealthFraction)
        {
            return maxHealth > 0f && currentHealth <= maxHealth * phaseTwoHealthFraction;
        }

        /// <summary>Shielded only while moving, the same rule as the Fodder (DESIGN.md 5.1).</summary>
        public static bool IsShielded(ManglerState state)
        {
            return state == ManglerState.Moving;
        }

        public static float IncomingDamageMultiplier(ManglerState state, float movingDamageTakenMultiplier)
        {
            return IsShielded(state) ? movingDamageTakenMultiplier : 1f;
        }

        /// <summary>
        /// Horizontal angle (degrees) of volley orb <paramref name="index"/> relative to the aim direction.
        /// Orbs are spread evenly from -spread/2 to +spread/2; a single orb flies straight.
        /// </summary>
        public static float FanAngle(int index, int count, float spread)
        {
            if (count <= 1)
            {
                return 0f;
            }

            return -spread * 0.5f + spread * index / (count - 1);
        }

        /// <summary>Horizontal angle (degrees) of ring orb <paramref name="index"/>, spread evenly around a full circle.</summary>
        public static float RingAngle(int index, int count)
        {
            return count <= 0 ? 0f : 360f * index / count;
        }
    }
}
