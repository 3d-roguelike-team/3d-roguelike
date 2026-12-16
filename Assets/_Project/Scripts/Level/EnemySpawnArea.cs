using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// A rectangle in a room prefab where enemies may be placed (ADR 0004). When the room is generated, random
    /// points are picked inside it and snapped onto the room's NavMesh, so enemies stand somewhere new every time.
    /// Lay it flat on the floor (or along a slope); cover, platforms and walls are avoided automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawnArea : MonoBehaviour
    {
        [Tooltip("Width (X) and length (Z) of the area in meters, centered on this object.")]
        [SerializeField] private Vector2 _size = new Vector2(20f, 20f);

        /// <summary>A uniformly random point in the area, in world space, on the area's plane.</summary>
        public Vector3 RandomPoint(System.Random random)
        {
            var local = new Vector3(
                ((float)random.NextDouble() - 0.5f) * _size.x,
                0f,
                ((float)random.NextDouble() - 0.5f) * _size.y);
            return transform.TransformPoint(local);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.9f, 0.2f, 0.2f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_size.x, 0.05f, _size.y));
        }
    }
}
