using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Bấm lung tung, đi lung tung, mất mạng, mất định vị, có người ra vào phòng… rồi xem game còn chơi được không.
    /// Chỉ chạy khi được gọi đích danh vì mất nhiều phút; hạt giống và thời gian lấy từ biến môi trường (xem TEST_PLAN.md).
    /// </summary>
    [TestFixtureSource(nameof(Seeds))]
    [Explicit("Mất nhiều phút.")]
    public sealed class MonkeyTests : VersusPlayTestBase
    {
        private const int k_TrailLength = 25;
        private const float k_StuckSeconds = 10f;
        private const float k_HomeSeconds = 30f;
        private const float k_PlaySeconds = 40f;
        private const float k_FadeSeconds = 0.3f;
        private const float k_FastForward = 20f;
        private const double k_MoveDice = 0.2;
        private const float k_OutOfRoomSeconds = 3f;
        private const double k_LeaveChance = 0.1;

        private static readonly string[] s_words =
        {
            "", " ", "a", "Nguyễn Thị Ánh Tuyết", "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW", "127.0.0.1", "999.999.999.999", "192.168.1.",
            "<b>đậm</b>", "{0}", "\"\\'", "👾🎮", "مرحبا", "日本", "\n\t", "0000", "-1",
        };

        // Nút dẫn vào trận được bấm nhiều hơn, nếu không khỉ chỉ quanh quẩn ở menu.
        private static readonly Dictionary<string, int> s_weights = new Dictionary<string, int>
        {
            ["PlayButton"] = 6, ["StartButton"] = 6, ["AcceptButton"] = 8, ["AgainButton"] = 4, ["ResumeButton"] = 4,
            ["CalibrateButton"] = 5, ["FloorButton"] = 4, ["ContinueButton"] = 5, ["ConfirmButton"] = 3, ["VersusButton"] = 3,
            ["CreateButton"] = 3, ["ReadyButton"] = 4, ["Room0"] = 6, ["PracticeButton"] = 3, ["Mode_survival_solo"] = 4,
        };

        private static readonly string[] s_exits = { "HomeButton", "BackButton", "LeaveButton", "PauseButton" };

        private readonly int _seed;
        private readonly List<string> _trail = new List<string>();
        private readonly HashSet<string> _seenErrors = new HashSet<string>();
        private readonly List<string> _reports = new List<string>();
        private readonly SortedDictionary<string, int> _screens = new SortedDictionary<string, int>();
        private readonly HashSet<string> _pressed = new HashSet<string>();
        private Random _random;
        private AppBootstrap _app;
        private SoloSurvival _survival;
        private TestPlayer _guest;
        private TestPlayer _host;
        private SlowNetwork _wifi;
        private List<Selectable> _touchable = new List<Selectable>();
        private float _lastTouchable;
        private string _lastScreen;
        private int _steps;
        private int _drops;
        private bool _wasDropped;

        public MonkeyTests(int seed) => _seed = seed;

        // Cứ ba con khỉ thì có một con là người mới cài game.
        private bool IsNewcomer => _seed % 3 == 0 && TestContext.CurrentContext.Test.MethodName == nameof(RandomPlay_NeverBreaksTheGame);

        protected override bool SkipWelcome => !IsNewcomer;

        private static IEnumerable<int> Seeds()
        {
            string[] range = (Environment.GetEnvironmentVariable("ARLT_MONKEY_SEEDS") ?? "1").Split('-');
            int first = int.Parse(range[0]);
            return Enumerable.Range(first, int.Parse(range[range.Length - 1]) - first + 1);
        }

        private static float Seconds() =>
            float.Parse(Environment.GetEnvironmentVariable("ARLT_MONKEY_SECONDS") ?? "60");

        private string AppScreen => Private(_app, "_screen").ToString();

        private static object Private(object target, string field) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RandomPlay_NeverBreaksTheGame()
        {
            FindGame();
            StartListening();
            int objectsBefore = CountObjects();
            // Nửa số khỉ chơi trên máy yếu.
            yield return PlayRandomly(isSlowPhone: _seed % 2 == 0, () => false);
            yield return Finish();
            Report(objectsBefore);
        }

        /// <summary>
        /// Vào hẳn một trận nhiều người rồi mới bấm lung tung, vì khỉ tự bấm từ menu gần như không bao giờ vào được trận.
        /// Sáu hạt liền nhau đi hết ba chế độ, lần lượt là chủ phòng và là khách.
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator RandomPlay_InRoomMatch_NeverBreaksTheGame()
        {
            yield return OpenGame();
            StartListening();
            int objectsBefore = CountObjects();
            var mode = (RoomMode)(_seed % Enum.GetValues(typeof(RoomMode)).Length);
            bool isHost = _seed / 3 % 2 == 0;
            yield return isHost ? StartAsHost(mode) : StartAsGuest(mode);
            Note($"Vào trận {mode}, {(isHost ? "chủ phòng" : "khách")}");

            float outSince = float.MaxValue;
            yield return PlayRandomly(isSlowPhone: _seed / 6 % 2 == 0, () =>
            {
                if (_room.InRoom) outSince = float.MaxValue;
                else if (outSince == float.MaxValue) outSince = Time.realtimeSinceStartup;
                return Time.realtimeSinceStartup - outSince > k_OutOfRoomSeconds;
            });
            yield return Finish();
            Report(objectsBefore);
        }

        private IEnumerator StartAsHost(RoomMode mode)
        {
            yield return CreateRoom(mode);
            _wifi = SlowNetwork.Create(_settings.GamePort);
            _guest = MakePlayer("Khách", k_InFront, 180f);
            _guest.Join(_wifi.Port, Application.version);
            yield return WaitUntilOrFail(() => _guest.IsIn, 5f, "Khách phải vào được phòng");
            yield return CalibrateFromLobby();
            yield return MakeReady(_guest);
            yield return StartVersus();
        }

        private IEnumerator StartAsGuest(RoomMode mode)
        {
            _host = MakePlayer("Chủ khác", k_InFront, 180f);
            int hostPort = SlowNetwork.FreePort();
            Assert.IsTrue(_host.Host(hostPort, Application.version, new RoomRules(60, k_KillLimit, mode, 1)));
            // Máy này vào bằng mã, qua Wi-Fi giả lập; danh sách phòng thì chỉ thẳng tới cổng của chủ phòng.
            _wifi = SlowNetwork.Create(hostPort);
            JsonUtility.FromJsonOverwrite($"{{\"_gamePort\":{_wifi.Port}}}", _settings);
            yield return MenuDriver.TapTo("VersusButton", "JoinRoom");
            ((JoinRoomScreen)MenuDriver.Menu.Current).CodeInput.text = "127.0.0.1";
            yield return null;
            MenuDriver.Tap("JoinButton");
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Lobby", 5f, "Phải vào phòng chờ");
            yield return null;
            yield return CalibrateFromLobby();
            MenuDriver.Tap("ReadyButton");
            _host.Client.SendCalibrated(true);
            yield return WaitUntilOrFail(() => _host.Client.State.CanStart, 3f, "Phải bắt đầu được");
            Assert.IsTrue(_host.Session.Server.TryStartMatch());
            yield return WaitUntilPlaying();
        }

        private void StartListening()
        {
            _random = new Random(_seed);
            _app = FindInScene<AppBootstrap>();
            _boss = FindInScene<BossEncounter>();
            _survival = (SoloSurvival)Private(_app, "_survival");
            // Tự gom lỗi để báo kèm những việc vừa làm, thay vì dừng ngay ở dòng lỗi.
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;
        }

        private IEnumerator PlayRandomly(bool isSlowPhone, Func<bool> isOver)
        {
            _lastTouchable = Time.realtimeSinceStartup;
            float end = Time.realtimeSinceStartup + Seconds();
            while (Time.realtimeSinceStartup < end && !isOver())
            {
                _steps++;
                Application.targetFrameRate = isSlowPhone ? 25 : 1000;
                yield return Act();
                yield return Frames(_random.Next(1, 12));
                Check();
                if (_steps % 20 == 0) yield return CheckTexts();
            }
        }

        private void Report(int objectsBefore)
        {
            Debug.Log($"[ARLT] Khỉ {_seed}: {_steps} bước, {_pressed.Count} nút khác nhau, {_drops} lần phải nối lại mạng, vật thể {objectsBefore} → {CountObjects()}, " +
                $"màn hình: {string.Join(", ", _screens.Select(s => $"{s.Key} {s.Value}"))}");
            Debug.Log($"[ARLT] Nút khỉ {_seed} đã bấm: {string.Join(" ", _pressed.OrderBy(p => p))}");
            if (_reports.Count > 0) Assert.Fail(string.Join("\n\n", _reports));
        }

        [UnityTearDown]
        public IEnumerator StopListening()
        {
            Application.logMessageReceived -= OnLog;
            if (_wifi != null) Object.Destroy(_wifi.gameObject);
            Time.timeScale = 1f;
            Application.targetFrameRate = -1;
            yield break;
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            // Khỉ mở cả phòng của máy khác lẫn phòng của máy này trên cùng một máy tính nên có lúc tranh cổng.
            if (message.Contains("address is already in use") || message.Contains("Server failed to bind")
                || message.Contains("due to network transport start failure")) return;
            // Lỗi của XR Simulation khi mỏ neo bị gỡ ngay sau khi tạo; bản phát hành không có đoạn kiểm tra này.
            if (message.Contains("is being removed but is not in the list of trackables")) return;
            string where = string.Join("\n", stack.Split('\n').Where(l => l.Contains("ARLaserTag") || l.Contains("Unity.Netcode")).Take(6));
            if (_seenErrors.Add(message + where)) _reports.Add(Describe($"{type}: {message}\n{where}"));
        }

        // ---- Việc ngẫu nhiên

        private IEnumerator Act()
        {
            double dice = _random.NextDouble();
            if (AppScreen == "Calibration" && _random.Next(2) == 0) dice = k_MoveDice;
            bool shooting = AppScreen == "Shooting" && MenuDriver.Screen == null;
            if (_wifi != null && _random.Next(12) == 0) ChangeWifi();
            else if (dice < 0.05) Back();
            else if (dice < 0.08) yield return LeaveAppAndReturn();
            else if (dice < 0.11) ChangeTracking();
            else if (dice < 0.14) ChangeInternet();
            else if (dice < 0.24) MoveCamera();
            else if (dice < 0.34) ChangeOtherPlayers();
            else if (dice < 0.42 && shooting) yield return FastForward();
            else if (dice < 0.75 && shooting) yield return Shoot();
            else yield return TouchSomething();
        }

        private void Note(string what)
        {
            _trail.Add($"{_steps} [{AppScreen}/{MenuDriver.Screen ?? "-"}] {what}");
            if (_trail.Count > k_TrailLength) _trail.RemoveAt(0);
        }

        private void Back()
        {
            Note("Back");
            MenuDriver.PressBack();
        }

        private IEnumerator LeaveAppAndReturn()
        {
            Note("Rời ứng dụng rồi quay lại");
            Broadcast("OnApplicationFocus", false);
            Broadcast("OnApplicationPause", true);
            if (_random.Next(2) == 0) yield return Frames(_random.Next(1, 30));
            Broadcast("OnApplicationPause", false);
            Broadcast("OnApplicationFocus", true);
        }

        private static void Broadcast(string message, bool value)
        {
            foreach (MonoBehaviour script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (script == null || !script.GetType().Namespace?.StartsWith("ARLaserTag.") == true) continue;
                MethodInfo method = script.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic);
                if (method != null && method.DeclaringType == script.GetType()) method.Invoke(script, new object[] { value });
            }
        }

        private void ChangeTracking()
        {
            TrackingStatus status = _random.Next(4) == 0
                ? TrackingStatus.Lost(Pick((TrackingIssue[])Enum.GetValues(typeof(TrackingIssue))))
                : TrackingStatus.Good;
            Note($"Định vị: {status.Quality} {status.Issue}");
            _tracking.SetStatus(status);
        }

        private void ChangeInternet()
        {
            Server.Failure = _random.Next(2) == 0 ? 0 : Pick(new[] { -1, 401, 404, 422, 429, 500, 503 });
            bool slow = _random.Next(3) == 0;
            Note($"Máy chủ: lỗi {Server.Failure}, chậm {slow}");
            if (slow) Server.Slow = true;
            else Server.Release();
        }

        private void ChangeWifi()
        {
            _wifi.IsCut = !_wifi.IsCut && _random.Next(3) == 0;
            _wifi.Delay = Between(0f, 0.25f);
            _wifi.Jitter = Between(0f, 0.1f);
            _wifi.Loss = Between(0f, 0.2f);
            Note(_wifi.IsCut ? "Đứt Wi-Fi" : $"Wi-Fi trễ {_wifi.Delay:0.00} giây, mất {_wifi.Loss:P0} gói");
        }

        private void MoveCamera()
        {
            Vector3 position;
            Quaternion rotation;
            // Đang quét marker thì phần lớn thời gian đứng trên marker A.
            switch (AppScreen == "Calibration" && _random.Next(2) == 0 ? 0 : _random.Next(5))
            {
                case 0: // Ngay trên marker A
                    position = k_MarkerAPos + Vector3.up;
                    rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    break;
                case 1: // Tư thế kỳ quặc, có khi sát sàn hay ngoài sân
                    position = new Vector3(Between(-6f, 6f), Between(0.05f, 2.4f), Between(-6f, 6f));
                    rotation = Quaternion.Euler(Between(-180f, 180f), Between(0f, 360f), Between(-180f, 180f));
                    break;
                default:
                    position = new Vector3(Between(-1.5f, 1.5f), Between(1.2f, 1.7f), Between(-1.5f, 1.5f));
                    rotation = Quaternion.Euler(Between(-20f, 50f), Between(0f, 360f), 0f);
                    break;
            }
            if (TrySetCamera(position, rotation)) Note($"Đi tới {position}");
        }

        private IEnumerator FastForward()
        {
            // Trận nhiều người chạy theo giờ chung của mọi máy nên không tua được.
            if (Time.timeScale != 1f || _room.InRoom) yield break;
            Note("Tua nhanh");
            Time.timeScale = k_FastForward;
            yield return Frames(_random.Next(20, 120));
            if (Time.timeScale == k_FastForward) Time.timeScale = 1f;
        }

        private IEnumerator Shoot()
        {
            HoldButton fire = _hud.GetComponentsInChildren<HoldButton>(false).FirstOrDefault(b => b.name == "FireButton");
            if (fire == null) yield break;
            Vector3? aim = FindEnemy();
            if (aim.HasValue)
            {
                Vector3 eye = Camera.main.transform.position;
                if (aim.Value != eye) TrySetCamera(eye, Quaternion.LookRotation(aim.Value - eye));
            }
            yield return Touch(fire, _random.Next(5, 90));
        }

        private Vector3? FindEnemy()
        {
            List<Vector3> found = Object.FindObjectsByType<SurvivalEnemy>(FindObjectsSortMode.None).Select(e => e.transform.position)
                .Concat(Object.FindObjectsByType<RemotePlayer>(FindObjectsSortMode.None).Select(p => p.transform.position))
                .Concat(_view.Targets.Where(IsShown).Select(t => t.BoardPosition)).ToList();
            if (_boss.Brain != null) found.Add(_boss.transform.position);
            return found.Count > 0 ? Pick(found) : (Vector3?)null;
        }

        // ---- Người khác trong mạng

        private void ChangeOtherPlayers()
        {
            Forget(ref _guest);
            Forget(ref _host);
            if (_room.Session.IsHost)
            {
                if (_guest == null)
                {
                    _guest = MakePlayer("Khách " + _steps, new Vector3(Between(-1f, 1f), 1.5f, Between(1f, 4f)), 180f);
                    Note("Khách xin vào phòng");
                    _guest.Join(_settings.GamePort, Application.version);
                }
                else Play(_guest);
            }
            else if (_host != null) Play(_host);
            else if (_random.Next(2) == 0)
            {
                var rules = new RoomRules(_random.Next(5, 60), _random.Next(3) * 5, Pick((RoomMode[])Enum.GetValues(typeof(RoomMode))), 1);
                _host = MakePlayer("Chủ khác " + _steps, new Vector3(0f, 1.5f, 3f), 180f);
                Note($"Máy khác mở phòng {rules.Mode}");
                _host.Host(_settings.GamePort, Application.version, rules);
            }
        }

        // Khách của phòng đã đóng, hoặc phòng của máy khác khi chính máy này đã mở phòng.
        private void Forget(ref TestPlayer player)
        {
            if (player == null) return;
            bool useless = player == _host ? _room.Session.IsHost : !_room.Session.IsHost;
            if (!useless && player.Ended == null) return;
            player.Session.Leave();
            Object.Destroy(player.gameObject);
            player = null;
        }

        private void Play(TestPlayer player)
        {
            if (!player.IsIn) return;
            int choice = _random.Next(12);
            if (choice == 0 && _wifi != null && _random.NextDouble() > k_LeaveChance) return;
            Note($"{player.name} làm việc số {choice}");
            switch (choice)
            {
                case 0:
                    player.Session.Leave();
                    break;
                case 1:
                    player.Client.SendTeam(_random.Next(2));
                    break;
                case 2:
                    player.Client.SendReady(false);
                    break;
                case 3:
                    player.Client.SendLoadout(_random.Next(6), _random.Next(6));
                    break;
                case 4:
                    player.Session.Server?.ReturnToLobby();
                    break;
                case 5:
                    player.Pose = new Pose(new Vector3(Between(-2f, 2f), 1.5f, Between(0f, 5f)), Quaternion.Euler(0f, Between(0f, 360f), 0f));
                    break;
                case 6:
                case 7:
                case 8:
                    player.Client.SendCalibrated(true);
                    player.Client.SendReady(true);
                    player.Session.Server?.TryStartMatch();
                    break;
                default:
                    if (!player.Client.TryGetPose(_room.Session.Client?.Slot ?? 0, NetSession.Now, out Pose victim)) break;
                    if (victim.position != player.Pose.position) player.ShootAt(victim.position, _random.Next(2));
                    break;
            }
        }

        // ---- Ngón tay

        private static List<Selectable> Touchables() =>
            Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None)
                .Where(c => c.IsInteractable() && !(c is Scrollbar) && c.GetComponent<LinkButton>() == null
                    && Finger.WhyUntouchable(c.transform) == null)
                .OrderBy(c => c.name).ToList();

        private IEnumerator TouchSomething()
        {
            ScrollRect[] lists = Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None);
            if (lists.Length > 0 && _random.Next(6) == 0) Pick(lists).verticalNormalizedPosition = Between(0f, 1f);

            _touchable.RemoveAll(c => c == null);
            if (_touchable.Count == 0) yield break;
            // Chỉ còn lối ra thì thường nán lại chờ, nếu không khỉ chẳng bao giờ quét xong marker hay chờ xong đếm ngược.
            if (_touchable.All(c => s_exits.Contains(c.name)) && _random.Next(4) > 0) yield break;
            Selectable control = Pick(_touchable.SelectMany(c => Enumerable.Repeat(c, s_weights.TryGetValue(c.name, out int w) ? w : 1)).ToList());
            // Đã mất công vào trận thì ít khi bỏ về giữa chừng.
            if (_wifi != null && control.name == "LeaveButton" && _random.NextDouble() > k_LeaveChance) yield break;
            if (control is TMP_InputField input) yield return Type(input);
            else yield return Touch(control, _random.Next(8) == 0 ? _random.Next(2, 40) : 0);
        }

        private IEnumerator Type(TMP_InputField input)
        {
            string word = Pick(s_words);
            Note($"Gõ \"{word}\" vào {input.name}");
            yield return Touch(input, 0);
            yield return null;
            if (input == null || !input.isFocused) yield break;
            foreach (char c in word)
                input.ProcessEvent(new Event { type = EventType.KeyDown, character = c });
            input.ForceLabelUpdate();
            yield return null;
            if (_random.Next(2) == 0) Back();
            else if (_random.Next(2) == 0) input.DeactivateInputField();
        }

        /// <summary>Chạm một điểm trong nút như ngón tay thật: chạm liền mấy cái thì cái sau trúng thứ vừa hiện ra ở đó.</summary>
        private IEnumerator Touch(Selectable control, int holdFrames)
        {
            var box = (RectTransform)control.transform;
            Rect rect = box.rect;
            Vector3 inside = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, Between(0.1f, 0.9f)), Mathf.Lerp(rect.yMin, rect.yMax, Between(0.1f, 0.9f)));
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, box.TransformPoint(inside));
            int taps = _random.Next(7) == 0 ? _random.Next(2, 5) : 1;
            _pressed.Add($"{MenuDriver.Screen}/{control.name}");
            Note($"Chạm {control.name}" + (taps > 1 ? $" {taps} lần" : "") + (holdFrames > 0 ? $" giữ {holdFrames} khung hình" : ""));

            for (int i = 0; i < taps; i++)
            {
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = point };
                GameObject touched = Hit(pointer);
                if (touched == null || touched.GetComponentInParent<LinkButton>() != null) yield break;
                pointer.pointerPressRaycast = pointer.pointerCurrentRaycast;
                GameObject down = ExecuteEvents.ExecuteHierarchy(touched, pointer, ExecuteEvents.pointerDownHandler);
                GameObject click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(touched);
                if (holdFrames > 0)
                {
                    yield return Frames(holdFrames / 2);
                    if (_random.Next(12) == 0) Back();
                    else if (_random.Next(12) == 0) yield return LeaveAppAndReturn();
                    yield return Frames(holdFrames / 2);
                }
                if (down != null) ExecuteEvents.Execute(down, pointer, ExecuteEvents.pointerUpHandler);
                touched = Hit(pointer);
                if (click != null && touched != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(touched) == click)
                    ExecuteEvents.Execute(click, pointer, ExecuteEvents.pointerClickHandler);
                if (_random.Next(2) == 0) yield return null;
            }
        }

        private static GameObject Hit(PointerEventData pointer)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            pointer.pointerCurrentRaycast = hits.Count > 0 ? hits[0] : default;
            return pointer.pointerCurrentRaycast.gameObject;
        }

        // ---- Kiểm tra

        private void Check()
        {
            string screen = MenuDriver.Screen ?? (_room.InMatch ? "Trận nhiều người" : _survival.IsRunning ? "Sinh Tồn một mình" : AppScreen);
            if (screen != _lastScreen)
            {
                _screens.TryGetValue(screen, out int seen);
                _screens[screen] = seen + 1;
                _lastScreen = screen;
            }

            bool isDropped = _room.Session.Status == SessionStatus.Reconnecting
                || (_guest != null && _guest.Session.Status == SessionStatus.Reconnecting);
            if (isDropped && !_wasDropped) _drops++;
            _wasDropped = isDropped;

            float now = Time.realtimeSinceStartup;
            _touchable = Touchables();
            if (_touchable.Count > 0) _lastTouchable = now;
            if (now - _lastTouchable > k_StuckSeconds) Fail($"Đã {k_StuckSeconds} giây không có gì để bấm.");

            if (Time.timeScale == 0f && MenuDriver.Screen == null && !_survival.IsHeld) Fail("Game đứng yên dù không tạm dừng.");
            if (Time.timeScale != 1f && screen == "Home") Fail($"Về trang chủ mà thời gian chạy với tốc độ {Time.timeScale}.");
            if (AppScreen != "Menu" && MenuDriver.Screen == "Home") Fail($"Trang chủ đang đè lên {AppScreen}.");
            if (AppScreen == "Menu" && MenuDriver.Screen == null) Fail("Ở menu mà không có màn hình nào.");
        }

        // Chỉ tìm chữ tràn, thiếu chữ, thiếu phông; nút trong danh sách cuộn bị che là bình thường.
        private IEnumerator CheckTexts()
        {
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            if (MenuDriver.Screen == null) yield break;
            List<string> problems = UiInspection.Problems(MenuDriver.Menu.Current).Where(p => p.Contains("chữ")).ToList();
            foreach (string problem in problems.Where(_seenErrors.Add)) _reports.Add(Describe(problem));
        }

        private void Fail(string problem) =>
            Assert.Fail(string.Join("\n\n", _reports.Append(Describe(problem))));

        private string Describe(string problem) =>
            $"[ARLT] Khỉ {_seed}, bước {_steps}: {problem}\n--- Vừa làm:\n{string.Join("\n", _trail)}";

        // Sau tất cả những việc trên, người chơi vẫn phải về được trang chủ, vào được ván mới và còn nguyên hồ sơ.
        private IEnumerator Finish()
        {
            _tracking.SetStatus(TrackingStatus.Good);
            Server.Failure = 0;
            Server.Release();
            if (_wifi != null) _wifi.IsCut = false;
            string[] wayHome = { "ConfirmButton", "HomeButton", "LeaveButton", "SkipButton" };
            float end = Time.realtimeSinceStartup + k_HomeSeconds;
            while (MenuDriver.Screen != "Home")
            {
                Selectable next = Touchables().FirstOrDefault(c => wayHome.Contains(c.name));
                if (next != null && _random.Next(4) > 0) yield return Touch(next, 0);
                else Back();
                yield return new WaitForSecondsRealtime(k_FadeSeconds);
                Check();
                if (Time.realtimeSinceStartup > end) Fail("Không về được trang chủ.");
            }

            var saved = new SaveStore(SaveFolder).Load(out LoadStatus status);
            if (status != LoadStatus.Loaded && !IsNewcomer) Fail($"File lưu ở tình trạng {status}.");
            if (saved.progress.xp < 0) Fail("Kinh nghiệm bị âm.");

            Note("Bấm CHƠI NGAY");
            Finger.Tap(MenuDriver.Menu.Current, "PlayButton");
            yield return null;
            if (MenuDriver.Screen == "SafetyWarningPanel")
            {
                yield return new WaitForSecondsRealtime(k_FadeSeconds);
                MenuDriver.Tap("AcceptButton");
            }
            end = Time.realtimeSinceStartup + k_PlaySeconds;
            while (AppScreen != "Shooting" || !Touchables().Any(c => c.name == "PauseButton"))
            {
                TrySetCamera(new Vector3(0.5f, 1.4f, 0.5f), Quaternion.Euler(20f, 90f, 0f));
                yield return null;
                if (Time.realtimeSinceStartup > end) Fail($"Bấm CHƠI NGAY mà không vào được ván, đang ở {AppScreen}/{MenuDriver.Screen}.");
            }
            Check();
        }

        // ---- Tiện ích

        private static int CountObjects() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        private static IEnumerator Frames(int count)
        {
            // Máy yếu thì đếm ít khung hình hơn, để mỗi việc vẫn mất chừng ấy thời gian.
            if (Application.targetFrameRate < 60) count = count / 3 + 1;
            for (int i = 0; i < count; i++) yield return null;
        }

        private float Between(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        private T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(items.Count)];
    }
}
