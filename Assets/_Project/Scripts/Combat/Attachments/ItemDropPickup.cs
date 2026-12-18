using UnityEngine;

namespace Roguelike.Combat.Attachments
{
    /// <summary>Spins and bobs a dropped item until the player walks over it.</summary>
    public class ItemDropPickup : MonoBehaviour
    {
        private ItemDropOnKill _owner;
        private Vector3 _start;

        public AttachmentDefinition Item { get; private set; }

        public void Init(ItemDropOnKill owner, AttachmentDefinition item)
        {
            _owner = owner;
            Item = item;
            _start = transform.position;
        }

        private void Update()
        {
            transform.Rotate(0f, 120f * Time.deltaTime, 0f);
            transform.position = _start + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.15f);

            if (_owner != null && _owner.TryCollect(this))
            {
                Destroy(gameObject);
            }
        }
    }
}
