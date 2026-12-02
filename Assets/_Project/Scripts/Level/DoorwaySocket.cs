using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Marks a doorway on a room prefab. Place it at the bottom-center of the opening, on the outer face of
    /// the wall, with its blue (forward) axis pointing out of the room. The generator joins two rooms by
    /// putting one room's socket on top of another's, facing the opposite way.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DoorwaySocket : MonoBehaviour
    {
        [Tooltip("Width of the opening in meters. Doorways only join doorways of the same size.")]
        [SerializeField, Min(0.1f)] private float _width = 3f;
        [Tooltip("Height of the opening in meters.")]
        [SerializeField, Min(0.1f)] private float _height = 4f;

        [Tooltip("The generator never uses this doorway as the way into its room, only as a way out. For one-way rooms, like the bottom of a downhill ramp.")]
        [SerializeField] private bool _exitOnly;

        public float Width => _width;
        public float Height => _height;
        public bool ExitOnly => _exitOnly;

        /// <summary>Bottom-center of the opening in world space.</summary>
        public Vector3 Position => transform.position;

        /// <summary>Direction out of the room, in world space.</summary>
        public Vector3 Facing => transform.forward;

        private void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            // Opening outline: green, or orange for exit-only doorways.
            Gizmos.color = _exitOnly ? new Color(1f, 0.55f, 0.1f) : new Color(0.2f, 0.9f, 0.3f);
            Gizmos.DrawWireCube(new Vector3(0f, _height * 0.5f, 0f), new Vector3(_width, _height, 0.05f));

            // Arrow pointing out of the room.
            const float Lift = 0.1f;
            const float Length = 1.5f;
            const float Head = 0.4f;
            var tip = new Vector3(0f, Lift, Length);
            Gizmos.DrawLine(new Vector3(0f, Lift, 0f), tip);
            Gizmos.DrawLine(tip, tip + new Vector3(-Head, 0f, -Head));
            Gizmos.DrawLine(tip, tip + new Vector3(Head, 0f, -Head));
        }
    }
}
