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

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Một ván tính giờ từ đầu tới bảng kết quả, cùng tạm dừng, chơi lại và bỏ ván.</summary>
    [TestFixture]
    public class MatchFlowTests : ArenaPlayTestBase
    {
        private const int k_CenterTarget = 2;
        private const float k_CountdownTimeout = 6f;
        private const float k_MatchTimeout = 30f;

        private ShootingHud _hud;
        private PlayerWeapons _weapons;
        private PracticeTarget _target;

        private PlayerDataService Saved() => new PlayerDataService(new SaveStore(SaveFolder));

        private string HudText(string name) => _hud.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name).text;

        private bool CountdownShown() => IsShown(_hud.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "CountdownText"));

        private static bool ResultShows(string text) =>
            MenuDriver.Menu.Current.GetComponentsInChildren<TMP_Text>(false).Any(t => t.text == text);

        private static void PressBack() => FindInScene<AppBootstrap>().SendMessage("HandleBack");

        private IEnumerator StartMatch()
        {
            yield return CalibrateAndOpenSetup("timed_60");
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _target = _view.Targets[k_CenterTarget];
            Vector3 toOrigin = ArenaToWorld(Vector3.zero) - _target.BoardPosition;
            toOrigin.y = 0f;
            Vector3 eye = _target.BoardPosition + toOrigin.normalized * 2f;
            yield return SetCameraWorldPose(eye, Quaternion.LookRotation(_target.BoardPosition - eye));
            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Click(_setupPanel, "Bắt đầu tập bắn");
            yield return null;
        }

        private IEnumerator WaitForCountdown()
        {
            Assert.IsTrue(CountdownShown(), "[ARLT] Phải đếm ngược trước khi được bắn.");
            Assert.IsFalse(_weapons.CanShoot);
            yield return WaitUntilOrFail(() => _weapons.CanShoot, k_CountdownTimeout, "Đếm ngược phải kết thúc");
            yield return null;
            Assert.IsFalse(CountdownShown());
        }

        private IEnumerator KillTarget()
        {
            Finger.Press(_hud, "FireButton");
            yield return WaitUntilOrFail(() => !_target.IsAlive, k_CountdownTimeout, "Mục tiêu phải bị hạ");
            Finger.Release();
            yield return null;
        }

        // Chạy nhanh cho hết giờ; MatchController tự trả tốc độ về 1.
        private static IEnumerator RunOutTheClock()
        {
            Time.timeScale = 20f;
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Result", k_MatchTimeout, "Hết giờ phải hiện kết quả");
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        [Timeout(180000)]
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
            Assert.AreNotEqual("0", HudText("ScoreText"));
            var problems = new List<string>(UiInspection.Problems(_hud));
            yield return RunOutTheClock();
            yield return new WaitForSecondsRealtime(0.3f);
            problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
            Assert.IsNull(FindVisibleContent(_hud));

            int score = Saved().BestScore("timed_60");
            Assert.GreaterOrEqual(score, 200, "[ARLT] 100 máu cộng 100 điểm hạ mục tiêu.");
            Assert.AreEqual(1, Saved().Stats.matches);
            Assert.AreEqual(1, Saved().Stats.kills);
            Assert.AreEqual(60f, Saved().Stats.playSeconds, 0.01f);
            Assert.IsTrue(ResultShows(score.ToString("N0", TextCatalog.Numbers)));
            Assert.IsTrue(ResultShows("Kỷ lục đầu tiên của bạn!"));

            yield return MenuDriver.TapTo("LeaderboardButton", "Leaderboard");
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
            Assert.AreEqual(2, Saved().Stats.matches);
            Assert.AreEqual(1, Saved().Records("timed_60").Count, "[ARLT] Ván không điểm không vào bảng.");
            PressBack();
            Assert.AreEqual("Home", MenuDriver.Screen);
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
