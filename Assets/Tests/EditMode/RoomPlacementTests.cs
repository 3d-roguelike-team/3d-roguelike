using NUnit.Framework;
using Roguelike.Level;
using UnityEngine;

namespace Roguelike.Tests.EditMode
{
    public class RoomPlacementTests
    {
        private const float Tolerance = 1e-4f;

        [TestCase(0f, 0f)]
        [TestCase(44f, 0f)]
        [TestCase(46f, 90f)]
        [TestCase(89.6f, 90f)]
        [TestCase(359.9f, 0f)]
        [TestCase(-90f, 270f)]
        [TestCase(450f, 90f)]
        public void SnapYaw_RoundsToNearestQuarterTurn(float yaw, float expected)
        {
            Assert.AreEqual(expected, RoomPlacement.SnapYaw(yaw), Tolerance);
        }

        [Test]
        public void Align_PutsSocketOnExitFacingBack(
            [Values(0f, 90f, 180f, 270f)] float exitYaw,
            [Values(0, 1, 2)] int socketCase)
        {
            Pose socket = SocketCase(socketCase);
            var exitPosition = new Vector3(5f, 0f, -7f);

            Pose room = RoomPlacement.Align(exitPosition, exitYaw, socket);

            Vector3 socketWorld = room.position + room.rotation * socket.position;
            float socketYaw = RoomPlacement.SnapYaw(room.rotation.eulerAngles.y + socket.rotation.eulerAngles.y);
            Assert.Less(Vector3.Distance(exitPosition, socketWorld), Tolerance);
            Assert.AreEqual(RoomPlacement.SnapYaw(exitYaw + 180f), socketYaw, Tolerance);
        }

        [Test]
        public void ToWorld_SwapsWidthAndDepthOnQuarterTurn()
        {
            var local = new Bounds(new Vector3(0f, 6f, 0f), new Vector3(16f, 12f, 48f));

            Bounds world = RoomPlacement.ToWorld(local, new Pose(new Vector3(10f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f)));

            Assert.AreEqual(48f, world.size.x, Tolerance);
            Assert.AreEqual(12f, world.size.y, Tolerance);
            Assert.AreEqual(16f, world.size.z, Tolerance);
            Assert.Less(Vector3.Distance(new Vector3(10f, 6f, 0f), world.center), Tolerance);
        }

        [Test]
        public void Overlaps_FalseForRoomsJoinedAtADoorway()
        {
            // Two 22 m rooms joined north-to-south share the wall face at z = 11.
            var size = new Vector3(22f, 12f, 22f);
            var a = new Bounds(new Vector3(0f, 6f, 0f), size);
            var b = new Bounds(new Vector3(0f, 6f, 22f), size);

            Assert.IsFalse(RoomPlacement.Overlaps(a, b));
        }

        [Test]
        public void Overlaps_TrueWhenRoomsShareSpace()
        {
            var size = new Vector3(22f, 12f, 22f);
            var a = new Bounds(new Vector3(0f, 6f, 0f), size);
            var b = new Bounds(new Vector3(0f, 6f, 21f), size);

            Assert.IsTrue(RoomPlacement.Overlaps(a, b));
        }

        [Test]
        public void Overlaps_FalseForSeparateRooms()
        {
            var size = new Vector3(22f, 12f, 22f);
            var a = new Bounds(new Vector3(0f, 6f, 0f), size);
            var b = new Bounds(new Vector3(40f, 6f, 0f), size);

            Assert.IsFalse(RoomPlacement.Overlaps(a, b));
        }

        // Sockets as the greybox rooms have them: south, east and west walls.
        private static Pose SocketCase(int index)
        {
            switch (index)
            {
                case 0: return new Pose(new Vector3(0f, 0f, -28f), Quaternion.Euler(0f, 180f, 0f));
                case 1: return new Pose(new Vector3(22f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
                default: return new Pose(new Vector3(-32f, 0f, 0f), Quaternion.Euler(0f, 270f, 0f));
            }
        }
    }
}
