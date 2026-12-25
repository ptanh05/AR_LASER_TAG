using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra ArenaFrame: chuyển đổi hai chiều tại nhiều góc xoay và gốc tọa độ khác không,
    /// HorizontalYaw với marker nghiêng và thẳng đứng, tilt không làm nghiêng sân.
    /// </summary>
    [TestFixture]
    public class ArenaFrameTests
    {
        const float k_Eps = 1e-4f;

        // ---------------------------------------------------------------------------
        // Nguồn dữ liệu: góc xoay từ -180 đến 180, bước 15°
        // ---------------------------------------------------------------------------

        static float[] Yaws()
        {
            var list = new float[24];
            for (int i = 0; i < 24; i++)
                list[i] = -180f + i * 15f;
            return list;
        }

        // ---------------------------------------------------------------------------
        // WorldToArena / ArenaToWorld – điểm tại gốc tọa độ bằng không
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArena_ThenArenaToWorld_Roundtrip_AtOrigin([ValueSource(nameof(Yaws))] float yaw)
        {
            var frame = new ArenaFrame(Vector3.zero, yaw);
            var world = new Vector3(1.5f, 2f, -3f);
            var arena = frame.WorldToArena(world);
            var back = frame.ArenaToWorld(arena);
            Assert.That(back.x, Is.EqualTo(world.x).Within(k_Eps),
                $"Tọa độ X sau khứ hồi phải bằng gốc, góc {yaw}°");
            Assert.That(back.y, Is.EqualTo(world.y).Within(k_Eps),
                $"Tọa độ Y sau khứ hồi phải bằng gốc, góc {yaw}°");
            Assert.That(back.z, Is.EqualTo(world.z).Within(k_Eps),
                $"Tọa độ Z sau khứ hồi phải bằng gốc, góc {yaw}°");
        }

        // ---------------------------------------------------------------------------
        // WorldToArena / ArenaToWorld – gốc tọa độ khác không
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArena_ThenArenaToWorld_Roundtrip_NonZeroOrigin(
            [ValueSource(nameof(Yaws))] float yaw)
        {
            var origin = new Vector3(10f, 1.5f, -7f);
            var frame = new ArenaFrame(origin, yaw);
            var world = new Vector3(-2f, 3f, 5f);
            var arena = frame.WorldToArena(world);
            var back = frame.ArenaToWorld(arena);
            Assert.That(back.x, Is.EqualTo(world.x).Within(k_Eps),
                $"Tọa độ X sau khứ hồi phải bằng gốc, gốc={origin}, góc={yaw}°");
            Assert.That(back.y, Is.EqualTo(world.y).Within(k_Eps),
                $"Tọa độ Y sau khứ hồi phải bằng gốc, gốc={origin}, góc={yaw}°");
            Assert.That(back.z, Is.EqualTo(world.z).Within(k_Eps),
                $"Tọa độ Z sau khứ hồi phải bằng gốc, gốc={origin}, góc={yaw}°");
        }

        // ---------------------------------------------------------------------------
        // ArenaToWorld đặt gốc sân đúng vị trí
        // ---------------------------------------------------------------------------

        [Test]
        public void ArenaToWorld_ArenaOrigin_ReturnsWorldOrigin([ValueSource(nameof(Yaws))] float yaw)
        {
            var origin = new Vector3(3f, 1.5f, -4f);
            var frame = new ArenaFrame(origin, yaw);
            var worldOfArenaOrigin = frame.ArenaToWorld(Vector3.zero);
            Assert.That(worldOfArenaOrigin.x, Is.EqualTo(origin.x).Within(k_Eps),
                "Gốc sân phải trùng với gốc thế giới được chỉ định");
            Assert.That(worldOfArenaOrigin.y, Is.EqualTo(origin.y).Within(k_Eps),
                "Gốc sân phải trùng với gốc thế giới được chỉ định");
            Assert.That(worldOfArenaOrigin.z, Is.EqualTo(origin.z).Within(k_Eps),
                "Gốc sân phải trùng với gốc thế giới được chỉ định");
        }

        // ---------------------------------------------------------------------------
        // WorldToArena – chiều thẳng đứng không bị ảnh hưởng bởi xoay ngang
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArena_YComponent_IsHeightAboveOrigin([ValueSource(nameof(Yaws))] float yaw)
        {
            var frame = new ArenaFrame(new Vector3(2f, 1.5f, -3f), yaw);
            var world = new Vector3(0f, 5f, 0f);
            var arena = frame.WorldToArena(world);
            Assert.That(arena.y, Is.EqualTo(3.5f).Within(k_Eps),
                $"Độ cao trong sân phải tính từ gốc sân và không đổi khi xoay ngang {yaw}°");
        }

        // ---------------------------------------------------------------------------
        // Direction roundtrip
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArenaDirection_ThenArenaToWorldDirection_Roundtrip(
            [ValueSource(nameof(Yaws))] float yaw)
        {
            var frame = new ArenaFrame(new Vector3(5f, 2f, -3f), yaw);
            var worldDir = new Vector3(0.6f, 0f, 0.8f).normalized;
            var arenaDir = frame.WorldToArenaDirection(worldDir);
            var back = frame.ArenaToWorldDirection(arenaDir);
            Assert.That(back.x, Is.EqualTo(worldDir.x).Within(k_Eps),
                $"Hướng X sau khứ hồi phải bằng gốc, góc {yaw}°");
            Assert.That(back.z, Is.EqualTo(worldDir.z).Within(k_Eps),
                $"Hướng Z sau khứ hồi phải bằng gốc, góc {yaw}°");
        }

        // ---------------------------------------------------------------------------
        // Pose roundtrip
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArena_Pose_ThenArenaToWorld_Roundtrip([ValueSource(nameof(Yaws))] float yaw)
        {
            var frame = new ArenaFrame(new Vector3(-1f, 2f, 3f), yaw);
            var worldPose = new Pose(new Vector3(4f, 1f, -2f), Quaternion.Euler(10f, 30f, 5f));
            var arenaPose = frame.WorldToArena(worldPose);
            var back = frame.ArenaToWorld(arenaPose);

            Assert.That(back.position.x, Is.EqualTo(worldPose.position.x).Within(k_Eps),
                "Vị trí X của Pose sau khứ hồi phải bằng gốc");
            Assert.That(back.position.z, Is.EqualTo(worldPose.position.z).Within(k_Eps),
                "Vị trí Z của Pose sau khứ hồi phải bằng gốc");

            // So sánh góc xoay qua forward vector
            var fwd = worldPose.rotation * Vector3.forward;
            var fwdBack = back.rotation * Vector3.forward;
            Assert.That(fwdBack.x, Is.EqualTo(fwd.x).Within(k_Eps),
                "Hướng forward của Pose sau khứ hồi phải bằng gốc");
            Assert.That(fwdBack.z, Is.EqualTo(fwd.z).Within(k_Eps),
                "Hướng forward Z của Pose sau khứ hồi phải bằng gốc");
        }

        // ---------------------------------------------------------------------------
        // HorizontalYaw – góc ngang tại mỗi hướng cơ bản
        // ---------------------------------------------------------------------------

        [Test]
        public void HorizontalYaw_Identity_IsZero()
        {
            float yaw = ArenaFrame.HorizontalYaw(Quaternion.identity);
            Assert.That(yaw, Is.EqualTo(0f).Within(k_Eps),
                "HorizontalYaw của identity phải là 0°");
        }

        [Test]
        public void HorizontalYaw_YawRotation_MatchesAngle([ValueSource(nameof(Yaws))] float expectedYaw)
        {
            var rot = Quaternion.AngleAxis(expectedYaw, Vector3.up);
            float yaw = ArenaFrame.HorizontalYaw(rot);
            float delta = Mathf.DeltaAngle(yaw, expectedYaw);
            Assert.That(Mathf.Abs(delta), Is.EqualTo(0f).Within(k_Eps),
                $"HorizontalYaw phải trả về {expectedYaw}° cho góc xoay tương ứng");
        }

        // ---------------------------------------------------------------------------
        // HorizontalYaw – marker nghiêng: tilt không ảnh hưởng đến yaw
        // ---------------------------------------------------------------------------

        [Test]
        public void HorizontalYaw_TiltedMarker_SameAsFlat()
        {
            // Xoay ngang 45° rồi nghiêng 30° quanh X: góc ngang vẫn phải là 45°
            var rot = Quaternion.Euler(30f, 45f, 0f);
            float yaw = ArenaFrame.HorizontalYaw(rot);
            Assert.That(yaw, Is.EqualTo(45f).Within(0.01f),
                "Marker nghiêng không làm thay đổi góc xoay ngang");
        }

        [Test]
        public void HorizontalYaw_TiltedManyAngles_YawUnchanged()
        {
            foreach (float tilt in new[] { 15f, 30f, 45f, 60f, 75f })
            {
                var rot = Quaternion.Euler(tilt, 90f, 0f);
                float yaw = ArenaFrame.HorizontalYaw(rot);
                Assert.That(yaw, Is.EqualTo(90f).Within(0.1f),
                    $"Marker nghiêng {tilt}° không được thay đổi góc xoay ngang 90°");
            }
        }

        // ---------------------------------------------------------------------------
        // HorizontalYaw – forward thẳng đứng (mặt marker chỉ lên/xuống)
        // ---------------------------------------------------------------------------

        [Test]
        public void HorizontalYaw_ForwardStraightUp_ReturnsValidAngle()
        {
            // Euler(-90, 0, 0): forward chỉ thẳng lên
            var rot = Quaternion.Euler(-90f, 0f, 0f);
            float yaw = ArenaFrame.HorizontalYaw(rot);
            Assert.IsFalse(float.IsNaN(yaw), "HorizontalYaw không được là NaN khi forward thẳng lên");
            Assert.That(yaw, Is.EqualTo(0f).Within(k_Eps),
                "Khi forward thẳng lên và up là (0,0,-1), góc ngang phải là 0°");
        }

        [Test]
        public void HorizontalYaw_ForwardStraightDown_ReturnsValidAngle()
        {
            // Euler(90, 0, 0): forward chỉ thẳng xuống
            var rot = Quaternion.Euler(90f, 0f, 0f);
            float yaw = ArenaFrame.HorizontalYaw(rot);
            Assert.IsFalse(float.IsNaN(yaw), "HorizontalYaw không được là NaN khi forward thẳng xuống");
            Assert.That(yaw, Is.EqualTo(0f).Within(k_Eps),
                "Khi forward thẳng xuống và up là (0,0,1), góc ngang phải là 0°");
        }

        [Test]
        public void HorizontalYaw_ForwardStraightUp_WithYaw45_Returns45()
        {
            // Euler(-90, 45, 0): forward thẳng lên nhưng có xoay 45° quanh Y
            var rot = Quaternion.Euler(-90f, 45f, 0f);
            float yaw = ArenaFrame.HorizontalYaw(rot);
            Assert.That(yaw, Is.EqualTo(45f).Within(0.01f),
                "Khi forward thẳng lên với yaw=45°, góc ngang phải là 45° (tính từ chiều lên)");
        }

        // ---------------------------------------------------------------------------
        // FromPose – sân không bị nghiêng theo marker nghiêng
        // ---------------------------------------------------------------------------

        [Test]
        public void FromPose_TiltedPose_ArenaIsHorizontal()
        {
            // Pose marker nghiêng 30° và xoay 60°
            var pose = new Pose(new Vector3(1f, 0.5f, 2f), Quaternion.Euler(30f, 60f, 15f));
            var frame = ArenaFrame.FromPose(pose);

            // Sân chỉ có yaw, không có tilt: vector +X sân phải nằm ngang
            var arenaX = frame.ArenaToWorldDirection(Vector3.right);
            Assert.That(arenaX.y, Is.EqualTo(0f).Within(k_Eps),
                "Trục X sân phải nằm ngang (Y=0) dù marker nghiêng");

            var arenaZ = frame.ArenaToWorldDirection(Vector3.forward);
            Assert.That(arenaZ.y, Is.EqualTo(0f).Within(k_Eps),
                "Trục Z sân phải nằm ngang (Y=0) dù marker nghiêng");
        }

        [Test]
        public void FromPose_YawMatchesHorizontalYaw()
        {
            var pose = new Pose(new Vector3(2f, 0f, 1f), Quaternion.Euler(20f, 75f, 10f));
            var frame = ArenaFrame.FromPose(pose);
            float expected = ArenaFrame.HorizontalYaw(pose.rotation);
            Assert.That(frame.YawDegrees, Is.EqualTo(expected).Within(k_Eps),
                "YawDegrees của frame phải bằng HorizontalYaw của pose rotation");
        }

        [Test]
        public void FromPose_OriginMatchesPosePosition()
        {
            var pos = new Vector3(5f, 1.2f, -3f);
            var frame = ArenaFrame.FromPose(new Pose(pos, Quaternion.identity));
            Assert.That(frame.Origin.x, Is.EqualTo(pos.x).Within(k_Eps), "Origin.x phải bằng pose.position.x");
            Assert.That(frame.Origin.y, Is.EqualTo(pos.y).Within(k_Eps), "Origin.y phải bằng pose.position.y");
            Assert.That(frame.Origin.z, Is.EqualTo(pos.z).Within(k_Eps), "Origin.z phải bằng pose.position.z");
        }

        // ---------------------------------------------------------------------------
        // Điểm cố định trong sân theo anchor di chuyển
        // ---------------------------------------------------------------------------

        [Test]
        public void WorldToArena_PointFixedRelativeToAnchor_SameArenaCoords_WhenAnchorMoves()
        {
            // Anchor ban đầu tại (0,0,0), yaw=0
            var frame1 = new ArenaFrame(Vector3.zero, 0f);
            // Điểm cố định trong sân tại (3, 0, 0)
            var arenaPoint = new Vector3(3f, 0f, 0f);
            // Tọa độ thế giới ban đầu của điểm đó
            var worldPoint1 = frame1.ArenaToWorld(arenaPoint);

            // Anchor di chuyển: tịnh tiến (1, 0, 0) và xoay 30°
            var frame2 = new ArenaFrame(new Vector3(1f, 0f, 0f), 30f);
            // Điểm trong thế giới cũng di chuyển theo anchor
            // (3, 0, 0) sân trong frame mới = ArenaToWorld của frame2
            var worldPoint2 = frame2.ArenaToWorld(arenaPoint);

            // Chuyển mỗi worldPoint trở lại sân dùng frame tương ứng
            var back1 = frame1.WorldToArena(worldPoint1);
            var back2 = frame2.WorldToArena(worldPoint2);

            Assert.That(back1.x, Is.EqualTo(arenaPoint.x).Within(k_Eps),
                "Khứ hồi frame1: X phải bằng tọa độ sân gốc");
            Assert.That(back2.x, Is.EqualTo(arenaPoint.x).Within(k_Eps),
                "Khứ hồi frame2 sau khi anchor di chuyển: X phải bằng tọa độ sân gốc");
            Assert.That(back2.z, Is.EqualTo(arenaPoint.z).Within(k_Eps),
                "Khứ hồi frame2 sau khi anchor di chuyển: Z phải bằng tọa độ sân gốc");
        }

        // ---------------------------------------------------------------------------
        // Identity
        // ---------------------------------------------------------------------------

        [Test]
        public void Identity_WorldToArena_IsIdentityTransform()
        {
            var frame = ArenaFrame.Identity;
            var p = new Vector3(1f, 2f, 3f);
            var arena = frame.WorldToArena(p);
            Assert.That(arena.x, Is.EqualTo(p.x).Within(k_Eps), "Identity: X phải không đổi");
            Assert.That(arena.y, Is.EqualTo(p.y).Within(k_Eps), "Identity: Y phải không đổi");
            Assert.That(arena.z, Is.EqualTo(p.z).Within(k_Eps), "Identity: Z phải không đổi");
        }
    }
}
