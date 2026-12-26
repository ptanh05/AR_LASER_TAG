using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEditor;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Đồng hồ, đếm ngược và cách tính điểm, dùng đúng thông số đang phát hành.</summary>
    [TestFixture]
    public class PracticeMatchTests
    {
        private MatchSettings _settings;

        [SetUp]
        public void SetUp() => _settings = AssetDatabase.LoadAssetAtPath<MatchSettings>(
            "Assets/_Project/ScriptableObjects/MatchSettings.asset");

        private PracticeMatch NewMatch(string mode = "timed_60") => new PracticeMatch(_settings.FindMode(mode), _settings);

        private PracticeMatch Started()
        {
            PracticeMatch match = NewMatch();
            match.Tick(3f);
            return match;
        }

        [Test]
        public void ShippedModes_AreTheDesignedOnes()
        {
            Assert.AreEqual(5, _settings.Modes.Count);
            Assert.AreEqual(60f, _settings.FindMode("timed_60").DurationSeconds);
            Assert.AreEqual(120f, _settings.FindMode("timed_120").DurationSeconds);
            Assert.AreEqual(180f, _settings.FindMode("timed_180").DurationSeconds);
            Assert.IsFalse(_settings.FindMode("free").IsTimed);
            Assert.AreEqual(25f, _settings.FindMode("timed_60").BossSeconds);
            Assert.AreEqual(45f, _settings.FindMode("timed_120").BossSeconds);
            Assert.AreEqual(60f, _settings.FindMode("timed_180").BossSeconds);
            Assert.IsFalse(_settings.FindMode("free").HasBoss);
            Assert.AreSame(_settings.DefaultMode, _settings.FindMode("không có"));
            Assert.IsFalse(_settings.FindMode("survival_solo").IsTimed);
            Assert.IsTrue(_settings.FindMode("survival_solo").IsSurvival);
        }

        [Test]
        public void Countdown_ThreeTwoOne_ThenClockRuns()
        {
            PracticeMatch match = NewMatch();
            Assert.AreEqual(MatchPhase.Countdown, match.Phase);
            Assert.AreEqual(3, match.CountdownNumber);
            match.Tick(1.1f);
            Assert.AreEqual(2, match.CountdownNumber);
            match.Tick(1f);
            Assert.AreEqual(1, match.CountdownNumber);
            Assert.AreEqual(0f, match.Elapsed);
            match.Tick(1f);
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
            Assert.AreEqual(0, match.CountdownNumber);
            Assert.AreEqual(0.1f, match.Elapsed, 1e-4f, "Phần dư của đếm ngược phải tính vào ván.");
        }

        [Test]
        public void ShotsAndHits_OnlyCountWhilePlaying()
        {
            PracticeMatch match = NewMatch();
            match.OnShot();
            match.OnHit(50f);
            Assert.AreEqual(0, match.Score);
            Assert.AreEqual(0, match.ShotsFired);

            match.Tick(3f);
            match.Tick(1000f);
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.AreEqual(60f, match.Elapsed);
            Assert.AreEqual(0f, match.TimeRemaining);
            match.OnShot();
            match.OnHit(50f);
            Assert.AreEqual(0, match.Score);
        }

        [Test]
        public void Score_IsDamagePlusKills_WithStreakMultiplier()
        {
            PracticeMatch match = Started();
            match.OnShot();
            match.OnHit(18f);
            Assert.AreEqual(18, match.Score);
            Assert.AreEqual(1, match.Multiplier);

            match.OnKill(100);
            match.OnHit(82f);
            Assert.AreEqual(100 + 100, match.Score);
            match.Tick(3.9f);
            match.OnKill(100);
            Assert.AreEqual(2, match.Multiplier);
            Assert.AreEqual(200 + 200, match.Score);
            match.OnKill(150);
            match.OnKill(150);
            Assert.AreEqual(3, match.Multiplier, "Hệ số không vượt quá 3.");
            Assert.AreEqual(400 + 900, match.Score);

            match.Tick(4.1f);
            Assert.AreEqual(1, match.Multiplier);
            match.OnKill(100);
            Assert.AreEqual(1400, match.Score);
            Assert.AreEqual(5, match.Kills);
        }

        [Test]
        public void PlayerHit_TakesPointsAndStreak_NeverBelowZero()
        {
            PracticeMatch match = Started();
            match.OnPlayerHit(25);
            Assert.AreEqual(0, match.Score);
            match.OnHit(10f);
            match.OnPlayerHit(25);
            Assert.AreEqual(0, match.Score);
            match.OnHit(40f);
            Assert.AreEqual(40, match.Score, "Điểm mới không được bù cho phần phạt đã bỏ qua.");

            match.OnKill(100);
            match.OnKill(100);
            Assert.AreEqual(2, match.Multiplier);
            match.OnPlayerHit(25);
            Assert.AreEqual(1, match.Multiplier);
            Assert.AreEqual(40 + 300 - 25, match.Score);
        }

        [Test]
        public void BossDefeat_IsAKillWithItsOwnPoints_OnlyWhilePlaying()
        {
            PracticeMatch match = Started();
            match.OnBossDefeated(500);
            Assert.IsTrue(match.BossDefeated);
            Assert.AreEqual(500, match.Score);
            Assert.AreEqual(1, match.Kills);

            PracticeMatch late = Started();
            late.Tick(1000f);
            late.OnBossDefeated(500);
            Assert.IsFalse(late.BossDefeated);
            Assert.AreEqual(0, late.Score);
        }

        [Test]
        public void Accuracy_IsHitsOverShots_NeverAboveOne()
        {
            PracticeMatch match = Started();
            Assert.AreEqual(0f, match.Accuracy);
            for (int i = 0; i < 4; i++) match.OnShot();
            match.OnHit(1f);
            Assert.AreEqual(0.25f, match.Accuracy);
            for (int i = 0; i < 9; i++) match.OnHit(1f);
            Assert.AreEqual(1f, match.Accuracy);
        }

        [Test]
        public void ResumeCountdown_KeepsTimeAndScore()
        {
            PracticeMatch match = Started();
            match.Tick(10f);
            match.OnKill(100);
            match.RestartCountdown();
            Assert.AreEqual(3, match.CountdownNumber);
            match.Tick(2f);
            Assert.AreEqual(10f, match.Elapsed);
            match.Tick(1f);
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
            Assert.AreEqual(100, match.Score);
        }

        [Test]
        public void FreeMode_HasNoCountdownAndNeverEnds()
        {
            PracticeMatch match = NewMatch("free");
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
            match.Tick(100000f);
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
            match.RestartCountdown();
            Assert.AreEqual(MatchPhase.Playing, match.Phase);
        }
    }
}
