using Roguelike.Core;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// One item, as a data asset. Make one per item with
    /// Create > Roguelike > Combat > Attachment Definition.
    ///
    /// An item can do two kinds of things, and can do both at once:
    ///   1. Stat modifiers: simple number changes like +10% fire rate. Each copy you hold adds them again.
    ///   2. Effects: small behavior assets (lightning, poison, pierce, ...) for anything that isn't just a number.
    /// </summary>
    [CreateAssetMenu(fileName = "Attachment", menuName = "Roguelike/Combat/Attachment Definition")]
    public class AttachmentDefinition : ScriptableObject
    {
        [Header("Identity")]
        // Stable ID used by saves and unlocks. Never rename it once the item ships.
        [SerializeField] private string _id = "attachment_id";
        [SerializeField] private string _displayName = "New Item";
        [TextArea] [SerializeField] private string _description;
        [SerializeField] private AttachmentRarity _rarity = AttachmentRarity.Common;
        [SerializeField] private Sprite _icon;

        // Whether this item is in the drop pool from the very first run (for meta-progression later).
        [SerializeField] private bool _unlockedByDefault = true;

        [Header("Weapon")]
        // Which weapon this item works with. Crossbow (the default) keeps every existing item crossbow-only,
        // so Golden string never speeds up the cannon. Set the sins to Both so cannon hits trigger them early.
        [SerializeField] private ItemWeapon _weapon = ItemWeapon.Crossbow;

        [Header("Stacking")]
        // 0 = no limit. Promise ring would use 1.
        [Min(0)] [SerializeField] private int _maxStacks;

        [Header("What it does")]
        // Applied once per copy held. Example: FireRate, PercentAdd, 0.1 = +10% per Golden string.
        [SerializeField] private StatModifier[] _modifiersPerStack = new StatModifier[0];

        // Behaviors beyond plain stats. Most items have zero or one.
        [SerializeField] private AttachmentEffect[] _effects = new AttachmentEffect[0];

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public AttachmentRarity Rarity => _rarity;
        public Sprite Icon => _icon;
        public bool UnlockedByDefault => _unlockedByDefault;
        public ItemWeapon Weapon => _weapon;
        public int MaxStacks => _maxStacks;
        public StatModifier[] ModifiersPerStack => _modifiersPerStack;
        public AttachmentEffect[] Effects => _effects;
    }
}
