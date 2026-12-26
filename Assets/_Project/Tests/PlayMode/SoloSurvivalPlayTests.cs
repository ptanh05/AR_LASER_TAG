using System.Collections;
using System.Linq;
using System.Reflection;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Sinh Tồn một mình qua giao diện thật: bấm nút thật, kiểm tra trạng thái thật.
    /// Bao gồm các kịch bản từ bấm thẻ tới kết quả, tạm dừng, mất gốc sân, gục và chơi lại.
    /// </summary>
    [TestFixture]
    public class SoloSurvivalPlayTests : MatchPlayTestBase
    {
        private static readonly Vector3 k_Standing = new Vector3(0.5f, 1.4f, 0.5f);

        private VersusMatch _versus;
        private SoloSurvival _solo;
        private SurvivalSettings _survivalCfg;
        private string _savedSurvival;

        // Truy cập client của ván đang chơi.
        private RoomClient Client => _solo?.Session?.Client;

        [UnityTearDown]
        public IEnumerator RestoreSettings()
        {
            if (_savedSurvival != null)
            {
                JsonUtility.FromJsonOverwrite(_savedSurvival, _survivalCfg);
                _savedSurvival = null;
            }
            yield break;
        }

        // ---- Trợ giúp ----

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"[ARLT] Không tìm thấy trường {name}.");
            return (T)field.GetValue(target);
        }

        // Chỉ lưu bản gốc một lần; mỗi lần gọi chỉ ghi đè các trường có mặt trong json.
        private void TuneSurvival(string json)
        {
            _savedSurvival ??= JsonUtility.ToJson(_survivalCfg);
            JsonUtility.FromJsonOverwrite(json, _survivalCfg);
        }

        /// <summary>Bắt đầu ván Sinh Tồn một mình qua các nút thật; chờ hết đếm ngược nếu waitCountdown=true.</summary>
        private IEnumerator StartSolo(bool waitCountdown = true)
        {
            FindArena();
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _versus = FindInScene<VersusMatch>();
            AppBootstrap bootstrap = FindInScene<AppBootstrap>();
            _solo = GetField<SoloSurvival>(bootstrap, "_survival");
            _survivalCfg = GetField<SurvivalSettings>(bootstrap, "_soloSurvival");

            // Mặc định: đợt đầu 1 robot, spawn nhanh, robot chưa bắn được.
            TuneSurvival("{\"_firstWaveCount\":1,\"_countPerWave\":0,\"_countPerExtraPlayer\":0," +
                "\"_breakSeconds\":0.5,\"_spawnSeconds\":0.3,\"_firstShotSeconds\":100}");

            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            yield return AcceptWarningAndWaitForRunning(FindInScene<ARSessionManager>(), "survival_solo", autoPlace: true);
            yield return SetCameraWorldPose(k_Standing, Quaternion.Euler(0f, 90f, 0f));
            _tracking.SetStatus(TrackingStatus.Good);

            // Game tự đặt sân và bắt đầu ván; chờ VersusHud hiện.
            yield return WaitUntilOrFail(() => _versus.Hud.IsShown, k_TimeoutPhase,
                "VersusHud phải hiện khi vào ván Sinh Tồn");
            yield return null;

            if (waitCountdown) yield return WaitForSurvivalCountdown();
        }

        /// <summary>Chờ đếm ngược của VersusHud kết thúc (không dùng ShootingHud.CountdownText).</summary>
        private IEnumerator WaitForSurvivalCountdown()
        {
            Assert.IsTrue(HudShows("VersusCountdownText"), "[ARLT] Phải đếm ngược trước khi được bắn.");
            Assert.IsFalse(_weapons.CanShoot, "[ARLT] Đang đếm ngược thì chưa được bắn.");
            yield return WaitUntilOrFail(() => _weapons.CanShoot, k_CountdownTimeout + 5f,
                "Đếm ngược Sinh Tồn phải kết thúc");
            yield return null;
            Assert.AreEqual(RoomPhase.Playing, Client.State.Phase, "[ARLT] Phải vào pha Playing.");
        }

        /// <summary>Chờ hết đếm ngược chờ 3 giây sau khi chơi tiếp.</summary>
        private IEnumerator WaitForHoldCountdown()
        {
            yield return WaitUntilOrFail(() => _solo.IsHeld, 2f, "Phải bắt đầu đếm ngược chờ");
            yield return WaitUntilOrFail(() => !_solo.IsHeld, _solo.Session.Settings.CountdownSeconds + 3f,
                "Đếm ngược chờ phải kết thúc");
            yield return null;
            Assert.AreEqual(1f, Time.timeScale, "[ARLT] Sau đếm ngược chờ timeScale phải về 1.");
        }

        /// <summary>Giữ bắn và nhắm vào robot đầu tiên có hình trong ván.</summary>
        private IEnumerator ShootRobots(System.Func<bool> done, float timeout, string what)
        {
            Vector3 aim = ArenaToWorld(new Vector3(0f, 1.5f, 1f));
            yield return ShootAt(() =>
            {
                RoomEnemy enemy = Client?.Enemies.Count > 0 ? Client.Enemies[0] : null;
                SurvivalEnemy body = enemy != null ? _versus.Survival.BodyOf(enemy.Id) : null;
                if (body != null) aim = body.transform.position;
                return aim;
            }, done, timeout, what);
        }

        // ========= a) Vào ván =========

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator Entry_AutoPlaces_VersusHudShown_NoPracticeTargets_TwoGuns()
        {
            yield return StartSolo();

            // Vào thẳng màn bắn, không qua màn nào khác.
            Assert.IsNull(MenuDriver.Screen, "[ARLT] Sinh Tồn một mình không được có màn hình menu khi đang bắn.");

            // Không mở mạng.
            NetworkManager nm = Object.FindFirstObjectByType<NetworkManager>(FindObjectsInactive.Include);
            if (nm != null) Assert.IsFalse(nm.IsListening, "[ARLT] Sinh Tồn một mình không mở mạng.");
            Assert.IsFalse(FindInScene<RoomFlow>().InRoom, "[ARLT] Không phải trong phòng.");

            // VersusHud hiện.
            Assert.IsTrue(_versus.Hud.IsShown, "[ARLT] VersusHud phải hiện.");

            // Mục tiêu tập bắn đã được cất.
            foreach (PracticeTarget target in _view.Targets)
                Assert.IsFalse(target.gameObject.activeInHierarchy, "[ARLT] Mục tiêu tập bắn phải ẩn trong ván Sinh Tồn.");

            // Băng đạn là hai khẩu đã chọn.
            Assert.AreEqual(2, _weapons.Inventory.Count, "[ARLT] Phải mang đúng hai khẩu súng.");
        }

        // ========= b) Robot xuất hiện và bị hạ =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator AfterCountdown_RobotsAppear_KillIncreases()
        {
            yield return StartSolo();
            yield return LookAt(ArenaToWorld(new Vector3(0f, 1.5f, 1f)));

            // Chờ robot xuất hiện.
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện sau đếm ngược");
            int killsBefore = Client.Me?.Kills ?? 0;

            // Bắn hạ robot.
            yield return ShootRobots(() => (Client.Me?.Kills ?? 0) > killsBefore, 20f, "Phải bắn hạ được robot");
            yield return null;
            Assert.Greater(Client.Me?.Kills ?? 0, killsBefore, "[ARLT] Số hạ phải tăng khi bắn trúng robot.");
        }

        // ========= c) Tạm dừng: đông đặc, chơi tiếp đếm 3 giây =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pause_FreezesAll_ResumeHolds_ThenPlays()
        {
            yield return StartSolo();
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");

            // Ghi lại trạng thái trước khi tạm dừng.
            int killsBefore = Client.Me?.Kills ?? 0;
            int ammo = _weapons.Inventory.Current.Ammo;

            // Tạm dừng.
            Finger.Tap(_hud, "PauseButton");
            Assert.AreEqual("Pause", MenuDriver.Screen, "[ARLT] Phải vào màn hình tạm dừng.");
            Assert.AreEqual(0f, Time.timeScale, "[ARLT] Tạm dừng phải đặt timeScale về 0.");

            // Kiểm tra đông đặc qua nhiều khung hình thực.
            string wave = HudText("VersusTimeText");
            int killsFrozen = Client.Me?.Kills ?? 0;
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(wave, HudText("VersusTimeText"), "[ARLT] Đồng hồ ván phải đứng yên khi tạm dừng.");
            Assert.AreEqual(killsFrozen, Client.Me?.Kills ?? 0, "[ARLT] Số hạ không được thay đổi khi tạm dừng.");
            var pauseProblems = UiInspection.Problems(MenuDriver.Menu.Current);
            Assert.IsEmpty(pauseProblems, string.Join("\n", pauseProblems));

            // Chơi tiếp.
            yield return MenuDriver.TapTo("ResumeButton", null);
            Assert.AreEqual(0f, Time.timeScale, "[ARLT] Phải đếm ngược 3 giây trước khi chơi tiếp (timeScale=0).");
            Assert.IsTrue(_solo.IsHeld, "[ARLT] Phải đang trong trạng thái đếm ngược chờ.");

            // Trong lúc đếm ngược: không bắn được.
            Assert.IsFalse(_weapons.CanShoot, "[ARLT] Không được bắn trong lúc đếm ngược chờ.");

            // Tạm dừng ngay trong lúc đang đếm ngược chờ.
            PressBack();
            Assert.AreEqual("Pause", MenuDriver.Screen, "[ARLT] Có thể tạm dừng trong lúc đang đếm ngược chờ.");
            yield return MenuDriver.TapTo("ResumeButton", null);

            // Chờ đếm ngược chờ kết thúc.
            yield return WaitForHoldCountdown();
            Assert.IsTrue(_weapons.CanShoot, "[ARLT] Sau đếm ngược chờ phải được bắn.");

            // Băng đạn phải giữ nguyên.
            Assert.AreEqual(ammo, _weapons.Inventory.Current.Ammo, "[ARLT] Băng đạn phải giữ nguyên qua tạm dừng.");
        }

        // ========= d) Tạm dừng → Chỉnh sân → Chơi tiếp =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pause_AdjustArena_Resume_PreservesState()
        {
            yield return StartSolo();
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");
            yield return LookAt(ArenaToWorld(new Vector3(0f, 1.5f, 1f)));
            yield return ShootRobots(() => (Client.Me?.Kills ?? 0) >= 1, 20f, "Phải hạ ít nhất một robot");

            int waves = Client.State.WavesCleared;
            int kills = Client.Me?.Kills ?? 0;
            float health = Client.Me?.Health ?? 0f;

            // Tạm dừng → Chỉnh sân.
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("ArenaButton", null);
            Assert.IsNotNull(FindVisibleContent(_setupPanel), "[ARLT] Phải thấy bảng đặt sân.");

            // Xác nhận sân → biên được kích hoạt (Step chuyển sang Confirmed).
            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Assert.AreEqual(ArenaSetupStep.Confirmed, _view.Flow.Step, "[ARLT] Phải xác nhận sân trước khi chơi tiếp.");

            // Chơi tiếp từ bảng đặt sân.
            Click(_setupPanel, "Bắt đầu tập bắn");
            yield return null;

            // Chờ hết đếm ngược chờ.
            yield return WaitForHoldCountdown();
            Assert.IsNull(MenuDriver.Screen, "[ARLT] Phải trở về màn hình bắn sau khi chơi tiếp.");

            // Trạng thái ván phải nguyên vẹn.
            Assert.AreEqual(waves, Client.State.WavesCleared, "[ARLT] Số đợt phải giữ nguyên.");
            Assert.AreEqual(kills, Client.Me?.Kills ?? 0, "[ARLT] Số hạ phải giữ nguyên.");
            Assert.AreEqual(health, Client.Me?.Health ?? 0f, 1f, "[ARLT] Máu phải giữ nguyên qua khi chỉnh sân.");
        }

        // ========= e) Mất gốc sân giữa ván → tự đặt lại =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LostOrigin_AutoReplaces_ContinuesMatch()
        {
            yield return StartSolo();
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");

            int waves = Client.State.WavesCleared;
            int kills = Client.Me?.Kills ?? 0;
            string waveText = HudText("VersusTimeText");

            // Di chuyển camera và mất gốc sân.
            Vector3 moved = k_Standing + new Vector3(1f, 0f, 1f);
            yield return SetCameraWorldPose(moved, Quaternion.identity);
            _calibration.ForgetFloorOrigin();
            Assert.AreEqual(CalibrationPhase.NotStarted, _calibration.Calibration.Phase,
                "[ARLT] Gốc sân phải bị mất.");

            // Game tự đặt lại sân; đồng hồ phải đứng yên trong lúc đặt sân.
            yield return WaitUntilOrFail(() => _versus.Hud.IsShown, k_TimeoutPhase,
                "VersusHud phải hiện lại sau khi đặt lại sân");
            Assert.AreEqual(waveText, HudText("VersusTimeText"),
                "[ARLT] Đồng hồ ván phải đứng yên trong lúc đặt lại sân.");

            // Chờ đếm ngược chờ kết thúc → ván tiếp tục.
            yield return WaitForHoldCountdown();

            // Trạng thái ván phải nguyên vẹn.
            Assert.AreEqual(waves, Client.State.WavesCleared, "[ARLT] Số đợt phải giữ nguyên sau khi đặt lại sân.");
            Assert.AreEqual(kills, Client.Me?.Kills ?? 0, "[ARLT] Số hạ phải giữ nguyên sau khi đặt lại sân.");
        }

        // ========= Mẹo bắn cầu =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator HitByTwoOrbs_ShowsTheHintOnce()
        {
            yield return StartSolo(waitCountdown: false);
            // Phải chỉnh trước khi robot đầu tiên ra sân: nhịp bắn được tính lúc nó xuất hiện.
            TuneSurvival("{\"_firstShotSeconds\":0.1,\"_orbDamage\":1,\"_orbMetersPerSecond\":3,\"_firstWaveCount\":3}");
            yield return WaitForSurvivalCountdown();
            var feed = GetField<TMPro.TMP_Text[]>(_versus.Hud, "_feed");
            int Hints() => feed.Count(line => line.gameObject.activeSelf && line.text.Contains("Bắn vỡ cầu năng lượng"));
            int hits = 0;
            Client.OrbEnded += orb => { if (orb.End == OrbEnd.HitPlayer) hits++; };

            JsonUtility.FromJsonOverwrite("{\"_feedSeconds\":600}", _versus.Hud);
            yield return WaitUntilOrFail(() => hits >= 1, 40f, "Phải trúng cầu thứ nhất");
            Assert.AreEqual(0, Hints(), "[ARLT] Mới trúng một cầu thì chưa nhắc.");
            yield return WaitUntilOrFail(() => hits >= 2, 40f, "Phải trúng cầu thứ hai");
            yield return null;
            Assert.AreEqual(1, Hints(), "[ARLT] Trúng hai cầu liên tiếp thì phải nhắc.");
            yield return WaitUntilOrFail(() => hits >= 5, 60f, "Phải trúng thêm cầu");
            yield return null;
            Assert.AreEqual(1, Hints(), "[ARLT] Mỗi ván chỉ nhắc một lần.");
        }

        // ========= f) Gục → kết quả → chơi lại =========

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator PlayerDies_ShowsResult_SavesRecord_PlayAgainRestarts()
        {
            yield return StartSolo();

            // Qua đợt 1 để có kỷ lục > 0.
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");
            yield return ShootRobots(() => Client.State.WavesCleared >= 1, 30f, "Phải vượt qua đợt 1");

            // Sang đợt 2: điều chỉnh để robot bắn nhanh với sát thương cao.
            TuneSurvival("{\"_firstShotSeconds\":0.1,\"_orbDamage\":100,\"_firstWaveCount\":5}");

            // Chờ gục.
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Result", 60f,
                "Phải thấy màn hình kết quả sau khi gục");
            yield return null;

            // Kiểm tra màn hình kết quả.
            Assert.IsTrue(ResultShows("BẠN ĐÃ GỤC"), "[ARLT] Tiêu đề kết quả phải đúng.");
            Assert.IsTrue(ResultShows("ĐỢT ĐÃ QUA"), "[ARLT] Nhãn kết quả Sinh Tồn phải hiện.");
            Assert.IsFalse(_versus.Hud.IsShown, "[ARLT] VersusHud phải ẩn khi kết quả.");
            var resultProblems = UiInspection.Problems(MenuDriver.Menu.Current);
            Assert.IsEmpty(resultProblems, string.Join("\n", resultProblems));

            // Nút bảng xếp hạng phải ẩn.
            var result = (ResultScreen)MenuDriver.Menu.Current;
            Assert.IsFalse(result.LeaderboardButton.gameObject.activeSelf, "[ARLT] Nút bảng xếp hạng phải ẩn.");

            // Kỷ lục được lưu (đã vượt qua đợt 1).
            PlayerDataService saved = Saved();
            Assert.GreaterOrEqual(saved.SoloSurvivalBestWave, 1, "[ARLT] Phải lưu kỷ lục ít nhất đợt 1.");
            Assert.GreaterOrEqual(saved.Stats.matches, 1, "[ARLT] Phải đếm số ván Sinh Tồn.");
            AssertXpStripMatchesSave(xpBefore: 0);

            // Không gửi lên bảng xếp hạng trực tuyến.
            Assert.IsTrue(Server.Calls.All(c => !c.Path.Contains("score")),
                "[ARLT] Sinh Tồn một mình không gửi điểm lên bảng xếp hạng trực tuyến.");

            // Chơi lại ngay từ màn hình kết quả: ván mới từ đợt 1, máu đầy.
            yield return MenuDriver.TapTo("AgainButton", null);
            yield return WaitUntilOrFail(() => _versus.Hud.IsShown, k_TimeoutPhase, "VersusHud phải hiện khi chơi lại");
            yield return WaitForSurvivalCountdown();
            Assert.AreEqual(0, Client.State.WavesCleared, "[ARLT] Chơi lại phải bắt đầu từ đợt 1.");
            Assert.AreEqual(_solo.Session.Settings.Health, Client.Me?.Health ?? 0f, 1f,
                "[ARLT] Chơi lại phải có máu đầy.");

            // Kỷ lục hiện ở ModeSelect (điều hướng qua Pause → Home → ModeSelect).
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("HomeButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Home");
            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            var modeTexts = MenuDriver.Menu.Current.GetComponentsInChildren<TMPro.TMP_Text>(false)
                .Select(t => t.text).ToList();
            Assert.IsTrue(modeTexts.Any(t => t.StartsWith("Kỷ lục: đợt")),
                "[ARLT] Kỷ lục đợt phải hiện ở ModeSelect sau khi chơi. Các dòng: " + string.Join("|", modeTexts));
        }

        // ========= g) Về trang chủ → ván tính giờ =========

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator HomeButton_NoRecord_TimedMatchWorksAfter()
        {
            yield return StartSolo();
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");
            yield return LookAt(ArenaToWorld(new Vector3(0f, 1.5f, 1f)));
            yield return ShootRobots(() => (Client.Me?.Kills ?? 0) >= 1, 20f, "Phải hạ ít nhất một robot");

            int matchesBefore = Saved().Stats.matches;

            // Tạm dừng → về trang chủ (hỏi xác nhận).
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("HomeButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Home");

            // Không ghi kết quả, timeScale về 1.
            Assert.AreEqual(1f, Time.timeScale, "[ARLT] Về trang chủ phải trả timeScale về 1.");
            Assert.AreEqual(matchesBefore, Saved().Stats.matches,
                "[ARLT] Bỏ ván không ghi vào thống kê.");

            // Bắt đầu ván tính giờ từ trang chủ. AR đã chạy nên không cần cảnh báo lại.
            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return MenuDriver.TapTo("Mode_timed_60", "Loadout");
            // AR đã chạy: LoadoutScreen.StartButton → OnPlayRequested → EnterArena (không qua SafetyWarning).
            yield return null;
            Finger.Tap(MenuDriver.Menu.Current, "StartButton");
            yield return null;

            // Chờ vào ván tính giờ.
            yield return WaitUntilOrFail(
                () => MenuDriver.Screen == null && FindVisibleContent(_hud) != null,
                k_TimeoutPhase + 15f, "Phải vào ván tính giờ");
            yield return null;

            // VersusHud phải ẩn; mục tiêu tập bắn phải có lại.
            Assert.IsFalse(_versus.Hud.IsShown, "[ARLT] VersusHud phải ẩn trong ván tính giờ.");
            Assert.IsTrue(_view.Targets.Any(t => t.gameObject.activeInHierarchy),
                "[ARLT] Mục tiêu tập bắn phải xuất hiện trong ván tính giờ.");
        }

        // ========= h) Mất theo dõi AR → đồng hồ dừng =========

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator TrackingLost_StopsClockAndRobots()
        {
            yield return StartSolo();
            yield return WaitUntilOrFail(() => Client.Enemies.Count > 0, 5f, "Robot phải xuất hiện");

            // Mất theo dõi.
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(() => !_weapons.CanAim, k_TimeoutPhase, "Phải khóa bắn khi mất tracking");
            yield return null;

            // Đồng hồ và robot dừng: qua nhiều khung hình thực.
            string wave = HudText("VersusTimeText");
            int enemies = Client.Enemies.Count;
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(wave, HudText("VersusTimeText"), "[ARLT] Đồng hồ ván phải dừng khi mất tracking.");

            // Tracking lại → chạy tiếp.
            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitUntilOrFail(() => _weapons.CanAim, k_TimeoutPhase, "Phải mở khóa bắn khi có tracking lại");
            Assert.IsTrue(_weapons.CanShoot, "[ARLT] Phải bắn được sau khi tracking trở lại.");
        }

        // ========= i) OnApplicationPause → menu tạm dừng =========

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ApplicationPause_ShowsPauseMenu()
        {
            yield return StartSolo();
            FindInScene<AppBootstrap>().SendMessage("OnApplicationPause", true);
            FindInScene<AppBootstrap>().SendMessage("OnApplicationPause", false);
            Assert.AreEqual("Pause", MenuDriver.Screen, "[ARLT] Điện thoại vào nền phải mở tạm dừng.");
            Assert.AreEqual(0f, Time.timeScale, "[ARLT] Tạm dừng phải đặt timeScale về 0.");
        }

        // ---- Trợ giúp dùng chung ----

        private new PlayerDataService Saved() => new PlayerDataService(new SaveStore(SaveFolder));
    }
}
