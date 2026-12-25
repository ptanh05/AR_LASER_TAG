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
            Assert.AreEqual(4, _settings.Modes.Count);
            Assert.AreEqual(60f, _settings.FindMode("timed_60").DurationSeconds);
            Assert.AreEqual(120f, _settings.FindMode("timed_120").DurationSeconds);
            Assert.AreEqual(180f, _settings.FindMode("timed_180").DurationSeconds);
            Assert.IsFalse(_settings.FindMode("free").IsTimed);
            Assert.AreSame(_settings.DefaultMode, _settings.FindMode("không có"));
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
            match.OnHit(1, 50f);
            Assert.AreEqual(0, match.Score);
            Assert.AreEqual(0, match.ShotsFired);

            match.Tick(3f);
            match.Tick(1000f);
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            Assert.AreEqual(60f, match.Elapsed);
            Assert.AreEqual(0f, match.TimeRemaining);
            match.OnShot();
            match.OnHit(1, 50f);
            Assert.AreEqual(0, match.Score);
        }

        [Test]
        public void Score_IsDamagePlusKills_WithStreakMultiplier()
        {
            PracticeMatch match = Started();
            match.OnShot();
            match.OnHit(0, 18f);
            Assert.AreEqual(18, match.Score);
            Assert.AreEqual(1, match.Multiplier);

            match.OnHit(1, 82f);
            Assert.AreEqual(100 + 100, match.Score);
            match.Tick(3.9f);
            match.OnHit(1, 0f);
            Assert.AreEqual(2, match.Multiplier);
            Assert.AreEqual(200 + 200, match.Score);
            match.OnHit(2, 0f);
            Assert.AreEqual(3, match.Multiplier, "Hệ số không vượt quá 3.");
            Assert.AreEqual(400 + 600, match.Score);

            match.Tick(4.1f);
            Assert.AreEqual(1, match.Multiplier);
            match.OnHit(1, 0f);
            Assert.AreEqual(1100, match.Score);
            Assert.AreEqual(5, match.Kills);
        }

        [Test]
        public void Accuracy_IsHitsOverShots_NeverAboveOne()
        {
            PracticeMatch match = Started();
            Assert.AreEqual(0f, match.Accuracy);
            for (int i = 0; i < 4; i++) match.OnShot();
            match.OnHit(0, 1f);
            Assert.AreEqual(0.25f, match.Accuracy);
            for (int i = 0; i < 9; i++) match.OnHit(0, 1f);
            Assert.AreEqual(1f, match.Accuracy);
        }

        [Test]
        public void ResumeCountdown_KeepsTimeAndScore()
        {
            PracticeMatch match = Started();
            match.Tick(10f);
            match.OnHit(1, 0f);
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
