using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Ricochet balls (cannon item). After each blast the ball may bounce off what it hit (wall, floor or enemy)
    /// like a mirror and keep flying. Every bounce is a full blast: damage, dislodge, sins and every other cannon
    /// item trigger again. The chance is rolled again for each bounce, and each bounce gets the full range again
    /// (it's treated like a new shot from where it bounced).
    /// Defaults: 30% with one copy, +10% per extra copy, at most 12 bounces per shot.
    /// Leaves the drop pool once the chance reaches 100%.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_RicochetBalls", menuName = "Roguelike/Combat/Cannon Effects/Ricochet Balls")]
    public class RicochetBallsEffect : AttachmentEffect
    {
        [Header("Chance to bounce (0 to 1), rolled for every bounce")]
        [SerializeField] private float _chanceAtOneCopy = 0.3f;
        [SerializeField] private float _chancePerExtraCopy = 0.1f;

        [Header("Hard limit")]
        [Min(0)] [SerializeField] private int _maxBounces = 12;

        public override void Apply(AttachmentInventory inventory, int stacks)
        {
            CannonGun cannon = inventory.Cannon;
            if (cannon == null)
            {
                return;
            }

            cannon.RicochetChance = Mathf.Min(1f, cannon.RicochetChance + Scaled(_chanceAtOneCopy, _chancePerExtraCopy, stacks));
            cannon.MaxRicochets = Mathf.Max(cannon.MaxRicochets, _maxBounces);
        }

        public override bool IsMaxedOut(AttachmentInventory inventory, int stacks)
        {
            return stacks > 0 && Scaled(_chanceAtOneCopy, _chancePerExtraCopy, stacks) >= 1f;
        }
    }
}
