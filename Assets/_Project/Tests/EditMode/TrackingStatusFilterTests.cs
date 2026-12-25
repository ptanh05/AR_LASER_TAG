using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using NUnit.Framework;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra TrackingStatusFilter: thời gian xác nhận, nhấp nháy, thay đổi vấn đề,
    /// chuyển NotAvailable tức thì, Reset, tham số ctor không hợp lệ, ranh giới chính xác.
    /// </summary>
    [TestFixture]
    public class TrackingStatusFilterTests
    {
        private const float Loss = 0.3f;
        private const float Recovery = 0.5f;

        // ---------------------------------------------------------------------------
        // Tham số ctor không hợp lệ
        // ---------------------------------------------------------------------------

        [Test]
        public void Ctor_NegativeLoss_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrackingStatusFilter(-0.001f, Recovery));
        }

        [Test]
        public void Ctor_NegativeRecovery_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TrackingStatusFilter(Loss, -0.001f));
        }

        [Test]
        public void Ctor_ZeroValues_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => new TrackingStatusFilter(0f, 0f));
        }

        // ---------------------------------------------------------------------------
        // Trạng thái ban đầu
        // ---------------------------------------------------------------------------

        [Test]
        public void Initial_CurrentIsNotAvailable()
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            Assert.AreEqual(TrackingStatus.NotAvailable, f.Current);
        }

        // ---------------------------------------------------------------------------
        // NotAvailable → bất kỳ: tức thì
        // ---------------------------------------------------------------------------

        [Test]
        public void NotAvailable_ToGood_IsImmediate()
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            bool changed = f.Update(TrackingStatus.Good, 0f);
            Assert.IsTrue(changed);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        [Test]
        public void NotAvailable_ToLost_IsImmediate()
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            var lost = TrackingStatus.Lost(TrackingIssue.Initializing);
            bool changed = f.Update(lost, 0f);
            Assert.IsTrue(changed);
            Assert.AreEqual(lost, f.Current);
        }

        // ---------------------------------------------------------------------------
        // bất kỳ → NotAvailable: tức thì
        // ---------------------------------------------------------------------------

        [Test]
        public void Good_ToNotAvailable_IsImmediate()
        {
            var f = MakeGood();
            bool changed = f.Update(TrackingStatus.NotAvailable, 0.01f);
            Assert.IsTrue(changed);
            Assert.AreEqual(TrackingStatus.NotAvailable, f.Current);
        }

        [Test]
        public void Lost_ToNotAvailable_IsImmediate()
        {
            var f = MakeLost(TrackingIssue.Initializing);
            bool changed = f.Update(TrackingStatus.NotAvailable, 0.01f);
            Assert.IsTrue(changed);
            Assert.AreEqual(TrackingStatus.NotAvailable, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Good → Lost: cần lossConfirmSeconds
        // ---------------------------------------------------------------------------

        [Test]
        public void Good_ToLost_RequiresLossConfirmTime()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.InsufficientLight);
            // Chưa đủ thời gian
            bool changed = f.Update(lost, Loss - 0.001f);
            Assert.IsFalse(changed);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        [Test]
        public void Good_ToLost_ExactBoundary_Transitions()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.InsufficientLight);
            // Đúng bằng ngưỡng
            bool changed = f.Update(lost, Loss);
            Assert.IsTrue(changed);
            Assert.AreEqual(lost, f.Current);
        }

        [Test]
        public void Good_ToLost_AccumulatesAcrossMultipleUpdates()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.InsufficientFeatures);
            // Chia làm hai bước: mỗi bước Loss/2
            bool c1 = f.Update(lost, Loss / 2f);
            Assert.IsFalse(c1, "Chưa đủ thời gian sau bước 1");
            bool c2 = f.Update(lost, Loss / 2f);
            Assert.IsTrue(c2, "Phải chuyển sang Lost sau bước 2");
            Assert.AreEqual(lost, f.Current);
        }

        [Test]
        public void Good_ToLost_UsesLatestIssueAtTransition()
        {
            var f = MakeGood();
            var lostA = TrackingStatus.Lost(TrackingIssue.InsufficientLight);
            var lostB = TrackingStatus.Lost(TrackingIssue.ExcessiveMotion);
            // Tích lũy với lostA
            f.Update(lostA, Loss / 2f);
            // Cập nhật với lostB – phải dùng vấn đề mới nhất khi chuyển
            f.Update(lostB, Loss / 2f);
            Assert.AreEqual(lostB, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Good → Lost: gián đoạn đặt lại bộ đếm
        // ---------------------------------------------------------------------------

        [Test]
        public void Good_ToLost_InterruptionResetsTimer()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.ExcessiveMotion);
            // Tích lũy gần đủ
            f.Update(lost, Loss - 0.001f);
            // Gián đoạn: quay lại Good → đặt lại bộ đếm
            f.Update(TrackingStatus.Good, 0.001f);
            // Phải bắt đầu tích lũy lại từ 0
            bool changed = f.Update(lost, Loss - 0.001f);
            Assert.IsFalse(changed);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Lost → Good: cần recoveryConfirmSeconds
        // ---------------------------------------------------------------------------

        [Test]
        public void Lost_ToGood_RequiresRecoveryConfirmTime()
        {
            var f = MakeLost(TrackingIssue.Initializing);
            bool changed = f.Update(TrackingStatus.Good, Recovery - 0.001f);
            Assert.IsFalse(changed);
            Assert.AreEqual(TrackingQuality.Lost, f.Current.Quality);
        }

        [Test]
        public void Lost_ToGood_ExactBoundary_Transitions()
        {
            var f = MakeLost(TrackingIssue.Initializing);
            bool changed = f.Update(TrackingStatus.Good, Recovery);
            Assert.IsTrue(changed);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        [Test]
        public void Lost_ToGood_AccumulatesAcrossMultipleUpdates()
        {
            var f = MakeLost(TrackingIssue.Relocalizing);
            bool c1 = f.Update(TrackingStatus.Good, Recovery / 2f);
            Assert.IsFalse(c1);
            bool c2 = f.Update(TrackingStatus.Good, Recovery / 2f);
            Assert.IsTrue(c2);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Lost → Good: gián đoạn đặt lại bộ đếm
        // ---------------------------------------------------------------------------

        [Test]
        public void Lost_ToGood_InterruptionByLostResetsTimer()
        {
            var f = MakeLost(TrackingIssue.InsufficientLight);
            // Tích lũy gần đủ
            f.Update(TrackingStatus.Good, Recovery - 0.001f);
            // Gián đoạn: quay lại Lost → đặt lại bộ đếm
            f.Update(TrackingStatus.Lost(TrackingIssue.InsufficientLight), 0.001f);
            // Bắt đầu lại từ đầu
            bool changed = f.Update(TrackingStatus.Good, Recovery - 0.001f);
            Assert.IsFalse(changed);
            Assert.AreEqual(TrackingQuality.Lost, f.Current.Quality);
        }

        // ---------------------------------------------------------------------------
        // Lost: thay đổi vấn đề báo ngay
        // ---------------------------------------------------------------------------

        [Test]
        public void Lost_IssueChange_ReportedImmediately()
        {
            var f = MakeLost(TrackingIssue.InsufficientLight);
            var newLost = TrackingStatus.Lost(TrackingIssue.ExcessiveMotion);
            bool changed = f.Update(newLost, 0f);
            Assert.IsTrue(changed);
            Assert.AreEqual(newLost, f.Current);
        }

        [Test]
        public void Lost_SameIssue_NoChange()
        {
            var f = MakeLost(TrackingIssue.InsufficientLight);
            bool changed = f.Update(TrackingStatus.Lost(TrackingIssue.InsufficientLight), 0f);
            Assert.IsFalse(changed);
        }

        // ---------------------------------------------------------------------------
        // Reset
        // ---------------------------------------------------------------------------

        [Test]
        public void Reset_FromGood_ReturnsNotAvailable()
        {
            var f = MakeGood();
            f.Reset();
            Assert.AreEqual(TrackingStatus.NotAvailable, f.Current);
        }

        [Test]
        public void Reset_FromLost_ReturnsNotAvailable()
        {
            var f = MakeLost(TrackingIssue.Relocalizing);
            f.Reset();
            Assert.AreEqual(TrackingStatus.NotAvailable, f.Current);
        }

        [Test]
        public void Reset_ClearsAccumulatedTimer()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.InsufficientFeatures);
            // Tích lũy gần đủ
            f.Update(lost, Loss - 0.001f);
            f.Reset();
            // Sau reset, phải bắt đầu từ NotAvailable → chuyển sang Lost tức thì
            bool changed = f.Update(lost, 0f);
            Assert.IsTrue(changed);
            Assert.AreEqual(lost, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Update trả về đúng true/false
        // ---------------------------------------------------------------------------

        [Test]
        public void Update_ReturnsFalse_WhenCurrentNotChanged()
        {
            var f = MakeGood();
            // Good → Good: không thay đổi
            bool changed = f.Update(TrackingStatus.Good, 0.01f);
            Assert.IsFalse(changed);
        }

        [Test]
        public void Update_ReturnsTrue_OnlyWhenCurrentChanges()
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            // NotAvailable → Good: thay đổi
            bool c1 = f.Update(TrackingStatus.Good, 0f);
            Assert.IsTrue(c1);
            // Good → Good: không thay đổi
            bool c2 = f.Update(TrackingStatus.Good, 0.01f);
            Assert.IsFalse(c2);
        }

        // ---------------------------------------------------------------------------
        // Nhấp nháy (flicker): Good → Lost ngắn → Good vẫn ở Good
        // ---------------------------------------------------------------------------

        [Test]
        public void Flicker_ShortLossBelowThreshold_StaysGood()
        {
            var f = MakeGood();
            var lost = TrackingStatus.Lost(TrackingIssue.InsufficientFeatures);
            // Nhấp nháy ngắn hơn ngưỡng
            f.Update(lost, Loss / 2f);
            // Phục hồi trước khi đủ thời gian
            f.Update(TrackingStatus.Good, 0f);
            Assert.AreEqual(TrackingStatus.Good, f.Current);
        }

        // ---------------------------------------------------------------------------
        // Phương thức tiện ích
        // ---------------------------------------------------------------------------

        private static TrackingStatusFilter MakeGood()
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            f.Update(TrackingStatus.Good, 0f); // NotAvailable → Good tức thì
            return f;
        }

        private static TrackingStatusFilter MakeLost(TrackingIssue issue)
        {
            var f = new TrackingStatusFilter(Loss, Recovery);
            f.Update(TrackingStatus.Lost(issue), 0f); // NotAvailable → Lost tức thì
            return f;
        }
    }
}
