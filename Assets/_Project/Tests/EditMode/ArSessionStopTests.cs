using System.Collections.Generic;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra <see cref="ArSessionFlow.Stop"/>. Việc tắt/bật các component AR nằm ở PlayMode
    /// vì EditMode không chạy Awake và OnDisable.
    /// </summary>
    [TestFixture]
    public class ArSessionStopTests
    {
        // ---------------------------------------------------------------------------
        // ArSessionFlow.Stop — thuần C#, không cần MonoBehaviour
        // ---------------------------------------------------------------------------

        [Test]
        public void Stop_FromNotStarted_NoEventNoChange()
        {
            var flow = new ArSessionFlow();
            int eventCount = 0;
            flow.PhaseChanged += _ => eventCount++;

            flow.Stop();

            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
            Assert.AreEqual(0, eventCount, "Không được phát sự kiện khi đã ở NotStarted");
        }

        [Test]
        public void Stop_FromCheckingSupport_TransitionsToNotStarted()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin(); // → CheckingSupport
            var phases = new List<ArSessionPhase>();
            flow.PhaseChanged += p => phases.Add(p);

            flow.Stop();

            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
            Assert.AreEqual(1, phases.Count, "Chỉ một sự kiện khi chuyển pha");
            Assert.AreEqual(ArSessionPhase.NotStarted, phases[0]);
        }

        [Test]
        public void Stop_FromRunning_TransitionsToNotStartedWithNoReason()
        {
            var flow = ReachRunning();
            var phases = new List<ArSessionPhase>();
            flow.PhaseChanged += p => phases.Add(p);

            flow.Stop();

            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
            Assert.AreEqual(1, phases.Count, "Chỉ một sự kiện khi chuyển pha");
        }

        [Test]
        public void Stop_FromFailed_ResetsReasonAndGoesToNotStarted()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(false, false); // → Failed(DeviceNotSupported)
            var phases = new List<ArSessionPhase>();
            flow.PhaseChanged += p => phases.Add(p);

            flow.Stop();

            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason, "Lý do phải được xoá");
            Assert.AreEqual(1, phases.Count, "Chỉ một sự kiện khi chuyển pha");
        }

        [TestCase(ArSessionPhase.InstallingServices)]
        [TestCase(ArSessionPhase.RequestingCameraPermission)]
        [TestCase(ArSessionPhase.Starting)]
        public void Stop_FromActivePhase_ExactlyOneEvent(ArSessionPhase phase)
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, needsInstall: phase == ArSessionPhase.InstallingServices);
            if (phase == ArSessionPhase.Starting)
                flow.ReportPermission(CameraPermissionResult.Granted);
            Assert.AreEqual(phase, flow.Phase, "Phải tới đúng pha cần thử trước khi dừng");

            int eventCount = 0;
            flow.PhaseChanged += _ => eventCount++;

            flow.Stop();

            Assert.AreEqual(1, eventCount, "Đúng một sự kiện mỗi lần chuyển pha");
            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
        }

        [Test]
        public void Stop_ThenBeginAgain_Works()
        {
            var flow = ReachRunning();

            flow.Stop();
            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);

            bool began = flow.TryBegin();
            Assert.IsTrue(began, "TryBegin phải thành công sau khi Stop");
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void Stop_CalledTwice_SecondCallIsNoOp()
        {
            var flow = ReachRunning();
            flow.Stop();

            int eventCount = 0;
            flow.PhaseChanged += _ => eventCount++;

            flow.Stop(); // lần hai — đã ở NotStarted

            Assert.AreEqual(0, eventCount, "Lần dừng thứ hai không được phát sự kiện");
        }

        [Test]
        public void Stop_PhaseAlreadyUpdated_WhenEventFires()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            ArSessionPhase capturedPhase = ArSessionPhase.Running;
            ArFailureReason capturedReason = ArFailureReason.DeviceNotSupported;

            flow.PhaseChanged += _ =>
            {
                capturedPhase = flow.Phase;
                capturedReason = flow.FailureReason;
            };

            flow.Stop();

            Assert.AreEqual(ArSessionPhase.NotStarted, capturedPhase,
                "Phase phải đã được cập nhật khi sự kiện phát");
            Assert.AreEqual(ArFailureReason.None, capturedReason,
                "FailureReason phải đã được xoá khi sự kiện phát");
        }

        // ---------------------------------------------------------------------------
        // Phương thức tiện ích
        // ---------------------------------------------------------------------------

        private static ArSessionFlow ReachRunning()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Granted);
            flow.ReportRunning();
            return flow;
        }
    }
}
