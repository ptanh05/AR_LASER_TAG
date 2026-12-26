using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Bật, xem, gửi điểm và xóa khỏi bảng xếp hạng trên mạng, với máy chủ giả.</summary>
    [TestFixture]
    public class OnlineLeaderboardTests : MatchPlayTestBase
    {
        private const string k_OnlineScope = "Choice1";
        private const string k_Off = "Bật bảng xếp hạng trên mạng để so điểm với những người chơi khác.";
        private const string k_Failed = "Không tải được bảng xếp hạng.\nHãy kiểm tra kết nối mạng rồi thử lại.";
        private const string k_Waiting = "Điểm mới đang chờ gửi";
        private const float k_FadeSeconds = 0.3f;
        private const float k_LongerThanRetry = 6f;

        private readonly List<string> _problems = new List<string>();

        [SetUp]
        public void ClearProblems() => _problems.Clear();

        private static OnlineRow[] Rows() => MenuDriver.Menu.Current.GetComponentsInChildren<OnlineRow>(false);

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
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            MenuDriver.Tap(k_OnlineScope);
            Assert.IsTrue(ResultShows(k_Off));
            Assert.IsEmpty(Server.Calls, "[ARLT] Chưa đồng ý thì không được gọi máy chủ.");
            yield return Inspect();

            Server.Slow = true;
            yield return MenuDriver.TapTo("ActionButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Leaderboard");
            Assert.IsTrue(ResultShows("Đang tải…"));
            yield return Inspect();
            Server.Release();
            Assert.IsTrue(ResultShows("Chưa ai có điểm ở chế độ này.\nHãy là người đầu tiên!"));
            Assert.IsTrue(ResultShows("Bạn chưa có điểm trên mạng"));
            yield return Inspect();

            Server.Failure = -1;
            MenuDriver.Tap("Tab_timed_120");
            Assert.IsTrue(ResultShows(k_Failed));
            yield return Inspect();

            Server.Failure = 0;
            for (int i = 0; i < 12; i++) Server.Rivals.Add(123456 - i * 1000);
            MenuDriver.Tap("ActionButton");
            Assert.AreEqual(10, Rows().Length);
            Assert.IsTrue(ResultShows("123.456"));
            yield return Inspect();

            // Kết quả của thẻ cũ về muộn không được đè lên thẻ đang xem.
            Server.Slow = true;
            MenuDriver.Tap("Tab_timed_180");
            MenuDriver.Tap("Choice0");
            Server.Release();
            Assert.IsEmpty(Rows());
            Assert.IsTrue(ResultShows("Điểm được lưu trên máy này"));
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

            // Còn một điểm chờ gửi, và chơi lâu hơn thời gian chờ để thử lại.
            int calls = Server.Calls.Count;
            yield return MenuDriver.TapTo("AgainButton", null);
            yield return WaitForCountdown();
            yield return new WaitForSecondsRealtime(k_LongerThanRetry);
            Assert.AreEqual(calls, Server.Calls.Count, "[ARLT] Đang chơi thì không gọi máy chủ.");
            yield return RunOutTheClock();
            yield return WaitUntilOrFail(() => Server.Calls.Count > calls, k_TimeoutScene, "Về menu thì thử gửi lại");

            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            MenuDriver.Tap(k_OnlineScope);
            Assert.IsTrue(ResultShows(k_Failed));
            Assert.IsTrue(ResultShows(k_Waiting));
            yield return Inspect();

            Server.Failure = 0;
            MenuDriver.Tap("ActionButton");
            yield return WaitUntilOrFail(() => Server.MyScores.Count == 1, k_TimeoutScene, "Có mạng lại thì gửi ngay");
            Assert.AreEqual(score, Server.MyScores["timed_60"]);
            Assert.IsTrue(ResultShows(FakeLeaderboardServer.PlayerName));
            Assert.IsTrue(ResultShows("Hạng 2"));
            Assert.IsFalse(ResultShows(k_Waiting));
            Assert.AreEqual(3, Rows().Length);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(i == 1, Rows()[i].GetComponentsInChildren<Image>().Any(m => m.name == "Outline"), $"[ARLT] Dòng {i + 1}");
            yield return Inspect();

            yield return MenuDriver.TapTo("BackButton", "Result");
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
