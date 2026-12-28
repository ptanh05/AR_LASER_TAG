using System.Collections;
using System.Linq;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Đấu Tự Do từ trang chủ tới kết quả, chơi bằng nút bấm thật.</summary>
    [TestFixture]
    public class VersusMatchTests : VersusPlayTestBase
    {
        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Host_PlaysWholeMatch_ThenReturnsToLobby_ThenClosesRoom()
        {
            yield return OpenGame();
            yield return CreateRoom();
            var lobby = (LobbyScreen)MenuDriver.Menu.Current;
            AssertNoProblems(lobby);
            Assert.IsFalse(lobby.StartButton.interactable);
            StringAssert.Contains("căn chỉnh", lobby.Hint);

            TestPlayer guest = MakePlayer("Bình", k_InFront, 180f);
            yield return JoinApp(guest);
            yield return CalibrateFromLobby();
            Assert.IsFalse(lobby.StartButton.interactable, "[ARLT] Khách chưa sẵn sàng thì chưa bắt đầu được.");
            yield return MakeReady(guest);
            yield return WaitUntilOrFail(() => lobby.StartButton.interactable, 3f, "Mọi người sẵn sàng thì phải bắt đầu được");
            AssertNoProblems(lobby);
            yield return StartVersus();
            AssertNoProblems(_hud);

            yield return WaitUntilOrFail(() => Other(1) != null, 2f, "Phải thấy người chơi kia");
            Vector3 off = Other(1).Center - ArenaToWorld(k_InFront);
            off.y = 0f;
            Assert.Less(off.magnitude, _settings.BodyBehindPhoneMeters + 0.05f, "[ARLT] Người kia phải đứng đúng chỗ trong sân.");

            // Hạ người kia một lần.
            yield return ShootPlayer(1, () => App.Me.Kills >= 1, 10f, "Phải hạ được người kia");
            yield return null;
            Assert.AreEqual($"{App.Me.Kills}/{k_KillLimit}", HudText("VersusKillsText"));
            StringAssert.Contains("hạ Bình", HudText("Line0"));
            Assert.IsNull(Other(1), "[ARLT] Người bị hạ phải biến mất cho tới khi hồi sinh.");
            yield return WaitUntilOrFail(() => Other(1) != null, 3f, "Người kia phải hồi sinh");

            // Bị hạ lại một lần.
            yield return ShootHostFrom(guest);
            Assert.IsFalse(_weapons.CanShoot, "[ARLT] Bị hạ thì không bắn được.");
            Assert.AreEqual("Bình ĐÃ HẠ BẠN", _versus.Hud.BannerTitle);
            AssertScreenIsRed(Other(1).Center);
            AssertNoProblems(_hud, "FireButton");
            yield return WaitUntilOrFail(() => App.Me.IsAlive && _weapons.CanShoot, 3f, "Phải hồi sinh và bắn tiếp được");
            Assert.IsNull(_versus.Hud.BannerTitle);
            Assert.AreEqual("30", HudText("HealthText"));

            // Menu giữa trận không dừng trận.
            Finger.Tap(_hud, "PauseButton");
            yield return null;
            Assert.AreEqual("MatchMenu", MenuDriver.Screen);
            AssertNoProblems(MenuDriver.Menu.Current);
            Assert.AreEqual(RoomPhase.Playing, App.State.Phase);
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("BackButton", "MatchMenu");
            yield return MenuDriver.TapTo("ResumeButton", null);

            // Mất vị trí giữa trận: khóa bắn, có lại thì chơi tiếp.
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(() => !_weapons.CanAim, k_TimeoutPhase, "Phải khóa bắn");
            yield return WaitUntilOrFail(() => !guest.Client.IsTracking(0), 2f, "Người khác phải biết máy này mất vị trí");
            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitUntilOrFail(() => _weapons.CanShoot, k_TimeoutPhase, "Phải bắn lại được");

            yield return ShootPlayer(1, () => App.State.Phase == RoomPhase.Ended, 60f, "Phải đạt giới hạn điểm hạ");
            Assert.AreEqual("RoomResult", MenuDriver.Screen);
            var result = (RoomResultScreen)MenuDriver.Menu.Current;
            Assert.AreEqual("BẠN THẮNG", result.Headline);
            AssertNoProblems(result);
            Assert.AreEqual(k_KillLimit, App.Me.Kills);
            Assert.AreEqual(1, App.Me.Deaths);
            Assert.IsFalse(_versus.Hud.IsShown);
            AssertXpStripMatchesSave(xpBefore: 0);

            yield return MenuDriver.TapTo("LobbyButton", "RoomResult");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 3f, "Phải về phòng chờ");
            yield return WaitUntilOrFail(() => guest.Client.State.Phase == RoomPhase.Lobby, 3f, "Khách cũng phải về phòng chờ");
            Assert.IsTrue(App.Me.Calibrated, "[ARLT] Sân vừa đặt vẫn dùng được cho ván sau.");

            PressBack();
            yield return null;
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            AssertNoProblems(MenuDriver.Menu.Current);
            yield return MenuDriver.TapTo("ConfirmButton", "Home");
            yield return WaitUntilOrFail(() => guest.Ended.HasValue, 3f, "Khách phải được báo phòng đóng");
            Assert.AreEqual(SessionEnd.HostClosed, guest.Ended);
            Assert.IsTrue(_view.Targets.All(t => t.gameObject.activeSelf), "[ARLT] Rời phòng thì mục tiêu tập bắn phải trở lại.");
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Teams_PlayWholeMatch_SharedScore_NoFriendlyFire()
        {
            yield return OpenGame();
            PlayerStats before = Saved().Stats;
            yield return CreateRoom(RoomMode.Teams);
            var lobby = (LobbyScreen)MenuDriver.Menu.Current;
            TestPlayer enemy = MakePlayer("Bình", k_InFront, 180f);
            yield return JoinApp(enemy);
            // Đồng đội đứng chắn ngay giữa đường bắn.
            TestPlayer ally = MakePlayer("Chi", new Vector3(0f, 1.5f, 1.6f), 0f);
            yield return JoinApp(ally);
            Assert.AreEqual(1, App.State.Find(1).Team);
            Assert.AreEqual(0, App.State.Find(2).Team);
            yield return null;
            AssertNoProblems(lobby);
            yield return CalibrateFromLobby();
            yield return MakeReady(enemy);
            yield return MakeReady(ally);

            // Dồn hết sang một đội thì không bắt đầu được; bấm Đổi đội để chia lại.
            yield return SwitchTeam(1);
            AssertNoProblems(lobby);
            enemy.Client.SendTeam(0);
            yield return SwitchTeam(0);
            yield return WaitUntilOrFail(() => !lobby.StartButton.interactable, 3f, "Một đội trống thì chưa bắt đầu được");
            StringAssert.Contains("Đổi đội", lobby.Hint);
            AssertNoProblems(lobby);
            enemy.Client.SendTeam(1);
            yield return StartVersus();
            AssertNoProblems(_hud);
            StringAssert.StartsWith("Đội Xanh", HudText("VersusKillsCaption"));

            yield return WaitUntilOrFail(() => Other(1) != null && Other(2) != null, 2f, "Phải thấy cả hai người");
            yield return ShootPlayer(1, () => App.Me.Kills >= 1, 10f, "Phải bắn xuyên qua đồng đội để hạ được đối thủ");
            Assert.AreEqual(_settings.Health, App.State.Find(2).Health, "[ARLT] Đồng đội không được mất máu.");

            // Đồng đội ghi điểm thì điểm chung tăng.
            int kills = App.State.TeamScore(0);
            yield return WaitUntilOrFail(() => Other(1) != null, 3f, "Đối thủ phải hồi sinh");
            double next = 0;
            yield return WaitUntilOrFail(() =>
            {
                if (App.State.Find(2).Kills > 0) return true;
                if (NetSession.Now < next || !ally.Client.TryGetPose(1, NetSession.Now, out Pose seen)) return false;
                next = NetSession.Now + 0.3;
                var body = new PlayerBody(seen, _settings);
                ally.ShootAt(body.Foot + Vector3.up * body.Height * 0.6f);
                return false;
            }, 6f, "Đồng đội phải hạ được đối thủ");
            yield return null;
            yield return null;
            Assert.Greater(App.State.TeamScore(0), kills);
            Assert.AreEqual($"{App.State.TeamScore(0)}/{k_KillLimit}", HudText("VersusKillsText"));
            Assert.AreEqual($"0/{k_KillLimit}", HudText("VersusRankText"));

            yield return ShootPlayer(1, () => App.State.Phase == RoomPhase.Ended, 60f, "Đội phải đạt giới hạn điểm");
            Assert.AreEqual("RoomResult", MenuDriver.Screen);
            var result = (RoomResultScreen)MenuDriver.Menu.Current;
            Assert.AreEqual($"ĐỘI XANH THẮNG  {k_KillLimit} – 0", result.Headline);
            AssertNoProblems(result);
            Assert.AreEqual(0, enemy.Client.State.WinningTeam, "[ARLT] Mọi máy phải thấy cùng đội thắng.");
            PlayerStats after = Saved().Stats;
            Assert.AreEqual(before.versusMatches + 1, after.versusMatches);
            Assert.AreEqual(before.versusWins + 1, after.versusWins);
        }

        private IEnumerator SwitchTeam(int expected)
        {
            MenuDriver.Tap("TeamButton");
            yield return WaitUntilOrFail(() => App.Me.Team == expected, 3f, "Phải đổi được đội");
            yield return null;
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Guest_FindsRoom_PlaysInHostsArena_AndIsToldWhenHostLeaves()
        {
            yield return OpenGame();
            TestPlayer host = MakePlayer("Chủ", k_InFront, 180f);
            Assert.IsTrue(host.Host(_settings.GamePort, Application.version, new RoomRules(180, 0), new ArenaSize(3f, 4f)));

            yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
            var join = (JoinRoomScreen)MenuDriver.Menu.Current;
            yield return WaitUntilOrFail(() => IsShown(join.Rows[0]), 4f, "Phải tự thấy phòng đang mở");
            yield return null;
            AssertNoProblems(join);
            yield return MenuDriver.TypeThenPressBack("CodeInput", "127.0.0.1");
            join.CodeInput.text = "sai mã";
            yield return null;
            MenuDriver.Tap("JoinButton");
            Assert.IsTrue(join.GetComponentsInChildren<TMP_Text>().Any(t => t.text.StartsWith("Mã không đúng")));
            AssertNoProblems(join);

            Finger.Tap(join.Rows[0].Button.transform);
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 5f, "Chạm vào phòng thì phải vào phòng chờ");
            yield return null;
            var lobby = (LobbyScreen)MenuDriver.Menu.Current;
            AssertNoProblems(lobby);
            Assert.AreEqual(1, App.Slot);
            Assert.IsFalse(IsShown(lobby.StartButton), "[ARLT] Chỉ chủ phòng được bắt đầu.");
            Assert.IsFalse(lobby.ReadyButton.interactable, "[ARLT] Chưa căn chỉnh thì chưa sẵn sàng được.");

            // Đổi súng ngay trong phòng chờ.
            yield return MenuDriver.TapTo("PrimarySlot", "Loadout");
            AssertNoProblems(MenuDriver.Menu.Current);
            yield return MenuDriver.TapTo("BackButton", "Lobby");

            yield return CalibrateFromLobby();
            Assert.AreEqual(3f, _view.Flow.Size.Width);
            Assert.AreEqual(4f, _view.Flow.Size.Length);
            MenuDriver.Tap("ReadyButton");
            yield return WaitUntilOrFail(() => App.Me.Ready, 3f, "Phải sẵn sàng được");
            AssertNoProblems(lobby);

            host.Client.SendCalibrated(true);
            yield return WaitUntilOrFail(() => host.Client.State.CanStart, 3f, "Phải bắt đầu được");
            Assert.IsTrue(host.Session.Server.TryStartMatch());
            yield return WaitUntilPlaying();
            AssertNoProblems(_hud);

            yield return ShootPlayer(0, () => App.Me.Kills >= 1, 10f, "Khách phải hạ được chủ phòng");
            Assert.AreEqual(1, host.Client.State.Find(1).Kills, "[ARLT] Chủ phòng phải tính cùng một điểm.");

            host.Session.Leave();
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Dialog", 3f, "Phải báo chủ phòng đã rời");
            yield return null;
            Assert.IsTrue(ResultShows("Phòng đã đóng"));
            AssertNoProblems(MenuDriver.Menu.Current);
            yield return MenuDriver.TapTo("ConfirmButton", "Home");
            Assert.IsFalse(_versus.Hud.IsShown);
            Assert.IsFalse(_room.InRoom);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator CreateTappedTwice_OpensOneRoom()
        {
            yield return OpenGame();
            yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
            yield return MenuDriver.TapTo("CreateButton", "CreateRoom");
            MenuDriver.Tap("CreateButton");
            MenuDriver.Tap("CreateButton");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 5f, "Tạo phòng xong phải vào phòng chờ");
            Assert.AreEqual(1, App.State.Players.Count);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Guest_WrongAddress_CanCancel_AndIsToldNothingIsThere()
        {
            yield return OpenGame();
            yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
            var join = (JoinRoomScreen)MenuDriver.Menu.Current;
            join.CodeInput.text = "127.0.0.1";
            yield return null;
            LogAssert.ignoreFailingMessages = true;
            MenuDriver.Tap("JoinButton");
            Assert.IsTrue(join.IsBusy);
            yield return null;
            AssertBusyCoversEverything(join);
            MenuDriver.Tap("CancelButton");
            Assert.IsFalse(join.IsBusy);
            Assert.AreEqual("JoinRoom", MenuDriver.Screen);

            yield return null;
            MenuDriver.Tap("JoinButton");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Dialog", _settings.ConnectSeconds + 4f, "Không có phòng thì phải báo");
            yield return null;
            Assert.IsTrue(ResultShows("Không vào được phòng"));
            AssertNoProblems(MenuDriver.Menu.Current);
            yield return MenuDriver.TapTo("ConfirmButton", "JoinRoom");
            Assert.IsFalse(join.IsBusy);
            yield return MenuDriver.TapTo("BackButton", "Home");
            LogAssert.ignoreFailingMessages = false;
        }

        // ---- Trợ giúp

        private static void AssertBusyCoversEverything(JoinRoomScreen join)
        {
            Assert.IsNull(Finger.WhyUntouchable(join.CancelButton.transform));
            Assert.IsNotNull(Finger.WhyUntouchable(join.CreateButton.transform), "[ARLT] Đang kết nối thì không bấm được nút khác.");
        }

        private IEnumerator ShootHostFrom(TestPlayer guest)
        {
            int deaths = App.Me.Deaths;
            double next = 0;
            yield return WaitUntilOrFail(() =>
            {
                if (App.Me.Deaths > deaths) return true;
                if (NetSession.Now < next || !guest.Client.TryGetPose(0, NetSession.Now, out Pose seen)) return false;
                next = NetSession.Now + 0.3;
                var body = new PlayerBody(seen, _settings);
                guest.ShootAt(body.Foot + Vector3.up * body.Height * 0.6f);
                return false;
            }, 6f, "Khách phải hạ được chủ phòng");
            yield return null;
            yield return null;
        }
    }
}
