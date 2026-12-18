using System.Collections.Generic;
using UnityEngine;

namespace Roguelike.Enemies.Spawning
{
    /// <summary>
    /// What spawns in a room and how difficulty changes it (DESIGN.md 6.3). The difficulty formula itself is still
    /// open (DESIGN.md open question 4), so every number here is a placeholder for balancing.
    /// "Per difficulty" means per point above 1, the starting difficulty.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemySpawnTable", menuName = "Roguelike/Enemies/Enemy Spawn Table")]
    public class EnemySpawnTable : ScriptableObject
    {
        [Header("Group size")]
        [Tooltip("Fewest enemies in a combat room at difficulty 1.")]
        [SerializeField, Min(0)] private int _minEnemies = 3;

        [Tooltip("Most enemies in a combat room at difficulty 1.")]
        [SerializeField, Min(0)] private int _maxEnemies = 6;

        [Tooltip("Extra enemies per point of difficulty. Never more than the room has spawn spots.")]
        [SerializeField, Min(0f)] private float _extraEnemiesPerDifficulty = 1f;

        [Header("Enemy types")]
        [SerializeField] private EnemySpawnEntry[] _entries = new EnemySpawnEntry[0];

        [Header("Boss")]
        [Tooltip("Spawned alone at the boss spot in boss rooms. Until there is one, boss rooms get a normal group.")]
        [SerializeField] private EnemyDefinition _boss;

        [Header("Stat scaling (per point of difficulty)")]
        [SerializeField, Min(0f)] private float _healthPerDifficulty = 0.25f;
        [SerializeField, Min(0f)] private float _damagePerDifficulty = 0.15f;
        [SerializeField, Min(0f)] private float _speedPerDifficulty = 0.05f;

        public int MinEnemies => _minEnemies;
        public int MaxEnemies => _maxEnemies;
        public float ExtraEnemiesPerDifficulty => _extraEnemiesPerDifficulty;
        public IReadOnlyList<EnemySpawnEntry> Entries => _entries;
        public EnemyDefinition Boss => _boss;
        public float HealthPerDifficulty => _healthPerDifficulty;
        public float DamagePerDifficulty => _damagePerDifficulty;
        public float SpeedPerDifficulty => _speedPerDifficulty;

        private void OnValidate()
        {
            _maxEnemies = Mathf.Max(_minEnemies, _maxEnemies);
        }
    }
}
