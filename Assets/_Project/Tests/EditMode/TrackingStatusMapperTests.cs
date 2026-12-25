using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Kiểm tra TrackingStatusMapper với toàn bộ tổ hợp ARSessionState x NotTrackingReason.</summary>
    [TestFixture]
    public class TrackingStatusMapperTests
    {
        // ---------------------------------------------------------------------------
        // SessionTracking → Good (mọi lý do đều cho ra Good)
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase(NotTrackingReason.None)]
        [TestCase(NotTrackingReason.Initializing)]
        [TestCase(NotTrackingReason.Relocalizing)]
        [TestCase(NotTrackingReason.InsufficientLight)]
        [TestCase(NotTrackingReason.InsufficientFeatures)]
        [TestCase(NotTrackingReason.ExcessiveMotion)]
        [TestCase(NotTrackingReason.Unsupported)]
        [TestCase(NotTrackingReason.CameraUnavailable)]
        public void SessionTracking_AnyReason_ReturnsGood(NotTrackingReason reason)
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionTracking, reason);
            Assert.AreEqual(TrackingStatus.Good, result);
        }

        // ---------------------------------------------------------------------------
        // SessionInitializing → Lost với ánh xạ lý do
        // ---------------------------------------------------------------------------

        [Test]
        public void SessionInitializing_ReasonNone_ReturnsLostInitializing()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.None);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.Initializing), result);
        }

        [Test]
        public void SessionInitializing_ReasonInitializing_ReturnsLostInitializing()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.Initializing);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.Initializing), result);
        }

        [Test]
        public void SessionInitializing_ReasonRelocalizing_ReturnsLostRelocalizing()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.Relocalizing);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.Relocalizing), result);
        }

        [Test]
        public void SessionInitializing_ReasonInsufficientLight_ReturnsLostInsufficientLight()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.InsufficientLight);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.InsufficientLight), result);
        }

        [Test]
        public void SessionInitializing_ReasonInsufficientFeatures_ReturnsLostInsufficientFeatures()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.InsufficientFeatures);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures), result);
        }

        [Test]
        public void SessionInitializing_ReasonExcessiveMotion_ReturnsLostExcessiveMotion()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.ExcessiveMotion);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.ExcessiveMotion), result);
        }

        [Test]
        public void SessionInitializing_ReasonUnsupported_ReturnsLostUnknown()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.Unsupported);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.Unknown), result);
        }

        [Test]
        public void SessionInitializing_ReasonCameraUnavailable_ReturnsLostCameraUnavailable()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.CameraUnavailable);
            Assert.AreEqual(TrackingStatus.Lost(TrackingIssue.CameraUnavailable), result);
        }

        // ---------------------------------------------------------------------------
        // Mọi trạng thái còn lại → NotAvailable (toàn bộ lý do)
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase(ARSessionState.None, NotTrackingReason.None)]
        [TestCase(ARSessionState.None, NotTrackingReason.Initializing)]
        [TestCase(ARSessionState.Unsupported, NotTrackingReason.None)]
        [TestCase(ARSessionState.Unsupported, NotTrackingReason.Unsupported)]
        [TestCase(ARSessionState.CheckingAvailability, NotTrackingReason.None)]
        [TestCase(ARSessionState.CheckingAvailability, NotTrackingReason.Initializing)]
        [TestCase(ARSessionState.NeedsInstall, NotTrackingReason.None)]
        [TestCase(ARSessionState.NeedsInstall, NotTrackingReason.InsufficientFeatures)]
        [TestCase(ARSessionState.Installing, NotTrackingReason.None)]
        [TestCase(ARSessionState.Installing, NotTrackingReason.Relocalizing)]
        [TestCase(ARSessionState.Ready, NotTrackingReason.None)]
        [TestCase(ARSessionState.Ready, NotTrackingReason.ExcessiveMotion)]
        public void OtherStates_AnyReason_ReturnsNotAvailable(ARSessionState state, NotTrackingReason reason)
        {
            var result = TrackingStatusMapper.Map(state, reason);
            Assert.AreEqual(TrackingStatus.NotAvailable, result);
        }

        // ---------------------------------------------------------------------------
        // Kiểm tra chất lượng (Quality) và vấn đề (Issue) trực tiếp
        // ---------------------------------------------------------------------------

        [Test]
        public void SessionTracking_QualityIsGood()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionTracking, NotTrackingReason.None);
            Assert.AreEqual(TrackingQuality.Good, result.Quality);
        }

        [Test]
        public void SessionInitializing_QualityIsLost()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.SessionInitializing, NotTrackingReason.None);
            Assert.AreEqual(TrackingQuality.Lost, result.Quality);
        }

        [Test]
        public void None_QualityIsNotAvailable()
        {
            var result = TrackingStatusMapper.Map(ARSessionState.None, NotTrackingReason.None);
            Assert.AreEqual(TrackingQuality.NotAvailable, result.Quality);
        }
    }
}
