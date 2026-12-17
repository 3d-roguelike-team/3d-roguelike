using System.Collections;
using System.Collections.Generic;
using Roguelike.Core;
using Roguelike.Core.Events;
using UnityEngine;

namespace Roguelike.Enemies.Spawning
{
    /// <summary>
    /// Fills rooms with enemies (ADR 0004). When Level raises <see cref="RoomPrepared"/> for a room one step ahead,
    /// this spawns its group at the given spots, asleep, scaled by the current difficulty, and parented to the room so
    /// they're removed with it. On <see cref="RoomEntered"/> it wakes that group, and when the last one dies it raises
    /// <see cref="RoomCleared"/>. A fight room that ends up with no enemies clears as soon as it's entered.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private EnemySpawnTable _table;

        private sealed class Group
        {
            public int RoomIndex;
            public Transform Room;
            public bool IsAwake;
            public readonly List<EnemyHealth> Alive = new List<EnemyHealth>();
        }

        private readonly List<Group> _groups = new List<Group>();
        private readonly List<Vector3> _spots = new List<Vector3>();
        private readonly List<IWakeable> _wakeables = new List<IWakeable>();

        private void OnEnable()
        {
            EventBus<RoomPrepared>.Subscribe(OnRoomPrepared);
            EventBus<RoomEntered>.Subscribe(OnRoomEntered);
        }

        private void OnDisable()
        {
            EventBus<RoomPrepared>.Unsubscribe(OnRoomPrepared);
            EventBus<RoomEntered>.Unsubscribe(OnRoomEntered);
            StopAllCoroutines();
        }

        private void OnRoomPrepared(RoomPrepared prepared)
        {
            if (prepared.Kind == RoomKind.Shop || prepared.Room == null)
            {
                return;
            }

            // Every fight room gets a group, even an empty one, so it still clears when entered.
            var group = new Group { RoomIndex = prepared.RoomIndex, Room = prepared.Room };
            _groups.Add(group);

            if (_table == null)
            {
                Debug.LogError("EnemySpawner has no Enemy Spawn Table, so rooms spawn empty.", this);
                return;
            }

            var random = new System.Random(prepared.Seed);
            float difficulty = CurrentDifficulty();

            if (prepared.Kind == RoomKind.Boss && prepared.HasBossSpawn && _table.Boss != null)
            {
                SpawnEnemy(_table.Boss, prepared.BossSpawn, random, difficulty, group);
                return;
            }

            _spots.Clear();
            if (prepared.SpawnPoints != null)
            {
                _spots.AddRange(prepared.SpawnPoints);
            }

            Shuffle(_spots, random);

            int count = SpawnPlanner.EnemyCount(
                _table.MinEnemies,
                _table.MaxEnemies,
                _table.ExtraEnemiesPerDifficulty,
                difficulty,
                _spots.Count,
                random);

            for (int i = 0; i < count; i++)
            {
                EnemySpawnEntry entry = SpawnPlanner.PickEntry(_table.Entries, difficulty, random.NextDouble());
                if (entry == null || entry.Definition == null)
                {
                    continue;
                }

                SpawnEnemy(entry.Definition, _spots[i], random, difficulty, group);
            }
        }

        private void SpawnEnemy(EnemyDefinition definition, Vector3 position, System.Random random, float difficulty, Group group)
        {
            if (definition.Prefab == null)
            {
                Debug.LogWarning($"EnemySpawner: {definition.name} has no Prefab, so it was skipped.", definition);
                return;
            }

            var rotation = Quaternion.Euler(0f, (float)(random.NextDouble() * 360.0), 0f);
            GameObject enemy = Instantiate(definition.Prefab, position, rotation, group.Room);

            if (!enemy.TryGetComponent(out EnemyHealth health))
            {
                Debug.LogError($"EnemySpawner: {definition.Prefab.name} has no EnemyHealth on its root, so it was removed.", definition.Prefab);
                Destroy(enemy);
                return;
            }

            ApplyDifficulty(health, difficulty);

            enemy.GetComponents(_wakeables);
            foreach (IWakeable wakeable in _wakeables)
            {
                wakeable.Sleep();
            }

            health.Died += () => OnEnemyDied(group, health);
            group.Alive.Add(health);
        }

        private void ApplyDifficulty(EnemyHealth health, float difficulty)
        {
            AddScaling(health.Stats, StatType.MaxHealth, _table.HealthPerDifficulty, difficulty);
            AddScaling(health.Stats, StatType.Damage, _table.DamagePerDifficulty, difficulty);
            AddScaling(health.Stats, StatType.MoveSpeed, _table.SpeedPerDifficulty, difficulty);

            // A higher max health only counts if the enemy starts full.
            health.HealToFull();
        }

        private void AddScaling(StatBlock stats, StatType stat, float perDifficulty, float difficulty)
        {
            float bonus = SpawnPlanner.StatMultiplier(perDifficulty, difficulty) - 1f;
            if (bonus > 0f)
            {
                stats.AddModifier(new StatModifier(stat, ModifierKind.PercentMult, bonus), this);
            }
        }

        private void OnRoomEntered(RoomEntered entered)
        {
            StartCoroutine(WakeNextFrame(entered.RoomIndex));
        }

        private IEnumerator WakeNextFrame(int roomIndex)
        {
            // Level destroys the branches not taken in the same frame it raises RoomEntered, and Destroy only lands at
            // the end of the frame. Rooms on those branches share this index, so waiting one frame leaves only the
            // room the player actually walked into. Otherwise an empty sibling could clear the real room early.
            yield return null;

            _groups.RemoveAll(group => group.Room == null);

            for (int i = _groups.Count - 1; i >= 0; i--)
            {
                Group group = _groups[i];
                if (group.RoomIndex != roomIndex || group.IsAwake)
                {
                    continue;
                }

                group.IsAwake = true;
                group.Alive.RemoveAll(health => health == null);

                foreach (EnemyHealth health in group.Alive)
                {
                    health.GetComponents(_wakeables);
                    foreach (IWakeable wakeable in _wakeables)
                    {
                        wakeable.Wake();
                    }
                }

                if (group.Alive.Count == 0)
                {
                    ClearGroup(group);
                }
            }
        }

        private void OnEnemyDied(Group group, EnemyHealth health)
        {
            group.Alive.Remove(health);

            // Enemies killed before the room is entered (through an open door) are counted when it wakes.
            if (group.IsAwake && group.Alive.Count == 0)
            {
                ClearGroup(group);
            }
        }

        private void ClearGroup(Group group)
        {
            if (!_groups.Remove(group))
            {
                return;
            }

            EventBus<RoomCleared>.Raise(new RoomCleared(group.RoomIndex));
        }

        private static float CurrentDifficulty()
        {
            // Run doesn't register a provider yet; difficulty 1 means no scaling.
            return Services.TryGet(out IDifficultyProvider provider) ? provider.Current : 1f;
        }

        private static void Shuffle(List<Vector3> list, System.Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
