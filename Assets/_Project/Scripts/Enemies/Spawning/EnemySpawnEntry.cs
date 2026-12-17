using System;
using UnityEngine;

namespace Roguelike.Enemies.Spawning
{
    /// <summary>One enemy type a room can roll, with how likely it is and from what difficulty it can appear.</summary>
    [Serializable]
    public sealed class EnemySpawnEntry
    {
        [SerializeField] private EnemyDefinition _definition;

        [Tooltip("Relative chance among the entries allowed at the current difficulty.")]
        [SerializeField, Min(0f)] private float _weight = 1f;

        [Tooltip("Only rolled once difficulty reaches this. Difficulty starts at 1, so 0 or 1 means from the start.")]
        [SerializeField, Min(0f)] private float _minDifficulty;

        public EnemySpawnEntry()
        {
        }

        public EnemySpawnEntry(EnemyDefinition definition, float weight, float minDifficulty)
        {
            _definition = definition;
            _weight = weight;
            _minDifficulty = minDifficulty;
        }

        public EnemyDefinition Definition => _definition;
        public float Weight => _weight;
        public float MinDifficulty => _minDifficulty;
    }
}
