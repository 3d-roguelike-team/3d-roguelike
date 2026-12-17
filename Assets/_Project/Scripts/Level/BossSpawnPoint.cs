using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>Marks where the boss stands in a boss room (ADR 0004). Put it on the floor near the center.</summary>
    [DisallowMultipleComponent]
    public sealed class BossSpawnPoint : MonoBehaviour
    {
        /// <summary>The spot on the floor in world space.</summary>
        public Vector3 Position => transform.position;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 1.5f, 1.5f);
        }
    }
}
