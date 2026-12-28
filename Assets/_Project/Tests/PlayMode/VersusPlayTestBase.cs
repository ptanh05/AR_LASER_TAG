using System.Collections;
using System.Linq;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Chơi trận nhiều người bằng các nút của game; người còn lại là <see cref="TestPlayer"/> nối qua gói tin thật
    /// trong cùng máy tính.
    /// </summary>
    public abstract class VersusPlayTestBase : MatchPlayTestBase
    {
        protected const int k_KillLimit = 10;
        protected static readonly Vector3 k_InFront = new Vector3(0f, 1.5f, 3f);

        private protected RoomFlow _room;
        private protected VersusMatch _versus;
        private protected MultiplayerSettings _settings;
        private protected WeaponSettings _weaponSettings;
        private string _savedSettings;

        private protected RoomClient App => _room.Session.Client;

        [UnityTearDown]
        public IEnumerator CloseRooms()
        {
            foreach (TestPlayer player in Object.FindObjectsByType<TestPlayer>(FindObjectsSortMode.None))
            {
                player.Session.Leave();
                Object.Destroy(player.gameObject);
            }
            if (_room != null) _room.Session.Leave();
            if (_savedSettings != null) JsonUtility.FromJsonOverwrite(_savedSettings, _settings);
            RoomFlow.LoopbackForTests = false;
            // Chờ cổng mạng được trả lại cho bài sau.
            yield return new WaitForSecondsRealtime(0.7f);
        }

        /// <summary>Mở game tới trang chủ, với trận có nhịp nhanh để bài chạy ngắn.</summary>
        protected IEnumerator OpenGame()
        {
            FindGame();
            yield return MenuDriver.SkipSplash();
        }

        protected void FindGame()
        {
            RoomFlow.LoopbackForTests = true;
            FindArena();
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _room = FindInScene<RoomFlow>();
            _versus = FindInScene<VersusMatch>();
            _settings = _room.Session.Settings;
            // Đây là asset thật nên phải trả lại giá trị cũ sau mỗi bài.
            _savedSettings = JsonUtility.ToJson(_settings);
            // Cổng riêng để nhiều bản Unity chạy bài kiểm tra cùng lúc trên một máy không tranh nhau.
            JsonUtility.FromJsonOverwrite($"{{\"_gamePort\":{SlowNetwork.FreePort()},\"_discoveryPort\":{SlowNetwork.FreePort()}," +
                "\"_countdownSeconds\":1.5,\"_respawnSeconds\":0.6," +
                "\"_spawnProtectionSeconds\":0.1,\"_health\":30,\"_beaconSeconds\":0.3}", _settings);
            _weaponSettings = _room.Session.Weapons;
        }

        private protected TestPlayer MakePlayer(string name, Vector3 at, float yaw)
        {
            TestPlayer player = TestPlayer.Create(name, _settings, _weaponSettings);
            player.Pose = new Pose(at, Quaternion.Euler(0f, yaw, 0f));
            return player;
        }

        /// <summary>Tạo phòng trên màn hình tới khi vào phòng chờ.</summary>
        protected IEnumerator CreateRoom(RoomMode mode = RoomMode.FreeForAll, System.Action<CreateRoomScreen> choose = null)
        {
            yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
            AssertNoProblems(MenuDriver.Menu.Current);
            yield return MenuDriver.TapTo("CreateButton", "CreateRoom");
            AssertNoProblems(MenuDriver.Menu.Current);
            var create = (CreateRoomScreen)MenuDriver.Menu.Current;
            Finger.Tap(create.Modes.Buttons[(int)mode].transform);
            yield return null;
            choose?.Invoke(create);
            yield return null;
            AssertNoProblems(MenuDriver.Menu.Current);
            MenuDriver.Tap("CreateButton");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 5f, "Tạo phòng xong phải vào phòng chờ");
            yield return null;
        }

        private protected IEnumerator JoinApp(TestPlayer guest)
        {
            guest.Join(_settings.GamePort, Application.version);
            yield return WaitUntilOrFail(() => guest.IsIn, 5f, $"{guest.name} phải vào được phòng");
        }

        /// <summary>Từ phòng chờ đi đặt sân rồi quay lại phòng chờ.</summary>
        /// <param name="onRunning">Việc làm thêm khi phiên AR vừa chạy, trước khi quét marker.</param>
        protected IEnumerator CalibrateFromLobby(System.Action onRunning = null)
        {
            yield return MenuDriver.TapTo("CalibrateButton", "SafetyWarningPanel");
            yield return MenuDriver.AcceptWarning();
            var session = FindInScene<ARSessionManager>();
            yield return WaitUntilOrFail(() => session.Phase == ArSessionPhase.Running, k_TimeoutRunning, "Phiên AR phải chạy");
            onRunning?.Invoke();
            yield return CalibrateAtMarker();
            // Khách dùng nguyên sân của chủ phòng nên không phải xác nhận kích thước.
            if (_room.Session.IsHost) Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Assert.IsTrue(_view.Targets.All(t => !IsShown(t)), "[ARLT] Trong phòng thì không có mục tiêu tập bắn.");
            Click(_setupPanel, "Xong");
            yield return null;
            Assert.AreEqual("Lobby", MenuDriver.Screen);
            yield return WaitUntilOrFail(() => App.Me.Calibrated, 3f, "Phòng phải biết máy này đã căn chỉnh");
            yield return null;
        }

        private protected static IEnumerator MakeReady(TestPlayer guest)
        {
            guest.Client.SendCalibrated(true);
            guest.Client.SendReady(true);
            yield return WaitUntilOrFail(() => guest.Me.Ready, 3f, $"{guest.name} phải sẵn sàng");
        }

        /// <summary>Chủ phòng bấm bắt đầu và chờ hết đếm ngược.</summary>
        protected IEnumerator StartVersus()
        {
            yield return WaitUntilOrFail(() => App.State.CanStart, 3f, "Phải bắt đầu được");
            yield return null;
            MenuDriver.Tap("StartButton");
            yield return WaitUntilPlaying();
        }

        protected IEnumerator WaitUntilPlaying()
        {
            yield return WaitUntilOrFail(() => MenuDriver.Screen == null && _versus.Hud.IsShown, 3f, "Phải vào màn hình bắn");
            Assert.IsTrue(HudShows("VersusCountdownText"));
            Assert.IsFalse(_weapons.CanShoot, "[ARLT] Đang đếm ngược thì chưa được bắn.");
            yield return LookAt(ArenaToWorld(k_InFront));
            yield return WaitUntilOrFail(() => App.State.Phase == RoomPhase.Playing, 4f, "Đếm ngược phải kết thúc");
            yield return null;
            Assert.IsTrue(_weapons.CanShoot);
        }

        private protected RemotePlayer Other(int slot)
        {
            RemotePlayer player = _versus.PlayerAt(slot);
            return player != null && player.IsShown ? player : null;
        }

        /// <summary>Giữ nút bắn và ngắm vào một người cho tới khi điều kiện đúng.</summary>
        protected IEnumerator ShootPlayer(int slot, System.Func<bool> done, float timeout, string what)
        {
            Vector3 last = ArenaToWorld(k_InFront);
            yield return ShootAt(() =>
            {
                RemotePlayer player = Other(slot);
                if (player != null) last = player.Center;
                return last;
            }, done, timeout, what);
        }

        protected static void AssertNoProblems(Component root, params string[] ignored)
        {
            var problems = UiInspection.Problems(root).Where(p => !ignored.Any(p.Contains)).ToList();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
