using System;
using System.Collections.Generic;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra ArSessionFlow: happy path, mọi lỗi, thử lại sau mỗi lỗi,
    /// bỏ qua lời gọi sai giai đoạn, thứ tự sự kiện, thuộc tính đã được cập nhật
    /// khi sự kiện phát, và tái nhập (handler gọi TryRetry).
    /// </summary>
    [TestFixture]
    public class ArSessionFlowTests
    {
        // ---------------------------------------------------------------------------
        // Happy path – không cài đặt dịch vụ
        // ---------------------------------------------------------------------------

        [Test]
        public void HappyPath_NoInstall_ReachesRunning()
        {
            var flow = new ArSessionFlow();
            Assert.IsTrue(flow.TryBegin());
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);

            flow.ReportSupport(true, false);
            Assert.AreEqual(ArSessionPhase.RequestingCameraPermission, flow.Phase);

            flow.ReportPermission(CameraPermissionResult.Granted);
            Assert.AreEqual(ArSessionPhase.Starting, flow.Phase);

            flow.ReportRunning();
            Assert.AreEqual(ArSessionPhase.Running, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // Happy path – có cài đặt dịch vụ
        // ---------------------------------------------------------------------------

        [Test]
        public void HappyPath_WithInstall_ReachesRunning()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, true);
            Assert.AreEqual(ArSessionPhase.InstallingServices, flow.Phase);

            flow.ReportInstallResult(true);
            Assert.AreEqual(ArSessionPhase.RequestingCameraPermission, flow.Phase);

            flow.ReportPermission(CameraPermissionResult.Granted);
            flow.ReportRunning();
            Assert.AreEqual(ArSessionPhase.Running, flow.Phase);
        }

        // ---------------------------------------------------------------------------
        // TryBegin
        // ---------------------------------------------------------------------------

        [Test]
        public void TryBegin_WhenNotStarted_ReturnsTrueAndSetsPhase()
        {
            var flow = new ArSessionFlow();
            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
            bool result = flow.TryBegin();
            Assert.IsTrue(result);
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void TryBegin_WhenAlreadyStarted_ReturnsFalse()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            bool second = flow.TryBegin();
            Assert.IsFalse(second);
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void TryBegin_WhenRunning_ReturnsFalse()
        {
            var flow = ReachRunning();
            bool result = flow.TryBegin();
            Assert.IsFalse(result);
            Assert.AreEqual(ArSessionPhase.Running, flow.Phase);
        }

        // ---------------------------------------------------------------------------
        // TryRetry
        // ---------------------------------------------------------------------------

        [Test]
        public void TryRetry_WhenFailed_ReturnsTrueAndResetsPhase()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(false, false); // → Failed
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);

            bool result = flow.TryRetry();
            Assert.IsTrue(result);
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        [Test]
        public void TryRetry_WhenNotFailed_ReturnsFalse()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            bool result = flow.TryRetry();
            Assert.IsFalse(result);
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void TryRetry_WhenNotStarted_ReturnsFalse()
        {
            var flow = new ArSessionFlow();
            bool result = flow.TryRetry();
            Assert.IsFalse(result);
        }

        // ---------------------------------------------------------------------------
        // Mọi lỗi
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportSupport_DeviceNotSupported_FailsCorrectly()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(false, false);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.DeviceNotSupported, flow.FailureReason);
        }

        [Test]
        public void ReportInstallResult_Failed_FailsCorrectly()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, true);
            flow.ReportInstallResult(false);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.ServicesInstallFailed, flow.FailureReason);
        }

        [Test]
        public void ReportPermission_Denied_FailsCorrectly()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Denied);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.CameraPermissionDenied, flow.FailureReason);
        }

        [Test]
        public void ReportPermission_Blocked_FailsCorrectly()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Blocked);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.CameraPermissionBlocked, flow.FailureReason);
        }

        [Test]
        public void ReportFailure_FromStarting_FailsWithReason()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Granted); // → Starting
            flow.ReportFailure(ArFailureReason.Unknown);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.Unknown, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // Thử lại sau mỗi lỗi
        // ---------------------------------------------------------------------------

        [Test]
        public void Retry_AfterDeviceNotSupported_RestartsFlow()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(false, false);
            flow.TryRetry();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        [Test]
        public void Retry_AfterServicesInstallFailed_RestartsFlow()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, true);
            flow.ReportInstallResult(false);
            flow.TryRetry();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        [Test]
        public void Retry_AfterCameraPermissionDenied_RestartsFlow()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Denied);
            flow.TryRetry();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        [Test]
        public void Retry_AfterCameraPermissionBlocked_RestartsFlow()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Blocked);
            flow.TryRetry();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void Retry_AfterUnknownFailure_RestartsFlow()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportFailure(ArFailureReason.Unknown);
            flow.TryRetry();
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // Lời gọi bị bỏ qua khi sai giai đoạn
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportSupport_InNotStarted_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.ReportSupport(true, false); // sai giai đoạn
            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
        }

        [Test]
        public void ReportSupport_InRunning_IsIgnored()
        {
            var flow = ReachRunning();
            flow.ReportSupport(false, false);
            Assert.AreEqual(ArSessionPhase.Running, flow.Phase);
        }

        [Test]
        public void ReportInstallResult_InCheckingSupport_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportInstallResult(true); // sai giai đoạn
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void ReportPermission_InCheckingSupport_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportPermission(CameraPermissionResult.Granted); // sai giai đoạn
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void ReportRunning_InCheckingSupport_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportRunning(); // sai giai đoạn
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
        }

        [Test]
        public void ReportFailure_InNotStarted_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.ReportFailure(ArFailureReason.Unknown);
            Assert.AreEqual(ArSessionPhase.NotStarted, flow.Phase);
        }

        [Test]
        public void ReportFailure_InFailed_IsIgnored()
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            flow.ReportSupport(false, false); // → Failed(DeviceNotSupported)
            flow.ReportFailure(ArFailureReason.Unknown); // sai giai đoạn – không thay đổi
            Assert.AreEqual(ArFailureReason.DeviceNotSupported, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // ReportFailure từ mọi giai đoạn đang hoạt động
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase(true, false)]  // CheckingSupport
        [TestCase(true, true)]   // InstallingServices (phải qua thêm bước)
        public void ReportFailure_FromActivePhases_TransitionsToFailed(bool supported, bool needsInstall)
        {
            var flow = new ArSessionFlow();
            flow.TryBegin();
            if (needsInstall)
                flow.ReportSupport(true, true); // InstallingServices
            else
                flow.ReportSupport(supported, false); // RequestingCameraPermission (nếu supported=true)

            if (!supported)
            {
                // Đã ở Failed, dừng
                Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
                return;
            }

            flow.ReportFailure(ArFailureReason.Unknown);
            Assert.AreEqual(ArSessionPhase.Failed, flow.Phase);
            Assert.AreEqual(ArFailureReason.Unknown, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // Thứ tự sự kiện: thuộc tính đã được cập nhật khi sự kiện phát
        // ---------------------------------------------------------------------------

        [Test]
        public void PhaseChanged_PhaseAlreadyUpdated_WhenEventFires()
        {
            var flow = new ArSessionFlow();
            var capturedPhases = new List<ArSessionPhase>();
            var capturedReasons = new List<ArFailureReason>();

            flow.PhaseChanged += phase =>
            {
                capturedPhases.Add(flow.Phase);   // đọc từ flow, không từ tham số
                capturedReasons.Add(flow.FailureReason);
            };

            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Granted);
            flow.ReportRunning();

            Assert.AreEqual(4, capturedPhases.Count);
            Assert.AreEqual(ArSessionPhase.CheckingSupport, capturedPhases[0]);
            Assert.AreEqual(ArSessionPhase.RequestingCameraPermission, capturedPhases[1]);
            Assert.AreEqual(ArSessionPhase.Starting, capturedPhases[2]);
            Assert.AreEqual(ArSessionPhase.Running, capturedPhases[3]);
        }

        [Test]
        public void PhaseChanged_FailureReasonAlreadyUpdated_WhenEventFires()
        {
            var flow = new ArSessionFlow();
            ArFailureReason capturedReason = ArFailureReason.None;
            flow.PhaseChanged += _ => capturedReason = flow.FailureReason;

            flow.TryBegin();
            flow.ReportSupport(false, false); // → Failed(DeviceNotSupported)

            Assert.AreEqual(ArFailureReason.DeviceNotSupported, capturedReason);
        }

        [Test]
        public void PhaseChanged_EventArgMatchesPhaseProperty()
        {
            var flow = new ArSessionFlow();
            flow.PhaseChanged += phase =>
            {
                // Tham số sự kiện phải khớp với thuộc tính
                Assert.AreEqual(flow.Phase, phase);
            };
            flow.TryBegin();
            flow.ReportSupport(true, false);
            flow.ReportPermission(CameraPermissionResult.Granted);
            flow.ReportRunning();
        }

        // ---------------------------------------------------------------------------
        // Tái nhập: handler gọi TryRetry
        // ---------------------------------------------------------------------------

        [Test]
        public void Reentrancy_HandlerCallsTryRetry_TransitionsToCheckingSupport()
        {
            var flow = new ArSessionFlow();
            int eventCount = 0;

            flow.PhaseChanged += phase =>
            {
                eventCount++;
                if (phase == ArSessionPhase.Failed && eventCount == 2)
                {
                    // Gọi TryRetry trong handler – không được ném ngoại lệ
                    bool retried = flow.TryRetry();
                    Assert.IsTrue(retried);
                }
            };

            flow.TryBegin();                              // → CheckingSupport (event 1)
            flow.ReportSupport(false, false);             // → Failed (event 2, TryRetry gọi trong handler)
            // Sau tái nhập phải ở CheckingSupport
            Assert.AreEqual(ArSessionPhase.CheckingSupport, flow.Phase);
            Assert.AreEqual(ArFailureReason.None, flow.FailureReason);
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
