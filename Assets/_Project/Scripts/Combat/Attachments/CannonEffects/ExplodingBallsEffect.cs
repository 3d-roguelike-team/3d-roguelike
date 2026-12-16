using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Exploding balls (cannon item). A bigger, harder-hitting blast.
    /// Defaults: +1.5 blast radius with one copy, +1 per extra copy.
    /// Blast damage is multiplied by 1.1 per copy, compounding (1.1, 1.21, 1.331 ...).
    /// The bigger blast also dislodges bolts and triggers sins on more enemies, and Envy's spread grows with it.
    /// Knockback is NOT part of this item (that's Hard tip, not built yet).
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_ExplodingBalls", menuName = "Roguelike/Combat/Cannon Effects/Exploding Balls")]
    public class ExplodingBallsEffect : AttachmentEffect
    {
        [Header("Blast radius (Unity units)")]
        [SerializeField] private float _radiusAtOneCopy = 1.5f;
        [SerializeField] private float _radiusPerExtraCopy = 1f;

        [Header("Blast damage")]
        // Multiplied once per copy. 1.1 = +10% per copy, compounding.
        [Min(0f)] [SerializeField] private float _damageMultiplierPerCopy = 1.1f;

        public override void Apply(AttachmentInventory inventory, int stacks)
        {
            CannonGun cannon = inventory.Cannon;
            if (cannon == null)
            {
                return;
            }

            cannon.BonusSplashRadius += Scaled(_radiusAtOneCopy, _radiusPerExtraCopy, stacks);
            cannon.DamageMultiplier *= Mathf.Pow(_damageMultiplierPerCopy, stacks);
        }
    }
}
