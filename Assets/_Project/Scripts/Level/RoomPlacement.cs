using UnityEngine;

namespace Roguelike.Level
{
    /// <summary>
    /// Pure math for joining rooms: where a room goes so one of its doorways meets an open exit,
    /// and whether two rooms' spaces overlap. No scene access, so it can be unit tested.
    /// </summary>
    public static class RoomPlacement
    {
        /// <summary>
        /// Rooms that only share a wall face (every joined pair does) must not count as overlapping,
        /// so each box is shrunk by this much on every side before testing.
        /// </summary>
        public const float OverlapTolerance = 0.1f;

        /// <summary>Rounds a yaw to the nearest quarter turn, in [0, 360). Rooms only ever turn in 90 degree steps.</summary>
        public static float SnapYaw(float yaw)
        {
            return Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);
        }

        /// <summary>A doorway's position and yaw relative to its room's root.</summary>
        public static Pose LocalPose(Room room, DoorwaySocket socket)
        {
            Transform root = room.transform;
            Quaternion inverse = Quaternion.Inverse(root.rotation);
            Vector3 position = inverse * (socket.Position - root.position);
            float yaw = SnapYaw(socket.transform.eulerAngles.y - root.eulerAngles.y);
            return new Pose(position, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>
        /// Where to put a room so that its doorway at <paramref name="socketLocal"/> sits on the exit
        /// at <paramref name="exitPosition"/>, facing back the way the exit faces.
        /// </summary>
        public static Pose Align(Vector3 exitPosition, float exitYaw, Pose socketLocal)
        {
            float yaw = SnapYaw(exitYaw + 180f - socketLocal.rotation.eulerAngles.y);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            return new Pose(exitPosition - rotation * socketLocal.position, rotation);
        }

        /// <summary>World-space box around <paramref name="local"/> once the room is placed at <paramref name="pose"/>.</summary>
        public static Bounds ToWorld(Bounds local, Pose pose)
        {
            Vector3 extents = local.extents;
            Vector3 x = pose.rotation * Vector3.right;
            Vector3 y = pose.rotation * Vector3.up;
            Vector3 z = pose.rotation * Vector3.forward;
            var worldExtents = new Vector3(
                Mathf.Abs(x.x) * extents.x + Mathf.Abs(y.x) * extents.y + Mathf.Abs(z.x) * extents.z,
                Mathf.Abs(x.y) * extents.x + Mathf.Abs(y.y) * extents.y + Mathf.Abs(z.y) * extents.z,
                Mathf.Abs(x.z) * extents.x + Mathf.Abs(y.z) * extents.y + Mathf.Abs(z.z) * extents.z);
            return new Bounds(pose.position + pose.rotation * local.center, worldExtents * 2f);
        }

        /// <summary>True if the two boxes share space, ignoring touching faces (see <see cref="OverlapTolerance"/>).</summary>
        public static bool Overlaps(Bounds a, Bounds b)
        {
            Vector3 shrink = Vector3.one * (OverlapTolerance * 2f);
            a.size -= shrink;
            b.size -= shrink;
            return a.Intersects(b);
        }
    }
}
