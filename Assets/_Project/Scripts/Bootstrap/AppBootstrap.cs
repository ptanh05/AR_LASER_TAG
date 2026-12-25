using System;
using ARLaserTag.AR;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Điểm khởi tạo duy nhất của ứng dụng. Điều phối luồng:
    /// menu → cảnh báo an toàn → bắt đầu AR → căn chỉnh gốc sân → đặt sân → ván chơi → kết quả.
    /// Không có singleton, không dùng Find* hay GameManager.
    /// </summary>
    public sealed class AppBootstrap : MonoBehaviour
    {
        [Header("AR")]
        [SerializeField] ARSessionManager _sessionManager;
        [SerializeField] ARTrackingMonitor _trackingMonitor;

        /// <summary>Camera AR: vị trí người chơi và hướng bắn.</summary>
        [SerializeField] Camera _arCamera;
        [SerializeField] SessionStatusPanel _sessionStatusPanel;
        [SerializeField] ArenaCalibrationBehaviour _calibration;
        [SerializeField] ArPlaneDetector _planeDetector;
        [SerializeField] CalibrationPanel _calibrationPanel;

        [Header("Sân chơi và súng")]
        [SerializeField] ArenaView _arenaView;
        [SerializeField] ArenaBoundaryMonitor _boundaryMonitor;
        [SerializeField] ArenaSetupPanel _arenaSetupPanel;
        [SerializeField] BossEncounter _boss;
        [SerializeField] BossPresenter _bossPresenter;
        [SerializeField] PlayerWeapons _weapons;
        [SerializeField] ShootingHud _shootingHud;

        [Header("Menu")]
        [SerializeField] MenuFlow _menu;
        [SerializeField] MusicPlayer _music;
        [SerializeField] UiSounds _sounds;
        [SerializeField] Canvas _canvas;
        [SerializeField] TextAsset _textFile;
        [SerializeField] WeaponSettings _weaponSettings;
        [SerializeField] MatchSettings _matchSettings;

        /// <summary>Khung hình mỗi giây ở menu. Khi AR chạy, ARSession tự đặt lại theo camera.</summary>
        [SerializeField, Range(30, 120)] int _menuFrameRate = 60;

        [Header("Rung (mili giây)")]
        [SerializeField, Min(1)] int _killPulse = 40;
        [SerializeField, Min(1)] int _finishPulse = 250;
        [SerializeField, Range(1, 255)] int _pulseAmplitude = 160;

        enum AppScreen { Menu, Calibration, ArenaSetup, Shooting }

        /// <summary>Thư mục lưu dùng khi chạy test, để không đụng tới hồ sơ thật của người chơi.</summary>
        internal static string SaveFolderForTests;

        // Unity báo nút Back của Android thành phím Escape. Dùng InputAction vì Android có thể gửi phím xuống
        // và lên trong cùng một khung hình, khi đó Key.wasPressedThisFrame bỏ sót lần bấm đầu tiên.
        readonly InputAction _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");

        readonly Haptics _haptics = new Haptics();
        MenuContext _context;
        MatchController _match;
        MatchMode _mode;
        AppScreen _screen;
        bool _arStarted;

        // Nhật ký đo — chỉ tạo khi Debug.isDebugBuild.
        MeasurementLog _measurementLog;
        DriftLog _driftLog;

        PlayerDataService Player => _context.Player;

        void Start()
        {
            Application.targetFrameRate = _menuFrameRate;
            var player = new PlayerDataService(new SaveStore(SaveFolderForTests ?? Application.persistentDataPath));
            _context = new MenuContext(new TextCatalog(_textFile.text), player, _weaponSettings, _matchSettings);
            foreach (LocalizedLabel label in _canvas.GetComponentsInChildren<LocalizedLabel>(true))
                label.Apply(_context.Texts);

            _match = new MatchController(_weapons, _arenaView, _boss, _matchSettings);
            _match.CountdownChanged += OnCountdownChanged;
            _match.Finished += OnMatchFinished;
            _weapons.TargetHit += OnTargetHit;

            _menu.Setup(_context, _sounds);
            _menu.PlayRequested += OnPlayRequested;
            _menu.SafetyAccepted += OnSafetyAccepted;
            _menu.ResumeRequested += ResumeMatch;
            _menu.RestartRequested += RestartMatch;
            _menu.ArenaRequested += () => Show(AppScreen.ArenaSetup);
            _menu.HomeRequested += LeaveToHome;
            _menu.QuitRequested += Application.Quit;

            // Không gắn tiếng bấm cho nút của phần bắn, vì ở đó đã có tiếng súng.
            _sounds.AttachTo(_menu);
            _sounds.AttachTo(_sessionStatusPanel);
            _sounds.AttachTo(_calibrationPanel);
            _sounds.AttachTo(_arenaSetupPanel);

            Player.Changed += ApplyOptions;
            ApplyOptions();
            _music.Play(MusicTrack.Menu);
            _menu.ShowSplash();
        }

        void Update()
        {
            if (_screen == AppScreen.Shooting) _match.Tick(Time.deltaTime);
            _driftLog?.Tick(_arCamera.transform.position);

            if (_back.WasPressedThisFrame()) HandleBack();
        }

        void OnEnable() => _back.Enable();

        void OnDisable() => _back.Disable();

        void OnApplicationPause(bool paused)
        {
            if (!paused || _context == null) return;
            PauseMatch();
            Player.Flush();
        }

        void OnDestroy()
        {
            // Dịch vụ căn chỉnh có thể đã bị hủy trước khi thoát scene.
            if (_calibration != null && _calibration.Calibration != null)
                _calibration.Calibration.PhaseChanged -= OnCalibrationPhaseChanged;
            if (_weapons != null) _weapons.TargetHit -= OnTargetHit;
            if (_context != null) Player.Changed -= ApplyOptions;
            _back.Dispose();
            _match?.Dispose();
            _haptics.Dispose();
            _driftLog?.Dispose();
            _measurementLog?.Dispose();
        }

        // -----------------------------------------------------------------
        // Bắt đầu AR
        // -----------------------------------------------------------------

        void OnPlayRequested(MatchMode mode)
        {
            _mode = mode;
            if (_arStarted) EnterArena();
            else _menu.ShowSafety();
        }

        // Người dùng đã đọc và chấp nhận cảnh báo an toàn.
        void OnSafetyAccepted()
        {
            StartAr();
            EnterArena();
        }

        void StartAr()
        {
            _arStarted = true;

            // Truyền interface thay vì class cụ thể để SessionStatusPanel không phụ thuộc AR assembly.
            _sessionStatusPanel.Setup(_sessionManager, _trackingMonitor, _arCamera.transform);
            _sessionStatusPanel.HomeRequested += LeaveToHome;

            // Thiết lập panel căn chỉnh trước khi bắt đầu phiên AR.
            _calibrationPanel.Setup(
                _calibration.Calibration,
                _planeDetector,
                _sessionManager,
                _calibration.Settings);

            var arenaSetup = new ArenaSetupFlow(_arenaView.Settings);
            _arenaView.Setup(_calibration.Arena, arenaSetup);
            _boundaryMonitor.Setup(_calibration.Arena, arenaSetup, _arCamera.transform, _arenaView.Settings);
            _arenaSetupPanel.Setup(arenaSetup, _boundaryMonitor, _calibration.Calibration, _sessionManager);

            _weapons.Setup(_calibration.Arena, _arCamera);
            _shootingHud.Setup(_weapons, _calibration.Calibration);
            _boss.Setup(_arCamera.transform);
            _bossPresenter.Setup(_haptics, _arCamera);

            _calibrationPanel.ContinueRequested += () => Show(AppScreen.ArenaSetup);
            _arenaSetupPanel.MarkerRequested += () => Show(AppScreen.Calibration);
            _arenaSetupPanel.PlayRequested += PlayInArena;
            _shootingHud.PauseRequested += PauseMatch;
            _calibration.Calibration.PhaseChanged += OnCalibrationPhaseChanged;

            if (Debug.isDebugBuild)
            {
                _measurementLog = new MeasurementLog(
                    Application.persistentDataPath,
                    _calibration.Calibration);
                _driftLog = new DriftLog(
                    Application.persistentDataPath,
                    _calibration.Calibration,
                    _calibration.Arena);
            }

            _sessionManager.Begin();
        }

        // -----------------------------------------------------------------
        // Chuyển màn hình
        // -----------------------------------------------------------------

        // Phiên AR vẫn chạy khi ở menu, nên ván sau dùng lại được sân đã đặt.
        void EnterArena()
        {
            bool ready = _calibration.Calibration.Phase == CalibrationPhase.Calibrated
                && _arenaView.Flow.Step == ArenaSetupStep.Confirmed;
            if (ready) BeginMatch();
            else Show(HasOrigin ? AppScreen.ArenaSetup : AppScreen.Calibration);
        }

        bool HasOrigin =>
            _calibration.Calibration.Phase == CalibrationPhase.Calibrated
            || _calibration.Calibration.Phase == CalibrationPhase.Suspended;

        void Show(AppScreen screen)
        {
            _screen = screen;
            if (screen != AppScreen.Shooting) _match.Suspend();
            if (screen != AppScreen.Menu) _menu.CloseAll();
            if (screen == AppScreen.Menu) _music.Play(MusicTrack.Menu);
            else _music.Play(screen == AppScreen.Shooting ? MusicTrack.Battle : MusicTrack.None);

            if (!_arStarted) return;
            _calibrationPanel.SetOpen(screen == AppScreen.Calibration);
            _arenaSetupPanel.SetOpen(screen == AppScreen.ArenaSetup);
            _sessionStatusPanel.SetOpen(screen == AppScreen.Calibration || screen == AppScreen.ArenaSetup);
            _shootingHud.SetOpen(screen == AppScreen.Shooting);
        }

        void HandleBack()
        {
            if (_menu.HandleBack()) return;
            if (_screen == AppScreen.Shooting) PauseMatch();
            else LeaveToHome();
        }

        // Chỉ ván tính giờ mới có điểm để mất, nên chỉ hỏi ở ván đó.
        void LeaveToHome()
        {
            if (_match.Current != null && _match.Current.Mode.IsTimed) _menu.AskLeaveMatch(GoHome);
            else GoHome();
        }

        void GoHome()
        {
            _match.Abandon();
            Show(AppScreen.Menu);
            _menu.ShowHome();
        }

        // Gốc sân không còn thì người chơi phải quét lại marker, nên mở lại phần căn chỉnh.
        // Đang ở menu hoặc tạm dừng thì chờ tới khi người chơi quay lại sân.
        void OnCalibrationPhaseChanged(CalibrationPhase phase)
        {
            // Khi đóng scene, dịch vụ căn chỉnh có thể báo kết thúc sau khi giao diện đã bị hủy.
            if (_calibrationPanel == null || _arenaSetupPanel == null || _shootingHud == null || _weapons == null) return;
            if (HasOrigin || _screen == AppScreen.Menu || _match.IsPaused) return;
            Show(AppScreen.Calibration);
        }

        // -----------------------------------------------------------------
        // Ván chơi
        // -----------------------------------------------------------------

        void PlayInArena()
        {
            if (_match.Current != null) ResumeMatch();
            else BeginMatch();
        }

        void BeginMatch()
        {
            _match.Begin(_mode, _context.LoadoutFor(_mode));
            _shootingHud.ClearMessages();
            ShowMatch();
        }

        void ResumeMatch()
        {
            if (!HasOrigin)
            {
                Show(AppScreen.Calibration);
                return;
            }
            _match.Resume();
            ShowMatch();
        }

        // Gốc sân có thể đã mất trong lúc tạm dừng, nên đi qua cùng cửa với lúc vào sân.
        void RestartMatch()
        {
            _match.Abandon();
            EnterArena();
        }

        void ShowMatch()
        {
            Show(AppScreen.Shooting);
            _shootingHud.SetMatch(_match.Current);
        }

        void PauseMatch()
        {
            if (_screen != AppScreen.Shooting || _match.IsPaused) return;
            _match.Pause();
            _shootingHud.SetOpen(false);
            _menu.ShowPause(_match.Current);
        }

        void OnCountdownChanged(int number)
        {
            if (number > 0) _sounds.Count();
            else _sounds.MatchStart();
        }

        void OnTargetHit(HitSummary hit)
        {
            if (hit.Kills > 0) _haptics.Pulse(_killPulse, _pulseAmplitude);
        }

        void OnMatchFinished(PracticeMatch match)
        {
            int previousBest = Player.BestScore(match.Mode.Id);
            int rank = Player.RecordMatch(new MatchRecord
            {
                mode = match.Mode.Id,
                score = match.Score,
                shots = match.ShotsFired,
                hits = match.ShotsHit,
                kills = match.Kills,
                utcTicks = DateTime.UtcNow.Ticks
            }, match.Elapsed);

            _sounds.MatchFinish();
            _haptics.Pulse(_finishPulse, _pulseAmplitude);
            Show(AppScreen.Menu);
            _menu.ShowResult(match, rank, previousBest);
        }

        void ApplyOptions()
        {
            PlayerOptions options = Player.Options;
            _music.Volume = options.musicVolume;
            _sounds.Volume = options.soundVolume;
            _weapons.SoundVolume = options.soundVolume;
            _haptics.Enabled = options.haptics;
            _shootingHud.SetLeftHanded(options.leftHanded);
            _sessionStatusPanel.ShowDiagnostics(options.diagnostics);
        }
    }
}
