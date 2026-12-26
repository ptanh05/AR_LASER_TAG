using ARLaserTag.Bootstrap;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Kiểm thử máy trạng thái TutorialSteps (không cần runtime Unity).</summary>
    [TestFixture]
    public class TutorialStepsTests
    {
        private TutorialSettings _cfg;
        private TutorialSteps _steps;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<TutorialSettings>();
            _steps = new TutorialSteps(_cfg);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
        }

        // ---- Thứ tự bước mặc định ----

        [Test]
        public void InitialStep_IsAim()
        {
            Assert.AreEqual(TutorialSteps.Step.Aim, _steps.Current);
        }

        [Test]
        public void AimToShoot_WhenRobotInFrameLongEnough()
        {
            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds + 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Shoot, _steps.Current);
        }

        [Test]
        public void AimTimer_ResetsWhenRobotLeavesFrame()
        {
            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds * 0.5f);
            _steps.NotifyRobotInFrame(false, 0.01f);
            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds - 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Aim, _steps.Current,
                "Bộ đếm phải reset khi robot rời khung hình");
        }

        [Test]
        public void AimToShoot_WhenHitRobot()
        {
            _steps.NotifyRobotHit();
            Assert.AreEqual(TutorialSteps.Step.Shoot, _steps.Current,
                "Bắn trúng robot tính là đã nhắm xong");
        }

        [Test]
        public void ShootToOrb_WhenHitEnoughTimes()
        {
            ReachShoot();
            for (int i = 0; i < _cfg.ShootHitCount; i++)
                _steps.NotifyRobotHit();
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current);
        }

        [Test]
        public void ShootToOrb_WhenKillRobot()
        {
            ReachShoot();
            _steps.NotifyRobotKill();
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current,
                "Hạ được robot là đủ để qua bước Shoot");
        }

        [Test]
        public void OrbToReload_WhenOrbDestroyed()
        {
            ReachOrb();
            _steps.NotifyOrbDestroyed();
            Assert.AreEqual(TutorialSteps.Step.Reload, _steps.Current);
        }

        [Test]
        public void ReloadToDone_WhenReloadStarted()
        {
            ReachReload();
            _steps.NotifyReloadStarted();
            Assert.AreEqual(TutorialSteps.Step.Done, _steps.Current);
        }

        [Test]
        public void Tick_Done_AdvancesToFinishedAfterDelay()
        {
            ReachDone();
            _steps.Tick(_cfg.DoneSeconds + 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Finished, _steps.Current);
        }

        // ---- Hoàn thành sớm (early completion) ----

        [Test]
        public void EarlyCompletion_ShootHitsAccumulateBeforeStepReached()
        {
            // Bắn trúng đủ số lần ngay từ bước Aim, trước khi bước Shoot bắt đầu.
            for (int i = 0; i < _cfg.ShootHitCount; i++)
                _steps.NotifyRobotHit();
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current,
                "Đủ lần bắn trúng → phải nhảy thẳng qua Orb");
        }

        [Test]
        public void EarlyCompletion_OrbDestroyedBeforeOrbStep()
        {
            ReachShoot();
            _steps.NotifyOrbDestroyed(); // Bắn vỡ cầu khi đang ở bước Shoot
            for (int i = 0; i < _cfg.ShootHitCount; i++)
                _steps.NotifyRobotHit();
            Assert.AreEqual(TutorialSteps.Step.Reload, _steps.Current,
                "Đã phá cầu trước → Orb phải bị bỏ qua");
        }

        [Test]
        public void EarlyCompletion_ReloadBeforeReloadStep()
        {
            // Nạp đạn khi đang ở bước Shoot.
            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds + 0.01f); // Aim → Shoot
            _steps.NotifyReloadStarted();
            for (int i = 0; i < _cfg.ShootHitCount; i++)
                _steps.NotifyRobotHit(); // Shoot → Orb
            _steps.NotifyOrbDestroyed(); // Orb → Reload → Done
            Assert.AreEqual(TutorialSteps.Step.Done, _steps.Current,
                "Đã nạp đạn trước → Reload phải bị bỏ qua, nhảy thẳng vào Done");
        }

        // ---- Timeout ----

        [Test]
        public void Timeout_AimStep_AdvancesToShoot()
        {
            _steps.Tick(_cfg.StepTimeoutSeconds + 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Shoot, _steps.Current,
                "Hết thời gian bước Aim → phải chuyển sang Shoot");
        }

        [Test]
        public void Timeout_ShootStep_AdvancesToOrb()
        {
            ReachShoot();
            _steps.Tick(_cfg.StepTimeoutSeconds + 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current);
        }

        [Test]
        public void Timeout_EachStep_EventFired()
        {
            int count = 0;
            _steps.StepAdvanced += _ => count++;
            _steps.Tick(_cfg.StepTimeoutSeconds + 0.01f); // Aim → Shoot
            _steps.Tick(_cfg.StepTimeoutSeconds + 0.01f); // Shoot → Orb
            Assert.AreEqual(2, count);
        }

        // ---- Bỏ qua ----

        [Test]
        public void Skip_FromAny_ReachesFinished()
        {
            _steps.Skip();
            Assert.AreEqual(TutorialSteps.Step.Finished, _steps.Current);
        }

        [Test]
        public void Skip_FiresCompleted()
        {
            bool fired = false;
            _steps.Completed += () => fired = true;
            _steps.Skip();
            Assert.IsTrue(fired, "Bỏ qua phải kích hoạt sự kiện Completed");
        }

        [Test]
        public void Skip_FromFinished_IsNoop()
        {
            ReachDone();
            _steps.Tick(_cfg.DoneSeconds + 0.01f);
            int count = 0;
            _steps.Completed += () => count++;
            _steps.Skip(); // Đã Finished, không làm gì
            Assert.AreEqual(0, count);
        }

        // ---- Reset ----

        [Test]
        public void Reset_ReturnsToAim()
        {
            ReachDone();
            _steps.Reset();
            Assert.AreEqual(TutorialSteps.Step.Aim, _steps.Current);
        }

        [Test]
        public void Reset_ClearsEarlyCompletionState()
        {
            // Phá cầu trước khi reset.
            _steps.NotifyOrbDestroyed();
            _steps.Reset();
            ReachOrb();
            // Sau reset, trạng thái cầu phải về 0.
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current,
                "Sau reset, bước Orb phải cần phá cầu lại");
        }

        // ---- DisplayIndex ----

        [Test]
        public void DisplayIndex_IsOneBasedUpToDisplayCount()
        {
            Assert.AreEqual(1, _steps.DisplayIndex); // Aim = 1

            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds + 0.01f); // Aim → Shoot
            Assert.AreEqual(2, _steps.DisplayIndex); // Shoot = 2

            for (int i = 0; i < _cfg.ShootHitCount; i++) _steps.NotifyRobotHit(); // Shoot → Orb
            Assert.AreEqual(3, _steps.DisplayIndex); // Orb = 3

            _steps.NotifyOrbDestroyed(); // Orb → Reload
            Assert.AreEqual(4, _steps.DisplayIndex); // Reload = 4

            _steps.NotifyReloadStarted(); // Reload → Done
            Assert.AreEqual(TutorialSteps.DisplayCount, _steps.DisplayIndex); // Done = 4
        }

        // ---- Trợ giúp ----

        private void ReachShoot()
        {
            _steps.NotifyRobotInFrame(true, _cfg.AimDurationSeconds + 0.01f);
            Assert.AreEqual(TutorialSteps.Step.Shoot, _steps.Current);
        }

        private void ReachOrb()
        {
            ReachShoot();
            for (int i = 0; i < _cfg.ShootHitCount; i++)
                _steps.NotifyRobotHit();
            Assert.AreEqual(TutorialSteps.Step.Orb, _steps.Current);
        }

        private void ReachReload()
        {
            ReachOrb();
            _steps.NotifyOrbDestroyed();
            Assert.AreEqual(TutorialSteps.Step.Reload, _steps.Current);
        }

        private void ReachDone()
        {
            ReachReload();
            _steps.NotifyReloadStarted();
            Assert.AreEqual(TutorialSteps.Step.Done, _steps.Current);
        }
    }
}
