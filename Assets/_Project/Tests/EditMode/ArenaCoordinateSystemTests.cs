using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra ArenaCoordinateSystem: SetOrigin, SetReliable, Clear,
    /// IsAnchorTracking, Frame được tính lại mỗi lần truy cập.
    /// </summary>
    [TestFixture]
    public class ArenaCoordinateSystemTests
    {
        const float k_Eps = 1e-4f;

        ArenaCoordinateSystem _sys;

        [SetUp]
        public void SetUp() => _sys = new ArenaCoordinateSystem();

        // ---------------------------------------------------------------------------
        // SetOrigin – null
        // ---------------------------------------------------------------------------

        [Test]
        public void SetOrigin_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _sys.SetOrigin(null),
                "SetOrigin(null) phải ném ArgumentNullException");
        }

        // ---------------------------------------------------------------------------
        // SetOrigin – hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void SetOrigin_Valid_SetsHasOriginTrue()
        {
            var anchor = new FakeArenaAnchor { WorldPose = new Pose(Vector3.zero, Quaternion.identity) };
            _sys.SetOrigin(anchor);
            Assert.IsTrue(_sys.HasOrigin, "HasOrigin phải là true sau SetOrigin");
        }

        [Test]
        public void SetOrigin_Valid_SetsIsReliableTrue()
        {
            var anchor = new FakeArenaAnchor();
            _sys.SetOrigin(anchor);
            Assert.IsTrue(_sys.IsReliable, "IsReliable phải là true ngay sau SetOrigin");
        }

        // ---------------------------------------------------------------------------
        // SetOrigin – thay anchor: anchor cũ bị Remove nếu khác
        // ---------------------------------------------------------------------------

        [Test]
        public void SetOrigin_ReplacesAnchor_RemovesOldAnchor()
        {
            var old = new FakeArenaAnchor();
            var newAnchor = new FakeArenaAnchor();
            _sys.SetOrigin(old);
            _sys.SetOrigin(newAnchor);
            Assert.AreEqual(1, old.RemoveCallCount,
                "Anchor cũ phải bị Remove khi thay bằng anchor mới");
        }

        [Test]
        public void SetOrigin_SameAnchorTwice_DoesNotRemove()
        {
            var anchor = new FakeArenaAnchor();
            _sys.SetOrigin(anchor);
            _sys.SetOrigin(anchor);
            Assert.AreEqual(0, anchor.RemoveCallCount,
                "Đặt cùng anchor hai lần không được gọi Remove");
        }

        // ---------------------------------------------------------------------------
        // SetReliable
        // ---------------------------------------------------------------------------

        [Test]
        public void SetReliable_WithoutOrigin_StaysFalse()
        {
            _sys.SetReliable(true);
            Assert.IsFalse(_sys.IsReliable,
                "SetReliable(true) khi chưa có gốc sân phải bị bỏ qua");
        }

        [Test]
        public void SetReliable_False_AfterSetOrigin_SetsIsReliableFalse()
        {
            _sys.SetOrigin(new FakeArenaAnchor());
            _sys.SetReliable(false);
            Assert.IsFalse(_sys.IsReliable,
                "SetReliable(false) sau SetOrigin phải đặt IsReliable = false");
        }

        [Test]
        public void SetReliable_True_AfterSetReliableFalse_SetsTrue()
        {
            _sys.SetOrigin(new FakeArenaAnchor());
            _sys.SetReliable(false);
            _sys.SetReliable(true);
            Assert.IsTrue(_sys.IsReliable,
                "SetReliable(true) sau false phải đặt lại IsReliable = true");
        }

        // ---------------------------------------------------------------------------
        // Clear
        // ---------------------------------------------------------------------------

        [Test]
        public void Clear_RemovesAnchor_ClearsFlags()
        {
            var anchor = new FakeArenaAnchor();
            _sys.SetOrigin(anchor);
            _sys.Clear();
            Assert.IsFalse(_sys.HasOrigin, "HasOrigin phải là false sau Clear");
            Assert.IsFalse(_sys.IsReliable, "IsReliable phải là false sau Clear");
            Assert.AreEqual(1, anchor.RemoveCallCount, "Anchor phải bị Remove khi Clear");
        }

        [Test]
        public void Clear_WhenNoOrigin_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _sys.Clear(),
                "Clear khi chưa có gốc sân không được ném ngoại lệ");
        }

        // ---------------------------------------------------------------------------
        // IsAnchorTracking
        // ---------------------------------------------------------------------------

        [Test]
        public void IsAnchorTracking_WhenNoOrigin_IsFalse()
        {
            Assert.IsFalse(_sys.IsAnchorTracking,
                "IsAnchorTracking phải false khi chưa có gốc sân");
        }

        [Test]
        public void IsAnchorTracking_FollowsAnchorIsTracking()
        {
            var anchor = new FakeArenaAnchor { IsTracking = true };
            _sys.SetOrigin(anchor);
            Assert.IsTrue(_sys.IsAnchorTracking,
                "IsAnchorTracking phải phản ánh IsTracking của anchor (true)");

            anchor.IsTracking = false;
            Assert.IsFalse(_sys.IsAnchorTracking,
                "IsAnchorTracking phải phản ánh IsTracking của anchor (false)");
        }

        [Test]
        public void IsAnchorTracking_AfterClear_IsFalse()
        {
            _sys.SetOrigin(new FakeArenaAnchor { IsTracking = true });
            _sys.Clear();
            Assert.IsFalse(_sys.IsAnchorTracking,
                "IsAnchorTracking phải false sau Clear");
        }

        // ---------------------------------------------------------------------------
        // Frame – Identity khi chưa có gốc sân
        // ---------------------------------------------------------------------------

        [Test]
        public void Frame_WhenNoOrigin_IsIdentity()
        {
            var frame = _sys.Frame;
            Assert.That(frame.Origin.x, Is.EqualTo(0f).Within(k_Eps),
                "Frame.Origin phải là zero khi chưa có gốc sân");
            Assert.That(frame.YawDegrees, Is.EqualTo(0f).Within(k_Eps),
                "Frame.YawDegrees phải là 0 khi chưa có gốc sân");
        }

        // ---------------------------------------------------------------------------
        // Frame – tính lại từ anchor.WorldPose mỗi lần truy cập
        // ---------------------------------------------------------------------------

        [Test]
        public void Frame_ReflectsAnchorWorldPose()
        {
            var anchor = new FakeArenaAnchor
            {
                WorldPose = new Pose(new Vector3(5f, 1f, -3f), Quaternion.AngleAxis(45f, Vector3.up))
            };
            _sys.SetOrigin(anchor);

            var frame = _sys.Frame;
            Assert.That(frame.Origin.x, Is.EqualTo(5f).Within(k_Eps),
                "Frame.Origin.x phải bằng anchor.WorldPose.position.x");
            Assert.That(frame.YawDegrees, Is.EqualTo(45f).Within(0.01f),
                "Frame.YawDegrees phải bằng HorizontalYaw của anchor.rotation");
        }

        [Test]
        public void Frame_RecomputedEachAccess_WhenAnchorMoves()
        {
            var anchor = new FakeArenaAnchor
            {
                WorldPose = new Pose(Vector3.zero, Quaternion.identity)
            };
            _sys.SetOrigin(anchor);

            var frame1 = _sys.Frame;
            Assert.That(frame1.Origin.x, Is.EqualTo(0f).Within(k_Eps));

            // Anchor di chuyển (mô phỏng AR chỉnh lại tọa độ thế giới)
            anchor.WorldPose = new Pose(new Vector3(2f, 0f, 0f), Quaternion.AngleAxis(30f, Vector3.up));
            var frame2 = _sys.Frame;

            Assert.That(frame2.Origin.x, Is.EqualTo(2f).Within(k_Eps),
                "Frame phải được tính lại từ anchor.WorldPose mới khi anchor di chuyển");
            Assert.That(frame2.YawDegrees, Is.EqualTo(30f).Within(0.01f),
                "Frame.YawDegrees phải phản ánh góc mới của anchor");
        }

        [Test]
        public void Frame_PointFixedRelativeToAnchor_SameArenaCoords_WhenAnchorDrifts()
        {
            // Điểm vật lý cố định tại sân (3, 0, 0)
            var anchor = new FakeArenaAnchor
            {
                WorldPose = new Pose(Vector3.zero, Quaternion.identity)
            };
            _sys.SetOrigin(anchor);

            // Tọa độ sân của điểm: (3, 0, 0)
            var arenaPoint = new Vector3(3f, 0f, 0f);

            // Tọa độ thế giới của điểm trong frame ban đầu
            var worldPoint1 = _sys.Frame.ArenaToWorld(arenaPoint);
            var backArena1 = _sys.Frame.WorldToArena(worldPoint1);

            Assert.That(backArena1.x, Is.EqualTo(arenaPoint.x).Within(k_Eps),
                "Khứ hồi trước khi anchor di chuyển: X phải bằng gốc");

            // AR chỉnh lại tọa độ: anchor di chuyển 1m, điểm vật lý di chuyển theo 1m
            anchor.WorldPose = new Pose(new Vector3(1f, 0f, 0f), Quaternion.identity);
            // worldPoint của điểm vật lý cũng tăng 1m
            var worldPoint2 = worldPoint1 + new Vector3(1f, 0f, 0f);

            var backArena2 = _sys.Frame.WorldToArena(worldPoint2);

            Assert.That(backArena2.x, Is.EqualTo(arenaPoint.x).Within(k_Eps),
                "Sau khi anchor di chuyển, điểm cố định trong sân vẫn có cùng tọa độ sân");
        }

        // ---------------------------------------------------------------------------
        // HasOrigin / IsReliable ban đầu
        // ---------------------------------------------------------------------------

        [Test]
        public void InitialState_HasOriginFalse_IsReliableFalse()
        {
            Assert.IsFalse(_sys.HasOrigin, "HasOrigin phải false ban đầu");
            Assert.IsFalse(_sys.IsReliable, "IsReliable phải false ban đầu");
        }
    }
}
