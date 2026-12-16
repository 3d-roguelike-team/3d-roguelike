using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// High caliber arrows (Rare). Each copy lets arrows pass through one more enemy.
    /// Walls still stop arrows.
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_Pierce", menuName = "Roguelike/Combat/Effects/Pierce (High Caliber)")]
    public class PierceEffect : AttachmentEffect
    {
        [Min(0)] [SerializeField] private int _extraEnemiesPerStack = 1;

        public override void Apply(AttachmentInventory inventory, int stacks)
        {
            inventory.Crossbow.Modifiers.ExtraPierce += _extraEnemiesPerStack * stacks;
        }
    }
}
