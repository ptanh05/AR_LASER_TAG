using ARLaserTag.UI;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Kiểm tra góc của vạch chỉ hướng bị bắn: 0 là phía trước, âm là bên phải (quay theo chiều kim đồng hồ).</summary>
    [TestFixture]
    public class DamageOverlayTests
    {
        private static readonly Vector3 k_Eye = new Vector3(2f, 1.5f, -1f);
        private Transform _viewer;

        [SetUp]
        public void CreateViewer()
        {
            _viewer = new GameObject("Viewer").transform;
            _viewer.position = k_Eye;
        }

        [TearDown]
        public void DestroyViewer() => Object.DestroyImmediate(_viewer.gameObject);

        [TestCase(0f, 0f, 0f)]
        [TestCase(0f, 90f, -90f)]
        [TestCase(0f, -90f, 90f)]
        [TestCase(0f, 180f, 180f)]
        [TestCase(90f, 90f, 0f)]
        [TestCase(200f, 170f, 30f)]
        public void Angle_FollowsWhereThePlayerLooks(float viewerYaw, float sourceYaw, float expected)
        {
            _viewer.rotation = Quaternion.Euler(20f, viewerYaw, 15f);
            AssertAngle(expected, Source(sourceYaw));
        }

        [TestCase(90f)]
        [TestCase(-90f)]
        public void Angle_StillWorks_WhenPhonePointsStraightDownOrUp(float pitch)
        {
            _viewer.rotation = Quaternion.Euler(0f, 40f, 0f) * Quaternion.Euler(pitch, 0f, 0f);
            AssertAngle(-90f, Source(130f));
        }

        [Test]
        public void SourceRightAboveThePlayer_PointsAhead() => AssertAngle(0f, k_Eye + Vector3.up);

        // Độ cao của kẻ bắn không được làm lệch vạch.
        private static Vector3 Source(float yaw) => k_Eye + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 3f + Vector3.up;

        private void AssertAngle(float expected, Vector3 source) =>
            Assert.AreEqual(0f, Mathf.DeltaAngle(expected, DamageOverlay.ArcAngle(_viewer, source)), 0.1f);
    }
}
