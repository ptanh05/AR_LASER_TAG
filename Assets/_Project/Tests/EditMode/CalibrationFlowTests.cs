using System;
using System.Collections.Generic;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra CalibrationFlow: tất cả chuyển đổi hợp lệ, lời gọi không hợp lệ ở mọi
    /// giai đoạn bị bỏ qua (kiểm tra dạng bảng), bộ đếm thời gian, Reset.
    /// </summary>
    [TestFixture]
    public class CalibrationFlowTests
    {
        const float k_SearchTimeout = 1f;
        const float k_RecoveryTimeout = 2f;

        CalibrationFlow Make() => new CalibrationFlow(k_SearchTimeout, k_RecoveryTimeout);

        // ---------------------------------------------------------------------------
        // Tham số ctor không hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void Ctor_NegativeSearchTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new CalibrationFlow(-0.001f, k_RecoveryTimeout),
                "searchTimeout âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_NegativeRecoveryTimeout_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new CalibrationFlow(k_SearchTimeout, -0.001f),
                "recoveryTimeout âm phải ném ArgumentOutOfRangeException");
        }

        [Test]
        public void Ctor_ZeroTimeouts_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => new CalibrationFlow(0f, 0f),
                "Timeout bằng 0 phải hợp lệ");
        }

        // ---------------------------------------------------------------------------
        // Trạng thái ban đầu
        // ---------------------------------------------------------------------------

        [Test]
        public void InitialState_IsNotStarted_WithNoFailure()
        {
            var flow = Make();
            Assert.AreEqual(CalibrationPhase.NotStarted, flow.Phase,
                "Phase ban đầu phải là NotStarted");
            Assert.AreEqual(CalibrationFailureReason.None, flow.FailureReason,
                "FailureReason ban đầu phải là None");
        }

        // ---------------------------------------------------------------------------
        // TryStart – các giai đoạn hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void TryStart_FromNotStarted_ReturnsTrue_AndSearchingMarker()
        {
            var flow = Make();
            bool result = flow.TryStart();
            Assert.IsTrue(result, "TryStart từ NotStarted phải trả true");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "Phase sau TryStart phải là SearchingMarker");
            Assert.AreEqual(CalibrationFailureReason.None, flow.FailureReason,
                "FailureReason sau TryStart phải là None");
        }

        [Test]
        public void TryStart_FromCalibrated_ReturnsTrue()
        {
            var flow = ReachCalibrated();
            bool result = flow.TryStart();
            Assert.IsTrue(result, "TryStart từ Calibrated phải trả true");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase);
        }

        [Test]
        public void TryStart_FromNeedsRescan_ReturnsTrue()
        {
            var flow = ReachNeedsRescan();
            bool result = flow.TryStart();
            Assert.IsTrue(result, "TryStart từ NeedsRescan phải trả true");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase);
        }

        [Test]
        public void TryStart_FromFailed_ReturnsTrue_ResetsReason()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportFailure(CalibrationFailureReason.MarkerNotFound);
            bool result = flow.TryStart();
            Assert.IsTrue(result, "TryStart từ Failed phải trả true");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase);
            Assert.AreEqual(CalibrationFailureReason.None, flow.FailureReason,
                "FailureReason phải về None khi TryStart lại");
        }

        // ---------------------------------------------------------------------------
        // TryStart – giai đoạn không hợp lệ: SearchingMarker, Sampling, Suspended
        // ---------------------------------------------------------------------------

        [Test]
        public void TryStart_FromSearchingMarker_ReturnsFalse_NoEvent()
        {
            var flow = Make();
            flow.TryStart(); // -> SearchingMarker
            int events = 0;
            flow.PhaseChanged += _ => events++;
            bool result = flow.TryStart();
            Assert.IsFalse(result, "TryStart từ SearchingMarker phải trả false");
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase);
            Assert.AreEqual(0, events, "Không được phát sự kiện");
        }

        [Test]
        public void TryStart_FromSampling_ReturnsFalse_NoEvent()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen(); // -> Sampling
            int events = 0;
            flow.PhaseChanged += _ => events++;
            bool result = flow.TryStart();
            Assert.IsFalse(result, "TryStart từ Sampling phải trả false");
            Assert.AreEqual(CalibrationPhase.Sampling, flow.Phase);
            Assert.AreEqual(0, events, "Không được phát sự kiện");
        }

        [Test]
        public void TryStart_FromSuspended_ReturnsFalse_NoEvent()
        {
            var flow = ReachSuspended();
            int events = 0;
            flow.PhaseChanged += _ => events++;
            bool result = flow.TryStart();
            Assert.IsFalse(result, "TryStart từ Suspended phải trả false");
            Assert.AreEqual(CalibrationPhase.Suspended, flow.Phase);
            Assert.AreEqual(0, events, "Không được phát sự kiện");
        }

        // ---------------------------------------------------------------------------
        // ReportMarkerSeen
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportMarkerSeen_FromSearchingMarker_TransitionsToSampling()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen();
            Assert.AreEqual(CalibrationPhase.Sampling, flow.Phase,
                "ReportMarkerSeen từ SearchingMarker phải chuyển sang Sampling");
        }

        // ---------------------------------------------------------------------------
        // ReportMarkerLost
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportMarkerLost_FromSampling_TransitionsToSearchingMarker()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.ReportMarkerLost();
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "ReportMarkerLost từ Sampling phải quay về SearchingMarker");
        }

        // ---------------------------------------------------------------------------
        // ReportCalibrated
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportCalibrated_FromSampling_TransitionsToCalibrated()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.ReportCalibrated();
            Assert.AreEqual(CalibrationPhase.Calibrated, flow.Phase,
                "ReportCalibrated từ Sampling phải chuyển sang Calibrated");
        }

        // ---------------------------------------------------------------------------
        // ReportFailure
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportFailure_FromSearchingMarker_TransitionsToFailed()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportFailure(CalibrationFailureReason.MarkerNotFound);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase);
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, flow.FailureReason,
                "FailureReason phải khớp với lý do được báo");
        }

        [Test]
        public void ReportFailure_FromSampling_TransitionsToFailed()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.ReportFailure(CalibrationFailureReason.SamplesTooNoisy);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase);
            Assert.AreEqual(CalibrationFailureReason.SamplesTooNoisy, flow.FailureReason);
        }

        // ---------------------------------------------------------------------------
        // ReportTrackingLost / ReportTrackingRecovered
        // ---------------------------------------------------------------------------

        [Test]
        public void ReportTrackingLost_FromCalibrated_TransitionsToSuspended()
        {
            var flow = ReachCalibrated();
            flow.ReportTrackingLost();
            Assert.AreEqual(CalibrationPhase.Suspended, flow.Phase,
                "ReportTrackingLost từ Calibrated phải chuyển sang Suspended");
        }

        [Test]
        public void ReportTrackingRecovered_FromSuspended_TransitionsToCalibrated()
        {
            var flow = ReachSuspended();
            flow.ReportTrackingRecovered();
            Assert.AreEqual(CalibrationPhase.Calibrated, flow.Phase,
                "ReportTrackingRecovered từ Suspended phải chuyển về Calibrated");
        }

        // ---------------------------------------------------------------------------
        // Bảng kiểm tra lời gọi không hợp lệ ở từng giai đoạn
        // ---------------------------------------------------------------------------

        [Test]
        [TestCase(CalibrationPhase.NotStarted, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.NotStarted, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.NotStarted, "ReportCalibrated")]
        [TestCase(CalibrationPhase.NotStarted, "ReportFailure")]
        [TestCase(CalibrationPhase.NotStarted, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.NotStarted, "ReportTrackingRecovered")]
        [TestCase(CalibrationPhase.SearchingMarker, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.SearchingMarker, "ReportCalibrated")]
        [TestCase(CalibrationPhase.SearchingMarker, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.SearchingMarker, "ReportTrackingRecovered")]
        [TestCase(CalibrationPhase.Sampling, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.Sampling, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.Sampling, "ReportTrackingRecovered")]
        [TestCase(CalibrationPhase.Calibrated, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.Calibrated, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.Calibrated, "ReportCalibrated")]
        [TestCase(CalibrationPhase.Calibrated, "ReportFailure")]
        [TestCase(CalibrationPhase.Calibrated, "ReportTrackingRecovered")]
        [TestCase(CalibrationPhase.Suspended, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.Suspended, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.Suspended, "ReportCalibrated")]
        [TestCase(CalibrationPhase.Suspended, "ReportFailure")]
        [TestCase(CalibrationPhase.Suspended, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportCalibrated")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportFailure")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.NeedsRescan, "ReportTrackingRecovered")]
        [TestCase(CalibrationPhase.Failed, "ReportMarkerSeen")]
        [TestCase(CalibrationPhase.Failed, "ReportMarkerLost")]
        [TestCase(CalibrationPhase.Failed, "ReportCalibrated")]
        [TestCase(CalibrationPhase.Failed, "ReportFailure")]
        [TestCase(CalibrationPhase.Failed, "ReportTrackingLost")]
        [TestCase(CalibrationPhase.Failed, "ReportTrackingRecovered")]
        public void InvalidCall_IsIgnored_NoEvent(CalibrationPhase startPhase, string methodName)
        {
            var flow = ReachPhase(startPhase);
            int events = 0;
            flow.PhaseChanged += _ => events++;

            CallMethod(flow, methodName);

            Assert.AreEqual(startPhase, flow.Phase,
                $"Lời gọi {methodName} không hợp lệ ở {startPhase} không được thay đổi Phase");
            Assert.AreEqual(0, events,
                $"Lời gọi {methodName} không hợp lệ ở {startPhase} không được phát sự kiện");
        }

        // ---------------------------------------------------------------------------
        // Bộ đếm thời gian: SearchingMarker timeout -> Failed(MarkerNotFound)
        // ---------------------------------------------------------------------------

        [Test]
        public void Tick_InSearchingMarker_BeforeTimeout_StaysSearchingMarker()
        {
            var flow = Make();
            flow.TryStart();
            flow.Tick(k_SearchTimeout - 0.001f);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "Chưa hết thời gian: vẫn ở SearchingMarker");
        }

        [Test]
        public void Tick_InSearchingMarker_AtExactTimeout_TransitionsToFailed()
        {
            var flow = Make();
            flow.TryStart();
            flow.Tick(k_SearchTimeout);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase,
                "Đúng timeout: phải chuyển sang Failed");
            Assert.AreEqual(CalibrationFailureReason.MarkerNotFound, flow.FailureReason,
                "Lý do phải là MarkerNotFound");
        }

        [Test]
        public void Tick_InSearchingMarker_SummedOverMultipleTicks_Timeout()
        {
            var flow = Make();
            flow.TryStart();
            flow.Tick(0.4f);
            flow.Tick(0.4f);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "0.8s chưa hết timeout 1s");
            flow.Tick(0.2f);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase,
                "1.0s = timeout: phải Failed");
        }

        // ---------------------------------------------------------------------------
        // Bộ đếm thời gian: tính từ TryStart, không khởi động lại khi mất marker
        // ---------------------------------------------------------------------------

        [Test]
        public void Tick_SearchTimer_ContinuesAfterMarkerLost()
        {
            var flow = Make();
            flow.TryStart();
            // Tích lũy 0.8s (chưa hết)
            flow.Tick(0.8f);
            // Vào Sampling rồi quay lại SearchingMarker: timer phải chạy tiếp
            flow.ReportMarkerSeen();
            flow.ReportMarkerLost();
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase);
            flow.Tick(0.1f);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase, "0.9s chưa hết timeout 1s");
            flow.Tick(0.2f);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase,
                "Tổng 1.1s kể từ TryStart: phải Failed dù marker đã thấy một lần");
        }

        [Test]
        public void Tick_InSampling_CountsTimeButDoesNotInterrupt()
        {
            var flow = Make();
            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.Tick(k_SearchTimeout * 2f);
            Assert.AreEqual(CalibrationPhase.Sampling, flow.Phase,
                "Quá timeout khi đang lấy mẫu: không được cắt ngang");
            flow.ReportMarkerLost();
            flow.Tick(0.01f);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase,
                "Mất marker sau khi đã quá timeout: phải Failed");
        }

        [Test]
        public void Tick_SearchTimer_RestartsOnTryStart()
        {
            var flow = Make();
            flow.TryStart();
            flow.Tick(k_SearchTimeout);
            Assert.AreEqual(CalibrationPhase.Failed, flow.Phase);
            flow.TryStart();
            flow.Tick(k_SearchTimeout - 0.001f);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "Thử lại phải được đủ thời gian tìm");
        }

        // ---------------------------------------------------------------------------
        // Bộ đếm thời gian: Suspended timeout -> NeedsRescan
        // ---------------------------------------------------------------------------

        [Test]
        public void Tick_InSuspended_BeforeTimeout_StaysSuspended()
        {
            var flow = ReachSuspended();
            flow.Tick(k_RecoveryTimeout - 0.001f);
            Assert.AreEqual(CalibrationPhase.Suspended, flow.Phase,
                "Chưa hết thời gian khôi phục: vẫn ở Suspended");
        }

        [Test]
        public void Tick_InSuspended_AtExactTimeout_TransitionsToNeedsRescan()
        {
            var flow = ReachSuspended();
            flow.Tick(k_RecoveryTimeout);
            Assert.AreEqual(CalibrationPhase.NeedsRescan, flow.Phase,
                "Hết thời gian khôi phục: phải chuyển sang NeedsRescan");
        }

        [Test]
        public void Tick_InSuspended_TimerRestartsOnReenter()
        {
            var flow = ReachSuspended();
            flow.Tick(k_RecoveryTimeout - 0.001f);
            // Khôi phục và mất lại: timer phải về 0
            flow.ReportTrackingRecovered(); // -> Calibrated
            flow.ReportTrackingLost();      // -> Suspended (timer = 0)
            flow.Tick(k_RecoveryTimeout - 0.001f);
            Assert.AreEqual(CalibrationPhase.Suspended, flow.Phase,
                "Sau khi vào lại Suspended, timer phải khởi động lại từ 0");
        }

        // ---------------------------------------------------------------------------
        // Tick không làm gì ở các giai đoạn khác
        // ---------------------------------------------------------------------------

        [Test]
        public void Tick_InCalibrated_NoEffect()
        {
            var flow = ReachCalibrated();
            int events = 0;
            flow.PhaseChanged += _ => events++;
            flow.Tick(100f); // rất lớn
            Assert.AreEqual(CalibrationPhase.Calibrated, flow.Phase,
                "Tick trong Calibrated không được thay đổi Phase");
            Assert.AreEqual(0, events, "Tick trong Calibrated không được phát sự kiện");
        }

        // ---------------------------------------------------------------------------
        // Reset
        // ---------------------------------------------------------------------------

        [Test]
        public void Reset_FromAnyPhase_GoesToNotStarted()
        {
            foreach (CalibrationPhase phase in Enum.GetValues(typeof(CalibrationPhase)))
            {
                var flow = ReachPhase(phase);
                flow.Reset();
                Assert.AreEqual(CalibrationPhase.NotStarted, flow.Phase,
                    $"Reset từ {phase} phải chuyển về NotStarted");
                Assert.AreEqual(CalibrationFailureReason.None, flow.FailureReason,
                    $"FailureReason phải về None sau Reset từ {phase}");
            }
        }

        [Test]
        public void Reset_FromNotStarted_NoEvent()
        {
            var flow = Make();
            int events = 0;
            flow.PhaseChanged += _ => events++;
            flow.Reset();
            Assert.AreEqual(0, events,
                "Reset từ NotStarted không được phát sự kiện");
        }

        [Test]
        public void Reset_FromSearchingMarker_RaisesPhaseChanged()
        {
            var flow = Make();
            flow.TryStart(); // -> SearchingMarker
            var captured = new List<CalibrationPhase>();
            flow.PhaseChanged += p => captured.Add(p);
            flow.Reset();
            Assert.AreEqual(1, captured.Count, "Reset từ SearchingMarker phải phát PhaseChanged đúng 1 lần");
            Assert.AreEqual(CalibrationPhase.NotStarted, captured[0],
                "PhaseChanged phải nhận NotStarted");
        }

        // ---------------------------------------------------------------------------
        // PhaseChanged – các thuộc tính đã được cập nhật khi sự kiện phát
        // ---------------------------------------------------------------------------

        [Test]
        public void PhaseChanged_PropertiesAlreadyUpdated_WhenEventFires()
        {
            var flow = Make();
            var capturedPhases = new List<CalibrationPhase>();
            var capturedReasons = new List<CalibrationFailureReason>();

            flow.PhaseChanged += p =>
            {
                capturedPhases.Add(flow.Phase);
                capturedReasons.Add(flow.FailureReason);
                Assert.AreEqual(flow.Phase, p,
                    "Tham số sự kiện phải khớp với thuộc tính Phase");
            };

            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.ReportCalibrated();

            Assert.AreEqual(3, capturedPhases.Count);
            Assert.AreEqual(CalibrationPhase.SearchingMarker, capturedPhases[0]);
            Assert.AreEqual(CalibrationPhase.Sampling, capturedPhases[1]);
            Assert.AreEqual(CalibrationPhase.Calibrated, capturedPhases[2]);
        }

        [Test]
        public void PhaseChanged_FailureReasonUpdated_WhenFailed()
        {
            var flow = Make();
            flow.TryStart();
            CalibrationFailureReason captured = CalibrationFailureReason.None;
            flow.PhaseChanged += _ => captured = flow.FailureReason;
            flow.ReportFailure(CalibrationFailureReason.AnchorCreationFailed);
            Assert.AreEqual(CalibrationFailureReason.AnchorCreationFailed, captured,
                "FailureReason phải đã được cập nhật khi PhaseChanged phát");
        }

        // ---------------------------------------------------------------------------
        // Tái nhập: handler gọi TryStart
        // ---------------------------------------------------------------------------

        [Test]
        public void Reentrancy_HandlerCallsTryStart_FromFailed_Works()
        {
            var flow = Make();
            int eventCount = 0;
            flow.PhaseChanged += phase =>
            {
                eventCount++;
                if (phase == CalibrationPhase.Failed && eventCount <= 2)
                {
                    bool started = flow.TryStart();
                    Assert.IsTrue(started, "TryStart từ trong handler Failed phải thành công");
                }
            };

            flow.TryStart(); // -> SearchingMarker (event 1)
            flow.ReportFailure(CalibrationFailureReason.MarkerNotFound); // -> Failed (event 2 -> TryStart -> SearchingMarker, event 3)

            Assert.AreEqual(CalibrationPhase.SearchingMarker, flow.Phase,
                "Sau tái nhập TryStart từ Failed: Phase phải là SearchingMarker");
        }

        // ---------------------------------------------------------------------------
        // Phương thức tiện ích
        // ---------------------------------------------------------------------------

        static CalibrationFlow ReachCalibrated()
        {
            var flow = new CalibrationFlow(k_SearchTimeout, k_RecoveryTimeout);
            flow.TryStart();
            flow.ReportMarkerSeen();
            flow.ReportCalibrated();
            return flow;
        }

        static CalibrationFlow ReachSuspended()
        {
            var flow = ReachCalibrated();
            flow.ReportTrackingLost();
            return flow;
        }

        static CalibrationFlow ReachNeedsRescan()
        {
            var flow = ReachSuspended();
            flow.Tick(k_RecoveryTimeout);
            return flow;
        }

        static CalibrationFlow ReachPhase(CalibrationPhase phase)
        {
            var flow = new CalibrationFlow(k_SearchTimeout, k_RecoveryTimeout);
            switch (phase)
            {
                case CalibrationPhase.NotStarted:
                    break;
                case CalibrationPhase.SearchingMarker:
                    flow.TryStart();
                    break;
                case CalibrationPhase.Sampling:
                    flow.TryStart();
                    flow.ReportMarkerSeen();
                    break;
                case CalibrationPhase.Calibrated:
                    flow.TryStart();
                    flow.ReportMarkerSeen();
                    flow.ReportCalibrated();
                    break;
                case CalibrationPhase.Suspended:
                    flow.TryStart();
                    flow.ReportMarkerSeen();
                    flow.ReportCalibrated();
                    flow.ReportTrackingLost();
                    break;
                case CalibrationPhase.NeedsRescan:
                    flow.TryStart();
                    flow.ReportMarkerSeen();
                    flow.ReportCalibrated();
                    flow.ReportTrackingLost();
                    flow.Tick(k_RecoveryTimeout);
                    break;
                case CalibrationPhase.Failed:
                    flow.TryStart();
                    flow.ReportFailure(CalibrationFailureReason.MarkerNotFound);
                    break;
            }
            return flow;
        }

        static void CallMethod(CalibrationFlow flow, string methodName)
        {
            switch (methodName)
            {
                case "ReportMarkerSeen":      flow.ReportMarkerSeen(); break;
                case "ReportMarkerLost":      flow.ReportMarkerLost(); break;
                case "ReportCalibrated":      flow.ReportCalibrated(); break;
                case "ReportFailure":         flow.ReportFailure(CalibrationFailureReason.MarkerNotFound); break;
                case "ReportTrackingLost":    flow.ReportTrackingLost(); break;
                case "ReportTrackingRecovered": flow.ReportTrackingRecovered(); break;
                default: throw new ArgumentException($"Phương thức không xác định: {methodName}");
            }
        }
    }
}
