using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Đường đi giữa các màn hình menu. Việc cần tới AR hoặc ván chơi được báo ra ngoài bằng sự kiện.
    /// </summary>
    public sealed class MenuFlow : MonoBehaviour
    {
        [SerializeField] private UiScreen _background;
        [SerializeField] private SplashScreen _splash;
        [SerializeField] private WelcomeScreen _welcome;
        [SerializeField] private HomeScreen _home;
        [SerializeField] private ProfileScreen _profile;
        [SerializeField] private ModeSelectScreen _modeSelect;
        [SerializeField] private LoadoutScreen _loadout;
        [SerializeField] private ArmoryScreen _armory;
        [SerializeField] private LeaderboardScreen _leaderboard;
        [SerializeField] private SafetyWarningPanel _safety;
        [SerializeField] private PauseScreen _pause;
        [SerializeField] private ResultScreen _result;
        [SerializeField] private SettingsScreen _settings;
        [SerializeField] private UiScreen _licenses;
        [SerializeField] private UiScreen _privacy;
        [SerializeField] private ConfirmDialog _dialog;

        [Tooltip("Để người chơi kịp xem điểm trước khi hỏi có tham gia bảng xếp hạng chung không.")]
        [SerializeField, Min(0.1f)] private float _askOnlineSeconds = 2.5f;

        // Tin báo chờ tới lúc có màn hình menu, để không che màn hình khi đang bắn.
        private readonly Queue<string> _notices = new Queue<string>();
        private readonly Dictionary<UiScreen, Action> _backActions = new Dictionary<UiScreen, Action>();
        private ScreenNavigator _navigator;
        private MenuContext _context;
        private UiSounds _sounds;
        // Mode hiện tại trong màn hình kết quả; dùng cho cả ván tính giờ và Sinh Tồn một mình.
        private MatchMode _resultMode;
        private bool _saveFailureReported;
        // Thời gian còn lại ở màn hình kết quả trước khi hỏi; 0 là không hỏi.
        private float _askOnlineIn;

        public event Action<MatchMode> PlayRequested;

        /// <summary>Muốn chơi nhiều người.</summary>
        public event Action VersusRequested;

        public event Action SafetyAccepted;
        public event Action ResumeRequested;
        public event Action RestartRequested;
        public event Action ArenaRequested;

        /// <summary>Muốn về trang chủ từ màn hình tạm dừng hoặc kết quả.</summary>
        public event Action HomeRequested;

        public event Action QuitRequested;

        /// <summary>Vào màn hướng dẫn rồi về trang chủ: sau màn hình chào, hoặc khi xem lại từ cài đặt.</summary>
        public event Action TutorialRequested;

        /// <summary>Màn hình đang nhận thao tác; null khi người chơi đang ở phần AR.</summary>
        public UiScreen Current => _navigator.Current;

        public void Setup(MenuContext context, UiSounds sounds)
        {
            _context = context;
            _sounds = sounds;
            _navigator = new ScreenNavigator(_background);

            foreach (MenuScreen screen in new MenuScreen[]
                     { _welcome, _home, _profile, _modeSelect, _loadout, _armory, _leaderboard, _pause, _result, _settings, _dialog })
                screen.Setup(context);
            foreach (UiScreen screen in new UiScreen[]
                     { _profile, _modeSelect, _loadout, _armory, _leaderboard, _safety, _settings, _licenses, _privacy })
                screen.BackRequested += _navigator.Back;

            _splash.Finished += () => _navigator.Show(context.Player.NeedsWelcome ? _welcome : _home);
            _welcome.Finished += () =>
            {
                // Có trang chủ ở dưới để quay lại được từ cảnh báo an toàn.
                ShowHome();
                TutorialRequested?.Invoke();
            };

            _home.PlayButton.onClick.AddListener(() => Play(context.Matches.FindMode(context.Player.LastMode)));
            _home.VersusButton.onClick.AddListener(() => VersusRequested?.Invoke());
            _home.PracticeButton.onClick.AddListener(() => _navigator.Push(_modeSelect));
            _home.ArmoryButton.onClick.AddListener(() => _navigator.Push(_armory));
            _home.LeaderboardButton.onClick.AddListener(() => ShowLeaderboard(context.Player.LastMode));
            _home.ProfileButton.onClick.AddListener(() => _navigator.Push(_profile));
            _home.SettingsButton.onClick.AddListener(() => OpenSettings(inMatch: false));

            _modeSelect.Selected += OnModeSelected;
            _loadout.StartRequested += Play;
            _safety.PrivacyButton.onClick.AddListener(() => _navigator.Push(_privacy));
            _safety.Accepted += () => SafetyAccepted?.Invoke();

            _pause.ResumeButton.onClick.AddListener(() => ResumeRequested?.Invoke());
            _pause.RestartButton.onClick.AddListener(() => RestartRequested?.Invoke());
            _pause.ArenaButton.onClick.AddListener(() => ArenaRequested?.Invoke());
            _pause.SettingsButton.onClick.AddListener(() => OpenSettings(inMatch: true));
            _pause.HomeButton.onClick.AddListener(() => HomeRequested?.Invoke());

            _result.AgainButton.onClick.AddListener(() => Play(_resultMode));
            _result.LeaderboardButton.onClick.AddListener(() => ShowLeaderboard(_resultMode.Id));
            _result.HomeButton.onClick.AddListener(() => HomeRequested?.Invoke());

            _settings.LicensesButton.onClick.AddListener(() => _navigator.Push(_licenses));
            _settings.PrivacyButton.onClick.AddListener(() => _navigator.Push(_privacy));
            _settings.OnlineToggled += AskOnline;
            _leaderboard.JoinRequested += () => AskOnline(true);
            _settings.ResetButton.onClick.AddListener(() => Ask("dialog.reset", ResetData));
            _settings.ReviewTutorialButton.onClick.AddListener(() => TutorialRequested?.Invoke());
            _dialog.Answered += _navigator.Back;

            context.Player.SaveFailed += OnSaveFailed;
            if (context.Player.LoadStatus == LoadStatus.Recovered) _notices.Enqueue("dialog.recovered");
            if (context.Player.LoadStatus == LoadStatus.Unreadable) _notices.Enqueue("dialog.unreadable");
        }

        public void ShowSplash() => _navigator.Show(_splash);
        public void ShowHome() => _navigator.Show(_home);
        public void ShowSafety() => _navigator.Push(_safety);
        public void CloseAll() => _navigator.CloseAll();

        /// <summary>Nhận thêm màn hình của phần khác vào chung một đường đi.</summary>
        /// <param name="onBack">Việc làm khi bấm quay lại; null là về màn hình trước.</param>
        public void Register(MenuScreen screen, Action onBack = null)
        {
            Action back = onBack ?? _navigator.Back;
            screen.Setup(_context);
            screen.BackRequested += back;
            _backActions.Add(screen, back);
        }

        /// <summary>Mở chồng lên màn hình đang có.</summary>
        public void Open(UiScreen screen) => _navigator.Push(screen);

        /// <summary>Về màn hình trước.</summary>
        public void Back() => _navigator.Back();

        /// <summary>Thay toàn bộ các màn hình đang mở.</summary>
        public void ShowOnly(UiScreen screen) => _navigator.Show(screen);

        /// <param name="inMatch">Đang dở ván thì không xem lại hướng dẫn được, vì nó sẽ thay ván đang dừng.</param>
        public void OpenSettings(bool inMatch)
        {
            _settings.ReviewTutorialButton.interactable = !inMatch;
            _navigator.Push(_settings);
        }

        /// <summary>Chọn hai khẩu súng cho trận nhiều người.</summary>
        public void OpenRoomLoadout(RoomMode mode)
        {
            _loadout.SetForRoom(mode);
            _navigator.Push(_loadout);
        }

        /// <summary>Hỏi trước khi làm một việc không quay lại được.</summary>
        public void Ask(string key, Action onConfirmed)
        {
            // Nút ngoài menu vẫn nhận chạm cho tới khi hộp thoại được vẽ, nên bấm liền hai cái sẽ hỏi hai lần.
            if (Current == _dialog) return;
            _dialog.SetQuestion(key, onConfirmed);
            _navigator.Push(_dialog);
        }

        /// <summary>Báo tin ngay khi có màn hình menu đang mở.</summary>
        public void Notify(string key) => _notices.Enqueue(key);

        public void ShowPause(PracticeMatch match)
        {
            _pause.SetMatch(match);
            _navigator.Show(_pause);
        }

        /// <summary>Mở màn hình tạm dừng cho ván Sinh Tồn một mình đang dở.</summary>
        public void ShowPause(SurvivalRun run)
        {
            _pause.SetMatch(run);
            _navigator.Show(_pause);
        }

        public void ShowTutorialPause()
        {
            _pause.SetTutorial();
            _navigator.Show(_pause);
        }

        public void ShowResult(PracticeMatch match, int rank, int previousBest, ProgressReport report)
        {
            _result.SetProgress(report);
            _resultMode = match.Mode;
            _result.SetResult(match, rank, previousBest);
            _navigator.Show(_result);
            PlayerOptions options = _context.Player.Options;
            _askOnlineIn = match.Score > 0 && !options.onlineRanking && !options.onlineAsked ? _askOnlineSeconds : 0f;
        }

        /// <summary>Mở màn hình kết quả cho ván Sinh Tồn một mình vừa kết thúc.</summary>
        public void ShowResult(SurvivalRun run, int previousBest, ProgressReport report)
        {
            _result.SetProgress(report);
            _resultMode = run.Mode;
            _result.SetResult(run, previousBest);
            _navigator.Show(_result);
            _askOnlineIn = 0f;
        }

        /// <summary>Hỏi trước khi bỏ ván đang tính điểm.</summary>
        public void AskLeaveMatch(Action onConfirmed) => Ask("dialog.leave", onConfirmed);

        /// <summary>Xử lý nút Back của điện thoại.</summary>
        /// <returns>False nếu không có màn hình menu nào đang mở.</returns>
        public bool HandleBack()
        {
            UiScreen current = Current;
            if (current == null) return false;
            if (current == _splash || current.TryCloseKeyboard()) return true;

            _sounds.Back();
            if (current == _home || current == _welcome) Ask("dialog.quit", () => QuitRequested?.Invoke());
            else if (current == _pause) ResumeRequested?.Invoke();
            else if (current == _result) HomeRequested?.Invoke();
            else if (_backActions.TryGetValue(current, out Action back)) back();
            else _navigator.Back();
            return true;
        }

        private void Update()
        {
            if (_askOnlineIn > 0f && Current == _result)
            {
                _askOnlineIn -= Time.unscaledDeltaTime;
                if (_askOnlineIn <= 0f) AskOnline(true);
            }
            if (_notices.Count == 0) return;
            if (Current == null || Current == _dialog || Current == _splash) return;
            _sounds.Error();
            Ask(_notices.Dequeue(), null);
        }

        private void OnDestroy()
        {
            if (_context != null) _context.Player.SaveFailed -= OnSaveFailed;
        }

        private void Play(MatchMode mode) => PlayRequested?.Invoke(mode);

        private void OnModeSelected(MatchMode mode)
        {
            _context.Player.SetLastMode(mode.Id);
            if (!mode.IsTimed)
            {
                Play(mode);
                return;
            }
            _loadout.SetMode(mode);
            _navigator.Push(_loadout);
        }

        private void ShowLeaderboard(string modeId)
        {
            _leaderboard.SelectMode(modeId);
            _navigator.Push(_leaderboard);
        }

        private void AskOnline(bool on)
        {
            if (!on)
            {
                Ask("dialog.online_off", LeaveOnline);
                return;
            }
            _askOnlineIn = 0f;
            _context.Player.EditOptions(o => o.onlineAsked = true);
            string watching = Current == _leaderboard ? _leaderboard.ModeId : _context.Player.LastMode;
            Ask("dialog.online", () => JoinOnline(watching));
        }

        /// <param name="firstMode">Chế độ người chơi đang xem, được gửi trước để có hạng ngay.</param>
        private void JoinOnline(string firstMode)
        {
            SaveOnlineOption(true);
            SubmitBest(firstMode);
            foreach (MatchMode mode in _context.Matches.Modes)
                if (mode.IsTimed && mode.Id != firstMode) SubmitBest(mode.Id);
        }

        private void LeaveOnline()
        {
            SaveOnlineOption(false);
            _context.Online.DeletePlayer();
        }

        private void SaveOnlineOption(bool on)
        {
            _context.Player.EditOptions(o => o.onlineRanking = on);
            _context.Player.Flush();
            if (Current == _settings) _settings.Open();
        }

        /// <summary>Gửi điểm cao nhất đang có trên máy, để người chơi không phải chơi lại mới có hạng.</summary>
        private void SubmitBest(string modeId)
        {
            List<MatchRecord> records = _context.Player.Records(modeId);
            if (records.Count == 0) return;
            MatchRecord best = records[0];
            _context.Online.Submit(new ScoreReport(
                best.mode, best.score, best.shots, best.hits, best.kills, best.bossDefeated));
        }

        private void ResetData()
        {
            _context.Player.ResetAll();
            _context.Online.DeletePlayer();
            // Mở lại để màn hình cài đặt hiện các giá trị mặc định.
            _settings.Open();
        }

        // Báo một lần mỗi phiên; file không đọc được thì người chơi đã được báo từ đầu.
        private void OnSaveFailed()
        {
            if (_saveFailureReported || _context.Player.LoadStatus == LoadStatus.Unreadable) return;
            _saveFailureReported = true;
            _notices.Enqueue("dialog.save_failed");
        }
    }
}
