using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Roguelike.Level
{
    /// <summary>
    /// Picks random enemy spawn spots in a room when it's generated (ADR 0004): random points in the room's
    /// spawn areas, snapped onto its NavMesh and kept clear of walls, cover, doorways and each other.
    /// </summary>
    public static class SpawnSpotPicker
    {
        // A candidate further than this from the NavMesh is under a platform or off the floor.
        private const float SnapDistance = 1.5f;

        // A candidate that moved further than this sideways when snapped was inside cover or a pillar.
        private const float MaxSideways = 0.5f;

        // Tries per spot wanted before giving up, so a cramped room can't stall generation.
        private const int TriesPerSpot = 30;

        /// <summary>Fills <paramref name="results"/> with up to <c>MaxSpawnsPerRoom</c> spots, in world space.</summary>
        public static void Pick(Room room, RoomGeneratorDefinition settings, System.Random random, List<Vector3> results)
        {
            results.Clear();
            IReadOnlyList<EnemySpawnArea> areas = room.SpawnAreas;
            if (areas.Count == 0)
            {
                return;
            }

            int wanted = settings.MaxSpawnsPerRoom;
            for (int attempt = 0; attempt < wanted * TriesPerSpot && results.Count < wanted; attempt++)
            {
                EnemySpawnArea area = areas[random.Next(areas.Count)];
                if (area == null)
                {
                    continue;
                }

                Vector3 candidate = area.RandomPoint(random);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit onMesh, SnapDistance, NavMesh.AllAreas)
                    || FlatDistance(onMesh.position, candidate) > MaxSideways)
                {
                    continue;
                }

                if (!NavMesh.FindClosestEdge(onMesh.position, out NavMeshHit edge, NavMesh.AllAreas)
                    || edge.distance < settings.SpawnEdgeClearance)
                {
                    continue;
                }

                if (IsNearDoorway(room, onMesh.position, settings.SpawnDoorClearance)
                    || IsNearAny(results, onMesh.position, settings.SpawnSpacing))
                {
                    continue;
                }

                results.Add(onMesh.position);
            }
        }

        private static bool IsNearDoorway(Room room, Vector3 point, float distance)
        {
            foreach (DoorwaySocket doorway in room.Doorways)
            {
                if (doorway != null && FlatDistance(doorway.Position, point) < distance)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNearAny(List<Vector3> spots, Vector3 point, float distance)
        {
            foreach (Vector3 spot in spots)
            {
                if (FlatDistance(spot, point) < distance)
                {
                    return true;
                }
            }

            return false;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
