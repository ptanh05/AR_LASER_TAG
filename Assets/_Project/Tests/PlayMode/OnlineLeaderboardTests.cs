using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Player;
using ARLaserTag.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Xem, tham gia, gửi điểm và rời bảng xếp hạng chung, với máy chủ giả.</summary>
    [TestFixture]
    public class OnlineLeaderboardTests : MatchPlayTestBase
    {
        private const string k_LocalScope = "Choice1";
        private const string k_NotJoined = "Điểm của bạn chỉ được gửi lên bảng sau khi bạn tham gia";
        private const string k_Failed = "Không tải được bảng xếp hạng.\nHãy kiểm tra kết nối mạng rồi thử lại.";
        private const string k_Waiting = "Điểm của bạn đang chờ gửi";
        private const float k_FadeSeconds = 0.3f;
        private const float k_LongerThanRetry = 6f;
        private const float k_LongerThanAsking = 4f;

        private readonly List<string> _problems = new List<string>();

        [SetUp]
        public void ClearProblems() => _problems.Clear();

        private static OnlineRow[] Rows() => MenuDriver.Menu.Current.GetComponentsInChildren<OnlineRow>(false);

        private static bool IsMine(OnlineRow row) => row.GetComponentsInChildren<Image>().Any(m => m.name == "Outline");

        private bool OnlyReadsTheBoard() => Server.Calls.All(c => c.Method == "GET" && c.Token == "");

        private static bool SwitchIsOn() =>
            MenuDriver.Menu.Current.GetComponentsInChildren<Toggle>().Single(t => t.name == "OnlineToggle").isOn;

        private IEnumerator Inspect()
        {
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            _problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
        }

        private static IEnumerator TurnOnInSettings()
        {
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            yield return MenuDriver.TapTo("BackButton", "Home");
        }

        // Boss trừ điểm người đứng yên, nên hạ hai mục tiêu để cuối ván vẫn còn điểm.
        private IEnumerator FinishWithPoints()
        {
            yield return KillTarget();
            Time.timeScale = 20f;
            yield return WaitUntilOrFail(() => _target.IsAlive, k_CountdownTimeout, "Mục tiêu phải trở lại");
            Time.timeScale = 1f;
            yield return KillTarget();
            yield return RunOutTheClock();
        }

        [UnityTest]
        public IEnumerator Settings_AskBeforeTurningOn_AndBeforeDeleting()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            Assert.IsFalse(SwitchIsOn(), "[ARLT] Phải tắt cho tới khi người chơi đồng ý.");

            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return Inspect();
            yield return MenuDriver.TapTo("CancelButton", "Settings");
            Assert.IsFalse(SwitchIsOn());
            Assert.IsFalse(Saved().Options.onlineRanking);

            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            Assert.IsTrue(SwitchIsOn());
            Assert.IsTrue(Saved().Options.onlineRanking);

            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return Inspect();
            yield return MenuDriver.TapTo("CancelButton", "Settings");
            Assert.IsTrue(SwitchIsOn());
            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            Assert.IsFalse(SwitchIsOn());
            Assert.IsFalse(Saved().Options.onlineRanking);
            Assert.IsEmpty(Server.Calls, "[ARLT] Chưa gửi điểm nào thì không có gì để gọi máy chủ.");
            Assert.IsEmpty(_problems, string.Join("\n", _problems));
        }

        [UnityTest]
        public IEnumerator Screen_ShowsEveryState()
        {
            Server.Slow = true;
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            Assert.IsTrue(ResultShows("Đang tải…"));
            Assert.IsTrue(ResultShows(k_NotJoined));
            yield return Inspect();
            Server.Release();
            Assert.IsTrue(ResultShows("Chưa ai có điểm ở chế độ này.\nHãy là người đầu tiên!"));

            Server.Failure = -1;
            MenuDriver.Tap("Tab_timed_120");
            Assert.IsTrue(ResultShows(k_Failed));
            yield return Inspect();

            // Chưa tham gia vẫn xem và kéo được tới người cuối bảng.
            Server.Failure = 0;
            for (int i = 0; i < 60; i++) Server.Rivals.Add(123456 - i * 1000);
            MenuDriver.Tap("RetryButton");
            Assert.IsTrue(ResultShows("123.456"));
            Assert.IsFalse(ResultShows("50"));
            yield return Inspect();
            var scroll = MenuDriver.Menu.Current.GetComponentInChildren<ScrollRect>();
            Assert.IsNull(Finger.WhyUntouchable(scroll.viewport));
            scroll.verticalNormalizedPosition = 0f;
            yield return null;
            Assert.IsTrue(ResultShows("50"), "[ARLT] Kéo hết phải tới hạng 50.");
            Assert.IsFalse(ResultShows("123.456"));
            yield return Inspect();
            Assert.IsTrue(OnlyReadsTheBoard(), "[ARLT] Chưa đồng ý thì chỉ được tải bảng về.");

            yield return MenuDriver.TapTo("JoinButton", "Dialog");
            yield return MenuDriver.TapTo("CancelButton", "Leaderboard");
            Assert.IsTrue(ResultShows(k_NotJoined));
            yield return MenuDriver.TapTo("JoinButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Leaderboard");
            Assert.IsFalse(ResultShows(k_NotJoined));
            Assert.IsTrue(ResultShows("Bạn chưa có điểm trên bảng này"));
            Assert.IsTrue(OnlyReadsTheBoard(), "[ARLT] Chưa có điểm nào thì không có gì để gửi.");
            yield return Inspect();

            // Kết quả của thẻ cũ về muộn không được đè lên thẻ đang xem.
            Server.Slow = true;
            MenuDriver.Tap("Tab_timed_180");
            MenuDriver.Tap(k_LocalScope);
            Server.Release();
            Assert.IsEmpty(Rows());
            Assert.IsTrue(ResultShows("Điểm được lưu trên máy này"));
            yield return Inspect();
            Assert.IsEmpty(_problems, string.Join("\n", _problems));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator FirstScore_AsksOnce_ThenJoiningSendsBestOfEveryMode()
        {
            for (int i = 0; i < 60; i++) Server.Rivals.Add(100000 + i);
            var store = new SaveStore(SaveFolder);
            PlayerData data = store.Load(out _);
            data.options.onlineAsked = false;
            data.records.Add(new MatchRecord
                { mode = "timed_120", score = 4321, shots = 60, hits = 50, kills = 9, bossDefeated = true, utcTicks = 1 });
            Assert.IsTrue(store.Save(data));
            yield return OpenScene();
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return FinishWithPoints();
            Assert.IsTrue(ResultShows("Bấm Bảng xếp hạng để so điểm với mọi người chơi"));
            yield return Inspect();
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Dialog", k_LongerThanAsking, "Phải hỏi sau ván đầu có điểm");
            yield return Inspect();
            yield return MenuDriver.TapTo("CancelButton", "Result");
            Assert.IsFalse(Saved().Options.onlineRanking);

            yield return MenuDriver.TapTo("AgainButton", null);
            yield return WaitForCountdown();
            yield return FinishWithPoints();
            yield return new WaitForSecondsRealtime(k_LongerThanAsking);
            Assert.AreEqual("Result", MenuDriver.Screen, "[ARLT] Đã từ chối thì không tự hỏi lại.");
            Assert.IsEmpty(Server.Calls, "[ARLT] Chưa đồng ý thì không được gửi gì.");

            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            yield return MenuDriver.TapTo("JoinButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Leaderboard");
            yield return WaitUntilOrFail(() => Server.MyScores.Count == 2, k_TimeoutScene, "Phải gửi điểm cao nhất của từng chế độ");
            Assert.AreEqual(Saved().BestScore("timed_60"), Server.MyScores["timed_60"]);
            Assert.AreEqual(4321, Server.MyScores["timed_120"]);
            string[] sent = Server.Calls.Where(c => c.Path == "/scores").Select(c => c.Json).ToArray();
            StringAssert.Contains("timed_60", sent[0], "[ARLT] Chế độ đang xem phải được gửi trước.");
            StringAssert.Contains("\"bossDefeated\":true", sent[1]);
            Assert.IsTrue(ResultShows("Hạng 61"), "[ARLT] Ngoài 50 người đầu vẫn phải biết hạng của mình.");
            Assert.IsFalse(Rows().Any(IsMine));
            yield return Inspect();

            yield return MenuDriver.TapTo("BackButton", "Result");
            Assert.IsTrue(ResultShows("Hạng 61 trong tất cả người chơi"));
            yield return Inspect();
            Assert.IsEmpty(_problems, string.Join("\n", _problems));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator MatchScore_WaitsForNetwork_ThenAppearsOnBoard_AndCanBeDeleted()
        {
            Server.Rivals.AddRange(new[] { 100000, 1 });
            Server.Failure = -1;
            yield return MenuDriver.SkipSplash();
            yield return TurnOnInSettings();
            // Các bài đấu bắt đầu từ màn hình khởi động nên mở lại game; lựa chọn phải được nhớ.
            yield return OpenScene();
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return FinishWithPoints();
            int score = Saved().BestScore("timed_60");
            Assert.Greater(score, 0, "[ARLT] Mất mạng vẫn phải lưu điểm trên máy.");
            yield return WaitUntilOrFail(() => Server.Calls.Count > 0, k_TimeoutScene, "Phải thử gửi điểm");
            Assert.IsTrue(ResultShows("Điểm đang chờ gửi lên bảng xếp hạng chung"));

            // Còn một điểm chờ gửi, và chơi lâu hơn thời gian chờ để thử lại.
            int calls = Server.Calls.Count;
            yield return MenuDriver.TapTo("AgainButton", null);
            yield return WaitForCountdown();
            yield return new WaitForSecondsRealtime(k_LongerThanRetry);
            Assert.AreEqual(calls, Server.Calls.Count, "[ARLT] Đang chơi thì không gọi máy chủ.");
            yield return RunOutTheClock();
            yield return WaitUntilOrFail(() => Server.Calls.Count > calls, k_TimeoutScene, "Về menu thì thử gửi lại");

            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            Assert.IsTrue(ResultShows(k_Failed));
            Assert.IsTrue(ResultShows(k_Waiting));
            yield return Inspect();

            Server.Failure = 0;
            MenuDriver.Tap("RetryButton");
            yield return WaitUntilOrFail(() => Server.MyScores.Count == 1, k_TimeoutScene, "Có mạng lại thì gửi ngay");
            Assert.AreEqual(score, Server.MyScores["timed_60"]);
            Assert.IsTrue(ResultShows("Bạn là " + FakeLeaderboardServer.PlayerName));
            Assert.IsTrue(ResultShows("Hạng 2"));
            Assert.IsFalse(ResultShows(k_Waiting));
            Assert.AreEqual(3, Rows().Length);
            for (int i = 0; i < 3; i++) Assert.AreEqual(i == 1, IsMine(Rows()[i]), $"[ARLT] Dòng {i + 1}");
            yield return Inspect();

            yield return MenuDriver.TapTo("BackButton", "Result");
            Assert.IsTrue(ResultShows("Hạng 2 trong tất cả người chơi"));
            yield return Inspect();
            yield return MenuDriver.TapTo("HomeButton", "Home");
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("OnlineToggle", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            yield return WaitUntilOrFail(() => !Server.HasPlayer, k_TimeoutScene, "Tắt thì phải xóa trên máy chủ");
            Assert.AreEqual(score, Saved().BestScore("timed_60"), "[ARLT] Điểm trên máy vẫn còn.");
            Assert.IsEmpty(_problems, string.Join("\n", _problems));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ResetData_AlsoDeletesOnlinePlayer()
        {
            yield return MenuDriver.SkipSplash();
            yield return TurnOnInSettings();
            yield return OpenScene();
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return FinishWithPoints();
            yield return WaitUntilOrFail(() => Server.MyScores.Count == 1, k_TimeoutScene, "Phải gửi điểm");

            yield return MenuDriver.TapTo("HomeButton", "Home");
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("ResetButton", "Dialog");
            yield return Inspect();
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            Assert.IsFalse(SwitchIsOn());
            yield return WaitUntilOrFail(() => !Server.HasPlayer, k_TimeoutScene, "Phải xóa trên máy chủ");
            Assert.IsEmpty(_problems, string.Join("\n", _problems));
        }
    }
}
