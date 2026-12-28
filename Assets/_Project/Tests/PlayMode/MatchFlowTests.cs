using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Một ván tính giờ có boss từ đầu tới bảng kết quả, cùng tạm dừng, chơi lại và bỏ ván.</summary>
    [TestFixture]
    public class MatchFlowTests : MatchPlayTestBase
    {
        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TimedMatch_FromCountdownToLeaderboard_ThenAgain()
        {
            yield return StartMatch();
            Assert.AreEqual(2, _weapons.Inventory.Count, "[ARLT] Ván tính giờ chỉ mang hai khẩu.");
            Assert.AreEqual("1:00", HudText("TimeText"));
            Assert.AreEqual("0", HudText("ScoreText"));
            Assert.AreEqual(MusicTrack.Battle, FindInScene<MusicPlayer>().Track);

            int ammo = _weapons.Inventory.Current.Ammo;
            Finger.Press(_hud, "FireButton");
            yield return new WaitForSeconds(0.5f);
            Finger.Release();
            Assert.AreEqual(ammo, _weapons.Inventory.Current.Ammo, "[ARLT] Chưa đếm xong thì chưa được bắn.");
            yield return WaitForCountdown();

            yield return KillTarget();
            Assert.AreEqual(200, Score(), "[ARLT] 100 máu cộng 100 điểm hạ mục tiêu.");
            var problems = new List<string>(UiInspection.Problems(_hud));

            // Đánh boss tới khi hạ được, rồi mục tiêu thường trở lại.
            yield return WaitForBoss();
            problems.AddRange(UiInspection.Problems(_hud));
            yield return ShootAt(() => _boss.Boss.Center, () => _boss.Brain == null, 24f, "Bắn trúng đều thì phải hạ được boss");
            Assert.IsTrue(HudShows("DefeatedBanner"));
            problems.AddRange(UiInspection.Problems(_hud));
            foreach (PracticeTarget t in _view.Targets) Assert.IsTrue(t.gameObject.activeInHierarchy);
            int beforeEnd = Score();
            Assert.Greater(beforeEnd, 600);
            Debug.Log($"[ARLT] Hạ boss khi còn {HudText("TimeText")}, {beforeEnd} điểm.");
            yield return RunOutTheClock();
            yield return new WaitForSecondsRealtime(0.3f);
            problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
            Assert.IsNull(FindVisibleContent(_hud));

            int score = Saved().BestScore("timed_60");
            Assert.AreEqual(beforeEnd, score);
            Assert.IsTrue(ResultShows("Đã hạ"));
            Assert.AreEqual(1, Saved().Stats.matches);
            Assert.GreaterOrEqual(Saved().Stats.kills, 2);
            Assert.AreEqual(60f, Saved().Stats.playSeconds, 0.01f);
            Assert.IsTrue(ResultShows(score.ToString("N0", TextCatalog.Numbers)));
            Assert.IsTrue(ResultShows("Kỷ lục đầu tiên của bạn!"));
            AssertXpStripMatchesSave(xpBefore: 0);
            int xpAfterFirst = SavedProgress().xp;

            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
            MenuDriver.Tap("Choice1");
            yield return new WaitForSecondsRealtime(0.3f);
            problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
            Assert.AreEqual(1, MenuDriver.Menu.Current.GetComponentsInChildren<RecordRow>(false).Length);
            yield return MenuDriver.TapTo("BackButton", "Result");

            yield return MenuDriver.TapTo("AgainButton", null);
            Assert.IsNotNull(FindVisibleContent(_hud), "[ARLT] Sân còn dùng được thì vào thẳng ván mới.");
            Assert.AreEqual("0", HudText("ScoreText"));
            Assert.IsTrue(_target.IsAlive);
            yield return WaitForCountdown();
            yield return RunOutTheClock();
            Assert.IsTrue(ResultShows("Chưa hạ"));
            AssertXpStripMatchesSave(xpAfterFirst);
            Assert.AreEqual(2, Saved().Stats.matches);
            Assert.AreEqual(1, Saved().Records("timed_60").Count, "[ARLT] Ván không điểm không vào bảng.");
            PressBack();
            Assert.AreEqual("Home", MenuDriver.Screen);
            yield return new WaitForSecondsRealtime(0.3f);
            problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pause_FreezesMatch_ResumeCountsDownAndKeepsScore()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return KillTarget();
            string score = HudText("ScoreText");

            Finger.Tap(_hud, "PauseButton");
            Assert.AreEqual("Pause", MenuDriver.Screen);
            Assert.AreEqual(0f, Time.timeScale);
            string time = HudText("TimeText");
            yield return new WaitForSecondsRealtime(1.5f);
            var problems = UiInspection.Problems(MenuDriver.Menu.Current);
            Assert.IsEmpty(problems, string.Join("\n", problems));

            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("BackButton", "Pause");
            Assert.AreEqual(0f, Time.timeScale);
            yield return MenuDriver.TapTo("ResumeButton", null);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(score, HudText("ScoreText"));
            Assert.AreEqual(time, HudText("TimeText"));
            yield return WaitForCountdown();
            Assert.AreEqual(score, HudText("ScoreText"));

            // Nút Back: dừng khi đang bắn, chơi tiếp khi đang dừng.
            PressBack();
            Assert.AreEqual("Pause", MenuDriver.Screen);
            PressBack();
            Assert.IsNull(MenuDriver.Screen);
            Assert.IsNotNull(FindVisibleContent(_hud));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator PhoneCall_PausesMatch()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            FindInScene<AppBootstrap>().SendMessage("OnApplicationPause", true);
            FindInScene<AppBootstrap>().SendMessage("OnApplicationPause", false);
            Assert.AreEqual("Pause", MenuDriver.Screen);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LeavingMatch_AsksFirst_AndSavesNothing()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            yield return KillTarget();
            Finger.Tap(_hud, "PauseButton");

            yield return MenuDriver.TapTo("HomeButton", "Dialog");
            yield return MenuDriver.TapTo("CancelButton", "Pause");

            // Từ phần chỉnh sân cũng phải hỏi, vì ván vẫn đang dở.
            yield return MenuDriver.TapTo("ArenaButton", null);
            Assert.IsNotNull(FindVisibleContent(_setupPanel));
            Finger.Tap(FindInScene<SessionStatusPanel>(), "HomeButton");
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            // Hộp thoại chưa vẽ xong thì cú chạm thứ hai vẫn trúng nút này; chỉ được hỏi một lần.
            FindInScene<SessionStatusPanel>().GetComponentsInChildren<Button>(false).Single(b => b.name == "HomeButton").onClick.Invoke();
            yield return MenuDriver.TapTo("ConfirmButton", "Home");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNull(FindVisibleContent(_setupPanel));
            Assert.AreEqual(0, Saved().Stats.matches);

            // Chơi ngay từ trang chủ dùng lại sân cũ và chế độ vừa chọn.
            yield return MenuDriver.TapTo("PlayButton", null);
            Assert.IsNotNull(FindVisibleContent(_hud));
            Assert.AreEqual("0", HudText("ScoreText"));
            Assert.IsTrue(_target.IsAlive);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TrackingLost_StopsTheClock()
        {
            yield return StartMatch();
            yield return WaitForCountdown();
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(() => !_weapons.CanAim, k_TimeoutPhase, "Phải khóa bắn");
            yield return null;
            string time = HudText("TimeText");
            yield return new WaitForSeconds(2.2f);
            Assert.AreEqual(time, HudText("TimeText"));
            var problems = UiInspection.Problems(_hud).Where(p => !p.Contains("FireButton")).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LeftHandedLayout_MovesFireButton_AllStillTouchable()
        {
            yield return StartMatch();
            RectTransform fire = _hud.GetComponentsInChildren<RectTransform>().Single(t => t.name == "FireButton");
            Assert.Greater(fire.position.x, Screen.width / 2f);

            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            MenuDriver.Tap("LeftHandedToggle");
            yield return MenuDriver.TapTo("BackButton", "Pause");
            yield return MenuDriver.TapTo("ResumeButton", null);
            Assert.Less(fire.position.x, Screen.width / 2f);
            var problems = UiInspection.Problems(_hud);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
