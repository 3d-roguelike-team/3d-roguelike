using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Root component of every room prefab. Lists the room's doorways and the space it takes up,
    /// so the generator can line rooms up without overlapping them (ADR 0003). A trigger covering
    /// that space reports when something walks in.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Room : MonoBehaviour
    {
        [Tooltip("Every doorway in this room. Filled in automatically from child DoorwaySockets when the prefab is edited.")]
        [SerializeField] private DoorwaySocket[] _doorways = Array.Empty<DoorwaySocket>();

        [Tooltip("The space this room takes up, relative to the room's root. Used to stop rooms overlapping and as the enter trigger. Should cover the walls, not the doorway sockets sticking out.")]
        [SerializeField] private Bounds _localBounds = new Bounds(new Vector3(0f, 2.5f, 0f), new Vector3(22f, 5f, 22f));

        public IReadOnlyList<DoorwaySocket> Doorways => _doorways;
        public Bounds LocalBounds => _localBounds;

        /// <summary>Raised when a collider enters this room's bounds. Listeners decide who counts.</summary>
        public event Action<Room, Collider> Entered;

        private void Awake()
        {
            // The bounds are the single source of truth; the trigger always matches them.
            var trigger = GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = _localBounds.center;
            trigger.size = _localBounds.size;
        }

        private void OnTriggerEnter(Collider other)
        {
            Entered?.Invoke(this, other);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Editor-only: keeps the list in sync with the prefab so nobody has to drag sockets in by hand.
            _doorways = GetComponentsInChildren<DoorwaySocket>(true);
        }
#endif

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.3f, 0.6f, 1f);
            Gizmos.DrawWireCube(_localBounds.center, _localBounds.size);
        }
    }
}
