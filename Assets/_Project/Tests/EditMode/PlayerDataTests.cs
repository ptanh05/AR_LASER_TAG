using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ARLaserTag.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Lưu hồ sơ trên máy: ghi rồi đọc lại, file hỏng, file bị khóa, tên và bảng điểm.</summary>
    [TestFixture]
    public class PlayerDataTests
    {
        private string _folder;
        private string SavePath => Path.Combine(_folder, SaveStore.FileName);

        [SetUp]
        public void SetUp() => _folder = Path.Combine(Path.GetTempPath(), "arlt_save_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private PlayerDataService Open() => new PlayerDataService(new SaveStore(_folder));

        private static MatchRecord Record(int score, string mode = "timed_60", long ticks = 1) =>
            new MatchRecord { mode = mode, score = score, shots = 10, hits = 5, kills = 2, utcTicks = ticks };

        private void WriteSave(string content)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SavePath, content);
        }

        [Test]
        public void FirstRun_HasDefaults_AndWritesNothing()
        {
            PlayerDataService player = Open();
            Assert.AreEqual(LoadStatus.New, player.LoadStatus);
            Assert.AreEqual("Người chơi", player.Name);
            Assert.AreNotEqual(player.PrimaryWeapon, player.SecondaryWeapon);
            Assert.IsFalse(File.Exists(SavePath));
        }

        [Test]
        public void EverythingSaved_IsThereNextTime()
        {
            PlayerDataService player = Open();
            player.SetName("Bắn Tỉa");
            player.SetAvatar(5);
            player.SetLastMode("timed_180");
            player.Equip("plasma_gun", true);
            player.EditOptions(o => { o.musicVolume = 0.25f; o.haptics = false; o.leftHanded = true; });
            player.RecordMatch(Record(700), 60f);

            PlayerDataService again = Open();
            Assert.AreEqual(LoadStatus.Loaded, again.LoadStatus);
            Assert.AreEqual("Bắn Tỉa", again.Name);
            Assert.AreEqual(5, again.Avatar);
            Assert.AreEqual("timed_180", again.LastMode);
            Assert.AreEqual("plasma_gun", again.PrimaryWeapon);
            Assert.AreEqual(0.25f, again.Options.musicVolume);
            Assert.IsFalse(again.Options.haptics);
            Assert.IsTrue(again.Options.leftHanded);
            Assert.AreEqual(700, again.BestScore("timed_60"));
            Assert.AreEqual(1, again.Stats.matches);
            Assert.AreEqual(60f, again.Stats.playSeconds);
            Assert.IsFalse(File.Exists(SavePath + ".tmp"));
        }

        [Test]
        public void Options_AreWrittenOnlyOnFlush()
        {
            PlayerDataService player = Open();
            int changes = 0;
            player.Changed += () => changes++;
            player.EditOptions(o => o.soundVolume = 5f);
            Assert.AreEqual(1f, player.Options.soundVolume, "Âm lượng phải nằm trong 0–1.");
            Assert.AreEqual(1, changes);
            Assert.IsFalse(File.Exists(SavePath));
            player.Flush();
            Assert.AreEqual(1f, Open().Options.soundVolume);
        }

        [Test]
        public void SaveWithoutMuteOption_KeepsItsSound_AndRemembersTheChoice()
        {
            WriteSave("{\"name\":\"Cũ\",\"options\":{\"musicVolume\":0.25,\"soundVolume\":0.5,\"haptics\":true}}");
            PlayerDataService player = Open();
            Assert.IsFalse(player.Options.muted);
            Assert.AreEqual(0.25f, player.Options.musicVolume);
            player.EditOptions(o => o.muted = true);
            player.Flush();
            Assert.IsTrue(Open().Options.muted);
            Assert.AreEqual(0.25f, Open().Options.musicVolume);
        }

        [TestCase("không phải json")]
        [TestCase("{\"name\":\"A\"")]
        [TestCase("")]
        public void CorruptFile_IsKeptAside_AndGameStartsFresh(string content)
        {
            WriteSave(content);
            LogAssert.Expect(LogType.Warning, new Regex("File lưu bị hỏng"));
            PlayerDataService player = Open();
            Assert.AreEqual(LoadStatus.Recovered, player.LoadStatus);
            Assert.AreEqual("Người chơi", player.Name);
            Assert.AreEqual(content, File.ReadAllText(new SaveStore(_folder).CorruptCopyPath));
            player.SetName("Mới");
            Assert.AreEqual("Mới", Open().Name);
        }

        [Test]
        public void LockedFile_IsNeverOverwritten()
        {
            Open().SetName("Cũ");
            PlayerDataService player;
            int failures = 0;
            LogAssert.Expect(LogType.Warning, new Regex("Không đọc được file lưu"));
            using (new FileStream(SavePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                player = Open();
            }
            Assert.AreEqual(LoadStatus.Unreadable, player.LoadStatus);
            player.SaveFailed += () => failures++;
            player.SetName("Khác");
            Assert.AreEqual(1, failures);
            Assert.AreEqual("Cũ", Open().Name);
        }

        [Test]
        public void SaveFailure_IsReported_ThenRecovers()
        {
            PlayerDataService player = Open();
            player.SetName("Một");
            int failures = 0;
            player.SaveFailed += () => failures++;
            LogAssert.Expect(LogType.Warning, new Regex("Không ghi được file lưu"));
            using (new FileStream(SavePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                player.SetName("Hai");
            Assert.AreEqual(1, failures);
            Assert.AreEqual("Hai", player.Name);
            player.SetName("Ba");
            Assert.AreEqual(1, failures);
            Assert.AreEqual("Ba", Open().Name);
        }

        [Test]
        public void HandEditedFile_IsRepaired()
        {
            WriteSave("{\"name\":\"<b>x</b>\",\"avatar\":-4,\"options\":{\"musicVolume\":9}," +
                      "\"records\":[{\"mode\":\"timed_60\",\"score\":-5},{\"mode\":\"timed_60\",\"score\":5,\"utcTicks\":-1}," +
                      "{\"mode\":\"timed_60\",\"score\":50,\"utcTicks\":1}]}");
            PlayerDataService player = Open();
            Assert.AreEqual(LoadStatus.Loaded, player.LoadStatus);
            Assert.AreEqual("bxb", player.Name);
            Assert.AreEqual(0, player.Avatar);
            Assert.AreEqual(1f, player.Options.musicVolume);
            Assert.AreEqual(1, player.Records("timed_60").Count);
        }

        [TestCase("  Nguyễn   Văn  A ", "Nguyễn Văn A")]
        [TestCase("", "Người chơi")]
        [TestCase(null, "Người chơi")]
        [TestCase("😀★<>", "Người chơi")]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUV", "ABCDEFGHIJKLMNOP")]
        [TestCase("Ti\u00ea\u0301ng", "Tiếng")]
        public void CleanName_KeepsOnlyDrawableText(string input, string expected) =>
            Assert.AreEqual(expected, PlayerDataService.CleanName(input));

        [Test]
        public void Equip_SameWeaponInOtherSlot_Swaps()
        {
            PlayerDataService player = Open();
            string primary = player.PrimaryWeapon, secondary = player.SecondaryWeapon;
            player.Equip(secondary, true);
            Assert.AreEqual(secondary, player.PrimaryWeapon);
            Assert.AreEqual(primary, player.SecondaryWeapon);
            player.Equip("laser_sniper", false);
            Assert.AreEqual(secondary, player.PrimaryWeapon);
            Assert.AreEqual("laser_sniper", player.SecondaryWeapon);
        }

        [Test]
        public void RecordVersus_CountsMatchesAndWins()
        {
            PlayerDataService player = Open();
            player.RecordVersus(true, 60f);
            player.RecordVersus(false, 30f);
            Assert.AreEqual(2, Open().Stats.versusMatches);
            Assert.AreEqual(1, player.Stats.versusWins);
            Assert.AreEqual(90f, player.Stats.playSeconds);
            Assert.AreEqual(0, player.Stats.matches, "Không lẫn với ván chơi một mình.");
        }

        [Test]
        public void RecordSurvival_KeepsBestWaveAndCountsGold()
        {
            PlayerDataService player = Open();
            player.RecordSurvival(5, true, 60f);
            player.RecordSurvival(3, false, 30f);
            PlayerStats saved = Open().Stats;
            Assert.AreEqual(2, saved.survivalMatches);
            Assert.AreEqual(5, saved.survivalBestWave, "Trận sau kém hơn không làm mất kỷ lục.");
            Assert.AreEqual(1, saved.survivalGold);
            Assert.AreEqual(90f, saved.playSeconds);
            Assert.AreEqual(0, saved.versusMatches, "Không lẫn với trận đấu với bạn bè.");
        }

        [Test]
        public void RecordMatch_RanksPerMode_KeepsTenBest_OlderWinsTie()
        {
            PlayerDataService player = Open();
            for (int i = 1; i <= 10; i++) Assert.AreEqual(1, player.RecordMatch(Record(i * 100, ticks: i), 60f));
            Assert.AreEqual(1, player.RecordMatch(Record(50, "timed_120"), 60f), "Mỗi chế độ có bảng riêng.");
            Assert.AreEqual(0, player.RecordMatch(Record(100, ticks: 20), 60f), "Bằng điểm hạng chót thì không vào bảng.");
            Assert.AreEqual(0, player.RecordMatch(Record(0, ticks: 21), 60f), "Ván không điểm không vào bảng.");
            Assert.AreEqual(4, player.RecordMatch(Record(800, ticks: 22), 60f), "Bằng điểm thì đứng sau ván cũ.");

            Assert.AreEqual(new[] { 1000, 900, 800, 800, 700, 600, 500, 400, 300, 200 },
                player.Records("timed_60").Select(r => r.score).ToArray());
            Assert.AreEqual(8, player.Records("timed_60")[2].utcTicks);
            Assert.AreEqual(1000, player.BestScore("timed_60"));
            Assert.AreEqual(14, player.Stats.matches);
        }

        [Test]
        public void ResetAll_ForgetsEverything_OnDiskToo()
        {
            PlayerDataService player = Open();
            player.SetName("Ai đó");
            player.RecordMatch(Record(10), 60f);
            player.ResetAll();
            PlayerDataService again = Open();
            Assert.AreEqual("Người chơi", again.Name);
            Assert.AreEqual(0, again.Stats.matches);
            Assert.AreEqual(0, again.BestScore("timed_60"));
        }

        [Test]
        public void ResetAll_AlsoDeletesTheCopyOfABrokenSave()
        {
            WriteSave("{ \"name\": \"Ai đó\"");
            LogAssert.Expect(LogType.Warning, new Regex("bị hỏng"));
            PlayerDataService player = Open();
            string copy = new SaveStore(_folder).CorruptCopyPath;
            Assert.IsTrue(File.Exists(copy));
            player.ResetAll();
            Assert.IsFalse(File.Exists(copy));
        }

        [Test]
        public void RecordSoloSurvival_KeepsBestWave_AndAccumulatesStats()
        {
            PlayerDataService player = Open();
            player.RecordSoloSurvival(5, kills: 20, shots: 50, hits: 30, seconds: 120f);
            player.RecordSoloSurvival(3, kills: 10, shots: 25, hits: 15, seconds: 60f);

            Assert.AreEqual(5, player.SoloSurvivalBestWave, "Trận sau kém hơn không làm mất kỷ lục.");
            Assert.AreEqual(2, player.Stats.matches, "Đếm vào số ván hiện ở trang chủ và hồ sơ.");
            Assert.AreEqual(0, player.Stats.survivalMatches, "Không lẫn với số trận chơi trong phòng.");
            Assert.AreEqual(30, player.Stats.kills, "Cộng dồn số hạ.");
            Assert.AreEqual(75, player.Stats.shots, "Cộng dồn số bắn.");
            Assert.AreEqual(45, player.Stats.hits, "Cộng dồn số trúng.");
            Assert.AreEqual(180f, player.Stats.playSeconds, 0.001f, "Cộng dồn thời gian chơi.");
        }

        [Test]
        public void RecordSoloSurvival_SaveReload_KeepsAllStats()
        {
            Open().RecordSoloSurvival(7, kills: 30, shots: 80, hits: 50, seconds: 200f);
            PlayerDataService again = Open();
            Assert.AreEqual(LoadStatus.Loaded, again.LoadStatus);
            Assert.AreEqual(7, again.SoloSurvivalBestWave);
            Assert.AreEqual(30, again.Stats.kills);
            Assert.AreEqual(80, again.Stats.shots);
            Assert.AreEqual(200f, again.Stats.playSeconds, 0.001f);
        }

        [Test]
        public void RecordSoloSurvival_OldFileWithoutField_DefaultsToZero()
        {
            // Giả lập file lưu cũ không có trường soloSurvivalBestWave.
            WriteSave("{\"stats\":{\"survivalBestWave\":5}}");
            PlayerDataService player = Open();
            Assert.AreEqual(LoadStatus.Loaded, player.LoadStatus);
            Assert.AreEqual(0, player.SoloSurvivalBestWave,
                "File lưu không có trường thì mặc định về 0.");
            Assert.AreEqual(5, player.Stats.survivalBestWave,
                "Trường của Sinh Tồn đồng đội vẫn đọc bình thường.");
        }

        [Test]
        public void RecordSoloSurvival_ResetAll_ClearsToZero()
        {
            PlayerDataService player = Open();
            player.RecordSoloSurvival(10, kills: 50, shots: 100, hits: 70, seconds: 300f);
            player.ResetAll();
            PlayerDataService again = Open();
            Assert.AreEqual(0, again.SoloSurvivalBestWave, "ResetAll xóa kỷ lục solo.");
            Assert.AreEqual(0, again.Stats.kills, "ResetAll xóa số hạ.");
        }

        [Test]
        public void RecordSoloSurvival_DoesNotAffectRoomSurvivalBestWave()
        {
            PlayerDataService player = Open();
            player.RecordSoloSurvival(10, kills: 0, shots: 0, hits: 0, seconds: 0f);
            Assert.AreEqual(0, player.Stats.survivalBestWave,
                "RecordSoloSurvival không ảnh hưởng tới kỷ lục Sinh Tồn đồng đội.");
            Assert.AreEqual(10, player.SoloSurvivalBestWave,
                "SoloSurvivalBestWave được cập nhật đúng.");
        }

        // ---- Màn hình chào ----

        [Test]
        public void Welcome_IsNeededOnce_AndKeepsNameAndAvatar()
        {
            PlayerDataService player = Open();
            Assert.IsTrue(player.NeedsWelcome, "Vừa cài xong thì phải chào.");
            player.FinishWelcome("  Tia  <b>Chớp", 3);

            PlayerDataService reopened = Open();
            Assert.IsFalse(reopened.NeedsWelcome, "Chỉ chào một lần.");
            Assert.AreEqual("Tia bChớp", reopened.Name);
            Assert.AreEqual(3, reopened.Avatar);
            Assert.IsFalse(reopened.TutorialDone, "Chào xong vẫn phải học.");
        }

        [Test]
        public void Welcome_WithNoName_UsesTheDefault_AndIsNotAskedAgain()
        {
            Open().FinishWelcome("", -1);
            Assert.IsFalse(Open().NeedsWelcome);
            Assert.AreEqual(PlayerDataService.DefaultName, Open().Name);
            Assert.AreEqual(0, Open().Avatar);
        }

        // File lưu của bản chưa có màn hình chào.
        [TestCase("\"name\":\"Cũ\"", false)]
        [TestCase("\"tutorialDone\":true", false)]
        [TestCase("\"stats\":{\"matches\":5}", false)]
        [TestCase("\"stats\":{\"versusMatches\":1}", false)]
        [TestCase("\"stats\":{\"survivalMatches\":1}", false)]
        [TestCase("\"avatar\":2", true)]
        public void Welcome_IsSkipped_ForOldPlayers(string field, bool needed)
        {
            WriteSave("{\"version\":1," + field + "}");
            Assert.AreEqual(needed, Open().NeedsWelcome);
        }

        [Test]
        public void Welcome_ComesBack_AfterReset()
        {
            Open().FinishWelcome("Tia", 1);
            Open().ResetAll();
            Assert.IsTrue(Open().NeedsWelcome);
        }

        // ---- TutorialDone ----

        [Test]
        public void TutorialDone_DefaultIsFalse()
        {
            PlayerDataService player = Open();
            Assert.IsFalse(player.TutorialDone, "Người chơi mới chưa xem hướng dẫn.");
        }

        [Test]
        public void SetTutorialDone_SavesAndReloads()
        {
            Open().SetTutorialDone(true);
            Assert.IsTrue(Open().TutorialDone, "SetTutorialDone(true) phải được lưu vào file.");
        }

        [Test]
        public void Repair_SetsTutorialDone_WhenMatchesGreaterThanZero()
        {
            // Giả lập file lưu cũ: có matches nhưng không có tutorialDone.
            WriteSave("{\"version\":1,\"name\":\"Cũ\",\"avatar\":0," +
                      "\"primaryWeapon\":\"laser_rifle\",\"secondaryWeapon\":\"laser_pistol\"," +
                      "\"lastMode\":\"\",\"options\":{},\"stats\":{\"matches\":5},\"records\":[]}");
            PlayerDataService player = Open();
            Assert.IsTrue(player.TutorialDone,
                "Người chơi cũ có matches>0 phải được coi là đã xem hướng dẫn.");
        }

        [Test]
        public void Repair_DoesNotSetTutorialDone_WhenNoMatches()
        {
            WriteSave("{\"version\":1,\"name\":\"Mới\",\"avatar\":0," +
                      "\"primaryWeapon\":\"laser_rifle\",\"secondaryWeapon\":\"laser_pistol\"," +
                      "\"lastMode\":\"\",\"options\":{},\"stats\":{\"matches\":0},\"records\":[]}");
            PlayerDataService player = Open();
            Assert.IsFalse(player.TutorialDone,
                "Người chơi chưa có trận nào thì chưa xem hướng dẫn.");
        }
    }
}
