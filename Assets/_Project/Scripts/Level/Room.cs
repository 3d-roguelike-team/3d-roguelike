using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Root component of every room prefab. Lists the room's doorways, where enemies may spawn, and the space it takes up,
    /// so the generator can line rooms up without overlapping them (ADR 0003). A trigger covering
    /// that space reports when something walks in.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Room : MonoBehaviour
    {
        [Tooltip("Every doorway in this room. Filled in automatically from child DoorwaySockets when the prefab is edited.")]
        [SerializeField] private DoorwaySocket[] _doorways = Array.Empty<DoorwaySocket>();

        [Tooltip("Where enemies may be placed. Filled in automatically from child EnemySpawnAreas when the prefab is edited. Rooms without one get no enemies.")]
        [SerializeField] private EnemySpawnArea[] _spawnAreas = Array.Empty<EnemySpawnArea>();

        [Tooltip("Boss rooms only: where the boss stands. Filled in automatically from a child BossSpawnPoint.")]
        [SerializeField] private BossSpawnPoint _bossSpawn;

        [Tooltip("The space this room takes up, relative to the room's root. Used to stop rooms overlapping and as the enter trigger. Should cover the walls, not the doorway sockets sticking out.")]
        [SerializeField] private Bounds _localBounds = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(20f, 16f, 20f));

        [Tooltip("How far inside the walls the enter trigger starts, in meters, so the door behind only closes once the player is clear of the doorway.")]
        [SerializeField, Min(0f)] private float _triggerInset = 2.5f;

        public IReadOnlyList<DoorwaySocket> Doorways => _doorways;
        public IReadOnlyList<EnemySpawnArea> SpawnAreas => _spawnAreas;

        /// <summary>Where the boss stands, or null in rooms without a boss.</summary>
        public BossSpawnPoint BossSpawn => _bossSpawn;
        public Bounds LocalBounds => _localBounds;

        /// <summary>True once the room's fight is over and its exits may open.</summary>
        public bool IsCleared { get; private set; }

        /// <summary>Raised when a collider enters this room's trigger. Listeners decide who counts.</summary>
        public event Action<Room, Collider> Entered;

        /// <summary>Raised once, when the room is marked cleared.</summary>
        public event Action<Room> Cleared;

        private void Awake()
        {
            // The bounds are the single source of truth; the trigger always matches them, pulled in from the walls.
            var trigger = GetComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = _localBounds.center;
            Vector3 size = _localBounds.size;
            size.x = Mathf.Max(0.1f, size.x - _triggerInset * 2f);
            size.z = Mathf.Max(0.1f, size.z - _triggerInset * 2f);
            trigger.size = size;
        }

        /// <summary>Marks the room cleared, once. Whatever runs the room's fight calls this.</summary>
        public void MarkCleared()
        {
            if (IsCleared)
            {
                return;
            }

            IsCleared = true;
            Cleared?.Invoke(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            Entered?.Invoke(this, other);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Editor-only: keeps the lists in sync with the prefab so nobody has to drag markers in by hand.
            _doorways = GetComponentsInChildren<DoorwaySocket>(true);
            _spawnAreas = GetComponentsInChildren<EnemySpawnArea>(true);
            _bossSpawn = GetComponentInChildren<BossSpawnPoint>(true);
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
