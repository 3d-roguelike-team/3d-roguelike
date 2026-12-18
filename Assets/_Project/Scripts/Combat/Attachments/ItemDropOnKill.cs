using System.Collections.Generic;
using Roguelike.Core;
using Roguelike.Core.Events;
using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>
    /// Local test helper: every enemy kill has a chance to drop a random item pickup.
    /// Walk over the pickup to add the item to the player's AttachmentInventory.
    /// </summary>
    public class ItemDropOnKill : MonoBehaviour
    {
        [Tooltip("Chance (0 to 1) that a killed enemy drops an item.")]
        [SerializeField, Range(0f, 1f)] private float _dropChance = 0.25f;

        [Tooltip("Items that can drop. Ones the player can't hold more of are skipped.")]
        [SerializeField] private List<AttachmentDefinition> _itemPool = new List<AttachmentDefinition>();

        [Tooltip("How close the player must get to grab a pickup.")]
        [SerializeField] private float _pickupRadius = 1.6f;

        private AttachmentInventory _inventory;
        private string _message;
        private float _messageUntil;

        private void OnEnable()
        {
            EventBus<EnemyKilled>.Subscribe(OnEnemyKilled);
        }

        private void OnDisable()
        {
            EventBus<EnemyKilled>.Unsubscribe(OnEnemyKilled);
        }

        private AttachmentInventory Inventory
        {
            get
            {
                if (_inventory == null)
                {
                    _inventory = FindAnyObjectByType<AttachmentInventory>();
                }

                return _inventory;
            }
        }

        private void OnEnemyKilled(EnemyKilled e)
        {
            if (Random.value >= _dropChance)
            {
                return;
            }

            AttachmentDefinition item = PickItem();
            if (item != null)
            {
                SpawnPickup(item, e.Position);
            }
        }

        private AttachmentDefinition PickItem()
        {
            var options = new List<AttachmentDefinition>();
            foreach (AttachmentDefinition item in _itemPool)
            {
                if (item != null && (Inventory == null || Inventory.CanStillDrop(item)))
                {
                    options.Add(item);
                }
            }

            return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
        }

        private void SpawnPickup(AttachmentDefinition item, Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ItemPickup_" + item.DisplayName;
            Destroy(go.GetComponent<Collider>());
            go.transform.position = position + Vector3.up * 0.8f;
            go.transform.localScale = Vector3.one * 0.45f;

            Color color = item.Rarity switch
            {
                AttachmentRarity.Rare => new Color(1f, 0.55f, 0.1f),
                AttachmentRarity.Uncommon => new Color(0.3f, 0.6f, 1f),
                _ => new Color(0.85f, 0.85f, 0.85f),
            };
            go.GetComponent<Renderer>().material.color = color;

            var pickup = go.AddComponent<ItemDropPickup>();
            pickup.Init(this, item);
        }

        internal bool TryCollect(ItemDropPickup pickup)
        {
            AttachmentInventory inventory = Inventory;
            if (inventory == null)
            {
                return false;
            }

            Vector3 player = inventory.transform.root.position;
            Vector3 offset = pickup.transform.position - player;
            offset.y = Mathf.Max(0f, Mathf.Abs(offset.y) - 1f);
            if (offset.magnitude > _pickupRadius)
            {
                return false;
            }

            if (inventory.Add(pickup.Item))
            {
                _message = "Picked up " + pickup.Item.DisplayName + " (x" + inventory.GetStacks(pickup.Item) + ")";
                _messageUntil = Time.time + 2.5f;
                Debug.Log("[ItemDrop] " + _message);
            }

            return true;
        }

        private void OnGUI()
        {
            DrawHeldItems();

            if (Time.time > _messageUntil || string.IsNullOrEmpty(_message))
            {
                return;
            }

            var style = new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.7f, Screen.width, 40), _message, style);
        }

        // Top-right list of every item held and how many copies.
        private void DrawHeldItems()
        {
            AttachmentInventory inventory = Inventory;
            if (inventory == null)
            {
                return;
            }

            var text = new System.Text.StringBuilder();
            int total = 0;
            foreach (AttachmentDefinition item in _itemPool)
            {
                int stacks = item != null ? inventory.GetStacks(item) : 0;
                if (stacks > 0)
                {
                    text.Append(item.DisplayName).Append("  x").Append(stacks).Append('\n');
                    total += stacks;
                }
            }

            string body = "Items held: " + total + "\n" + text;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.UpperLeft };
            Vector2 size = style.CalcSize(new GUIContent(body));
            GUI.Box(new Rect(Screen.width - size.x - 20, 20, size.x, size.y), body, style);
        }
    }
}
