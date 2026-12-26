using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ARLaserTag.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Kinh nghiệm, cấp, danh hiệu và nhiệm vụ hằng ngày.</summary>
    [TestFixture]
    public class PlayerProgressTests
    {
        private const string k_AssetPath = "Assets/_Project/ScriptableObjects/ProgressionSettings.asset";
        private static readonly DateTime s_Today = new DateTime(2026, 12, 28, 9, 0, 0);

        private string _folder;
        private ProgressionSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "arlt_save_" + Guid.NewGuid().ToString("N"));
            _settings = AssetDatabase.LoadAssetAtPath<ProgressionSettings>(k_AssetPath);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private PlayerDataService OpenSave() => new PlayerDataService(new SaveStore(_folder));
        private PlayerProgress Open() => new PlayerProgress(OpenSave(), _settings);

        /// <summary>Ngày đầu tiên kể từ hôm nay có nhiệm vụ loại này.</summary>
        private DateTime DayWith(QuestKind kind)
        {
            DateTime day = s_Today;
            while (Open().Today(day).All(q => q.Quest.Kind != kind)) day = day.AddDays(1);
            return day;
        }

        private static QuestStatus Find(PlayerProgress progress, QuestKind kind, DateTime day) =>
            progress.Today(day).Single(q => q.Quest.Kind == kind);

        [Test]
        public void Level_NeedsMoreXpEachTime_AndStopsAtTheTop()
        {
            Assert.AreEqual(1, _settings.LevelAt(0).Level);
            int total = 0, previous = 0;
            LevelState state = _settings.LevelAt(0);
            while (!state.IsMax)
            {
                Assert.Greater(state.NextXp, previous);
                previous = state.NextXp;
                Assert.AreEqual(state.Level, _settings.LevelAt(total + state.NextXp - 1).Level, "Thiếu một điểm thì chưa lên cấp");
                total += state.NextXp;
                LevelState next = _settings.LevelAt(total);
                Assert.AreEqual(state.Level + 1, next.Level);
                Assert.AreEqual(0, next.Xp);
                state = next;
            }
            Assert.AreEqual(20, state.Level);
            Assert.AreEqual(1f, state.Ratio);
            Assert.AreEqual(20, _settings.LevelAt(total + 1_000_000).Level);
        }

        [Test]
        public void Title_IsTheHighestUnlocked()
        {
            Assert.IsNull(_settings.TitleAt(1));
            foreach (LevelTitle title in _settings.Titles)
            {
                Assert.AreSame(title, _settings.TitleAt(title.Level));
                Assert.AreNotSame(title, _settings.TitleAt(title.Level - 1));
            }
        }

        [Test]
        public void Match_GivesXpForWhatWasDone_WithACeilingOnEachPart()
        {
            Assert.AreEqual(15, _settings.XpFor(new MatchActivity { Seconds = 60f }));
            Assert.AreEqual(15 + 12, _settings.XpFor(new MatchActivity { Seconds = 60f, Kills = 12 }));
            Assert.AreEqual(5 * 4, _settings.XpFor(new MatchActivity { Waves = 4 }));
            Assert.AreEqual(10, _settings.XpFor(new MatchActivity { Won = true }));
            Assert.AreEqual(15 * 5 + 30 + 5 * 10,
                _settings.XpFor(new MatchActivity { Seconds = 36000f, Kills = 9999, Waves = 99 }));
        }

        [Test]
        public void MatchXp_StopsAtTheDailyLimit_AndStartsAgainTomorrow()
        {
            PlayerProgress progress = Open();
            var match = new MatchActivity { Seconds = 300f, Kills = 30 };
            int total = 0;
            ProgressReport last = null;
            for (int i = 0; i < 5; i++) total += (last = progress.Record(match, s_Today)).MatchXp;
            Assert.AreEqual(_settings.DailyMatchXp, total);
            Assert.AreEqual(0, last.MatchXp);
            Assert.IsTrue(last.Capped);

            ProgressReport tomorrow = progress.Record(match, s_Today.AddDays(1));
            Assert.AreEqual(_settings.XpFor(match), tomorrow.MatchXp);
            Assert.IsFalse(tomorrow.Capped);
        }

        [Test]
        public void Today_HasThreeDifferentKinds_SameAllDay_AndChangesOverTime()
        {
            var seen = new HashSet<string>();
            for (int d = 0; d < 60; d++)
            {
                DateTime day = s_Today.Date.AddDays(d);
                string[] morning = Open().Today(day).Select(q => q.Quest.Id).ToArray();
                Assert.AreEqual(3, Open().Today(day).Select(q => q.Quest.Kind).Distinct().Count());
                CollectionAssert.AreEqual(morning, Open().Today(day.AddHours(23.9)).Select(q => q.Quest.Id));
                seen.UnionWith(morning);
            }
            CollectionAssert.AreEquivalent(_settings.Quests.Select(q => q.Id), seen, "Nhiệm vụ nào cũng phải có lúc xuất hiện");
        }

        [Test]
        public void Progress_IsKeptAfterRestart_AndClearedTheNextDay()
        {
            DateTime day = DayWith(QuestKind.Kills);
            int xp = Open().Record(new MatchActivity { Seconds = 60f, Kills = 3 }, day).MatchXp;

            PlayerProgress again = Open();
            Assert.AreEqual(3f, Find(again, QuestKind.Kills, day).Amount);
            Assert.AreEqual(xp, again.Level.Xp);
            Assert.IsTrue(again.Today(day.AddDays(1)).All(q => q.Amount == 0f && !q.Done));
            Assert.AreEqual(xp, again.Level.Xp, "Sang ngày mới không mất kinh nghiệm");
        }

        [Test]
        public void Quest_AddsUpOverMatches_AndPaysOnce()
        {
            DateTime day = DayWith(QuestKind.Kills);
            PlayerProgress progress = Open();
            int target = Find(progress, QuestKind.Kills, day).Quest.Target;

            ProgressReport first = progress.Record(new MatchActivity { Kills = target - 1 }, day);
            Assert.IsFalse(first.Completed.Any(q => q.Kind == QuestKind.Kills));
            ProgressReport second = progress.Record(new MatchActivity { Kills = 1 }, day);
            Assert.IsTrue(second.Completed.Any(q => q.Kind == QuestKind.Kills));
            Assert.AreEqual(second.Completed.Count * _settings.QuestXp, second.QuestXp);
            Assert.IsTrue(Find(progress, QuestKind.Kills, day).Done);
            ProgressReport third = progress.Record(new MatchActivity { Kills = target }, day);
            Assert.IsFalse(third.Completed.Any(q => q.Kind == QuestKind.Kills));
        }

        [Test]
        public void Minutes_CountSecondsOfShortMatches()
        {
            DateTime day = DayWith(QuestKind.Minutes);
            PlayerProgress progress = Open();
            int target = Find(progress, QuestKind.Minutes, day).Quest.Target;
            // Ván một phút thường dừng ở 59,99 giây.
            for (int i = 0; i < target; i++)
            {
                Assert.IsFalse(Find(progress, QuestKind.Minutes, day).Done, $"Mới {i} phút");
                progress.Record(new MatchActivity { Seconds = 59.99f }, day);
            }
            Assert.IsTrue(Find(progress, QuestKind.Minutes, day).Done);
        }

        [Test]
        public void Waves_NeedASingleMatch()
        {
            DateTime day = DayWith(QuestKind.Waves);
            PlayerProgress progress = Open();
            int target = Find(progress, QuestKind.Waves, day).Quest.Target;
            for (int i = 0; i < target; i++) progress.Record(new MatchActivity { Waves = target - 1 }, day);
            Assert.IsFalse(Find(progress, QuestKind.Waves, day).Done);
            progress.Record(new MatchActivity { Waves = target }, day);
            Assert.IsTrue(Find(progress, QuestKind.Waves, day).Done);
        }

        [Test]
        public void Accuracy_IgnoresMatchesWithFewShots()
        {
            DateTime day = DayWith(QuestKind.Accuracy);
            PlayerProgress progress = Open();
            int few = _settings.AccuracyMinShots - 1;
            progress.Record(new MatchActivity { Shots = few, Hits = few }, day);
            Assert.AreEqual(0f, Find(progress, QuestKind.Accuracy, day).Amount);
            progress.Record(new MatchActivity { Shots = 100, Hits = 49 }, day);
            Assert.IsFalse(Find(progress, QuestKind.Accuracy, day).Done);
            progress.Record(new MatchActivity { Shots = 100, Hits = 50 }, day);
            Assert.IsTrue(Find(progress, QuestKind.Accuracy, day).Done);
        }

        [Test]
        public void Report_TellsLevelUpAndNewTitle_OnlyWhenTheyHappen()
        {
            PlayerProgress progress = Open();
            int firstTitle = _settings.Titles[0].Level;
            DateTime day = s_Today;
            ProgressReport report = progress.Record(new MatchActivity { Seconds = 60f }, day);
            Assert.IsFalse(report.LeveledUp);
            Assert.IsFalse(report.TitleIsNew);
            while (progress.Level.Level < firstTitle)
                report = progress.Record(new MatchActivity { Seconds = 300f, Kills = 30 }, day = day.AddDays(1));
            Assert.IsTrue(report.LeveledUp);
            Assert.IsTrue(report.TitleIsNew);
            Assert.AreSame(_settings.Titles[0], report.Title);
            report = progress.Record(new MatchActivity(), day);
            Assert.IsFalse(report.LeveledUp);
            Assert.IsFalse(report.TitleIsNew);
        }

        [TestCase("{\"version\":1,\"name\":\"An\"}")]
        [TestCase("{\"version\":1,\"name\":\"An\",\"progress\":{\"xp\":-5,\"day\":739613,\"matchXpToday\":-9," +
            "\"quests\":[{\"id\":\"đã_bỏ\",\"amount\":3},{\"id\":\"kills_10\",\"amount\":-1}]}}")]
        [TestCase("{\"version\":1,\"name\":\"An\",\"progress\":{\"day\":739977," +
            "\"quests\":[{\"id\":\"kills_10\"},{\"id\":\"kills_10\"},{\"id\":\"matches_2\"}]}}")]
        public void OldOrStrangeSave_StillWorks(string save)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, SaveStore.FileName), save);
            PlayerDataService player = OpenSave();
            Assert.AreEqual("An", player.Name);
            var progress = new PlayerProgress(player, _settings);
            Assert.AreEqual(1, progress.Level.Level);
            Assert.AreEqual(3, progress.Today(s_Today).Select(q => q.Quest.Id).Distinct().Count());
            Assert.AreEqual(15, progress.Record(new MatchActivity { Seconds = 60f }, s_Today).MatchXp);
        }

        [Test]
        public void DeletingAllData_ResetsTheLevel()
        {
            PlayerDataService player = OpenSave();
            var progress = new PlayerProgress(player, _settings);
            progress.Record(new MatchActivity { Seconds = 300f, Kills = 30 }, s_Today);
            player.ResetAll();
            Assert.AreEqual(1, progress.Level.Level);
            Assert.AreEqual(0, progress.Level.Xp);
            Assert.IsTrue(progress.Today(s_Today).All(q => !q.Done && q.Amount == 0f));
        }
    }
}
