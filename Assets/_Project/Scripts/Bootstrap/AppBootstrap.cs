using System;
using System.Linq;
using ARLaserTag.AR;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Online;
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

        [Header("Nhiều người chơi")]
        [SerializeField] RoomFlow _room;
        [SerializeField] VersusMatch _versus;

        /// <summary>Độ khó của Sinh Tồn một mình; trong phòng dùng bộ của cấu hình nhiều người.</summary>
        [SerializeField] SurvivalSettings _soloSurvival;

        [Header("Hướng dẫn")]
        [SerializeField] TutorialSettings _tutorialSettings;
        [SerializeField] SurvivalSettings _tutorialSurvival;
        [SerializeField] TutorialOverlay _tutorialOverlay;

        [Header("Menu")]
        [SerializeField] MenuFlow _menu;
        [SerializeField] MusicPlayer _music;
        [SerializeField] UiSounds _sounds;
        [SerializeField] Canvas _canvas;
        [SerializeField] TextAsset _textFile;
        [SerializeField] WeaponSettings _weaponSettings;
        [SerializeField] MatchSettings _matchSettings;
        [SerializeField] OnlineSettings _onlineSettings;
        [SerializeField] ProgressionSettings _progressionSettings;

        /// <summary>Khung hình mỗi giây ở menu. Khi AR chạy, ARSession tự đặt lại theo camera.</summary>
        [SerializeField, Range(30, 120)] int _menuFrameRate = 60;

        [Header("Rung (mili giây)")]
        [SerializeField, Min(1)] int _killPulse = 40;
        [SerializeField, Min(1)] int _finishPulse = 250;
        [SerializeField, Range(1, 255)] int _pulseAmplitude = 160;

        enum AppScreen { Menu, Placing, Calibration, ArenaSetup, Shooting }

        /// <summary>Thư mục lưu dùng khi chạy test, để không đụng tới hồ sơ thật của người chơi.</summary>
        internal static string SaveFolderForTests;

        /// <summary>Máy chủ giả dùng khi chạy test, để không ghi vào bảng xếp hạng thật.</summary>
        internal static IHttpTransport TransportForTests;

        // Unity báo nút Back của Android thành phím Escape. Dùng InputAction vì Android có thể gửi phím xuống
        // và lên trong cùng một khung hình, khi đó Key.wasPressedThisFrame bỏ sót lần bấm đầu tiên.
        readonly InputAction _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");

        readonly Haptics _haptics = new Haptics();
        MenuContext _context;
        LeaderboardClient _online;
        MatchController _match;
        SoloSurvival _survival;
        TutorialMatch _tutorial;
        // Chỉ học, từ màn hình chào hoặc từ Cài đặt: xong thì về trang chủ chứ không vào ván.
        bool _tutorialOnly;

        // Ván đang chơi hoặc sắp chơi trên máy này: một trong hai cái trên, theo chế độ đã chọn.
        ILocalMatch _local;
        ArenaSetupFlow _arenaSetup;
        AutoArenaPlacer _placer;
        MatchMode _mode;
        AppScreen _screen;
        bool _arStarted;
        bool _arResting;             // AR đã nghỉ (camera tắt) do ở menu quá lâu
        float _menuIdleSeconds;      // Thời gian liên tục ở menu kể từ khi bắt đầu AR, theo thời gian thực
        bool _targetsWithdrawn;
        bool _arenaShared;

        // Nhật ký đo — chỉ tạo khi Debug.isDebugBuild.
        MeasurementLog _measurementLog;
        DriftLog _driftLog;

        PlayerDataService Player => _context.Player;

        void Start()
        {
            Application.targetFrameRate = _menuFrameRate;

            // Lấy stack trace cho từng dòng nhật ký thông tin làm khựng máy yếu; cảnh báo và lỗi vẫn giữ.
            if (!Debug.isDebugBuild) Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

            var player = new PlayerDataService(new SaveStore(SaveFolderForTests ?? Application.persistentDataPath));
            _online = new LeaderboardClient(
                _onlineSettings,
                TransportForTests ?? new UnityHttpTransport(_onlineSettings.ServerUrl, _onlineSettings.TimeoutSeconds),
                new OnlineStore(SaveFolderForTests ?? OnlineStore.DefaultFolder()),
                () => player.Avatar);
            _context = new MenuContext(new TextCatalog(_textFile.text), player, _weaponSettings, _matchSettings, _online,
                new PlayerProgress(player, _progressionSettings));
            foreach (LocalizedLabel label in _canvas.GetComponentsInChildren<LocalizedLabel>(true))
                label.Apply(_context.Texts);

            _match = new MatchController(_weapons, _arenaView, _boss, _matchSettings);
            _match.CountdownChanged += OnCountdownChanged;
            _match.Finished += OnMatchFinished;
            _local = _match;
            _weapons.TargetHit += OnTargetHit;

            _menu.Setup(_context, _sounds);
            _versus.Hud.Setup(_context.Texts);
            _menu.PlayRequested += OnPlayRequested;
            _menu.SafetyAccepted += OnSafetyAccepted;
            _menu.ResumeRequested += ResumeMatch;
            _menu.RestartRequested += RestartMatch;
            _menu.ArenaRequested += OpenArenaSetup;
            _menu.HomeRequested += LeaveToHome;
            _menu.QuitRequested += Application.Quit;
            _menu.TutorialRequested += OnTutorialRequested;

            _arenaSetup = new ArenaSetupFlow(_arenaView.Settings);
            _room.Setup(_menu, _context, _arenaSetup);
            _survival = new SoloSurvival(_versus, _weapons, _weaponSettings, _room.Session.Settings, _soloSurvival,
                () => _arenaSetup.Size, _matchSettings.CountdownSeconds);
            _survival.Finished += OnSurvivalFinished;

            _tutorial = new TutorialMatch(
                _survival, _context.Matches.Modes.First(m => m.IsSurvival), _tutorialSurvival, _tutorialSettings,
                _tutorialOverlay, _versus, _weapons, _shootingHud, _context.Texts);
            _tutorial.Ended += OnTutorialEnded;

            _room.CalibrationRequested += OnRoomCalibrationRequested;
            _room.MenuNeeded += () => Show(AppScreen.Menu);
            _room.HomeNeeded += GoHome;
            _room.MatchStarted += OnRoomMatchStarted;
            _room.MatchEnded += OnRoomMatchEnded;
            _room.ResumeRequested += ReturnToRoomMatch;

            // Không gắn tiếng bấm cho nút của phần bắn, vì ở đó đã có tiếng súng.
            _sounds.AttachTo(_menu);
            _sounds.AttachTo(_sessionStatusPanel);
            _sounds.AttachTo(_calibrationPanel);
            _sounds.AttachTo(_arenaSetupPanel);
            _sounds.AttachTo(_tutorialOverlay);

            Player.Changed += ApplyOptions;
            ApplyOptions();
            _music.Play(MusicTrack.Menu);
            _menu.ShowSplash();
        }

        void Update()
        {
            if (_screen == AppScreen.Shooting)
            {
                _match.Tick(Time.deltaTime);
                _survival.Tick(Time.deltaTime, Time.unscaledDeltaTime);
                _tutorial.Tick(Time.deltaTime);
            }
            // Chỉ gọi máy chủ ở menu, để mạng chậm không ảnh hưởng tới lúc đang bắn.
            if (_screen == AppScreen.Menu) _online.Tick(Time.unscaledDeltaTime);
            TickPlacing();
            TickMenuIdleRest();
            _versus.Tick(_screen == AppScreen.Shooting, _menu.Current != null || _survival.IsHeld);
            SyncTargets();
            _driftLog?.Tick(_arCamera.transform.position);

            if (_back.WasPressedThisFrame()) HandleBack();
        }

        void OnEnable() => _back.Enable();

        void OnDisable() => _back.Disable();

        void OnApplicationPause(bool paused)
        {
            if (!paused || _context == null) return;
            // Trận nhiều người không dừng được vì những người khác vẫn đang chơi.
            if (!_room.InRoom) PauseMatch();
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
            _survival?.Dispose();
            _online?.Dispose();
            _haptics.Dispose();
            _driftLog?.Dispose();
            _measurementLog?.Dispose();
        }

        // -----------------------------------------------------------------
        // Bắt đầu AR
        // -----------------------------------------------------------------

        void OnPlayRequested(MatchMode mode)
        {
            _tutorialOnly = false;
            StartPlay(mode);
        }

        void OnTutorialRequested()
        {
            _tutorialOnly = true;
            StartPlay(_context.Matches.FindMode(Player.LastMode));
        }

        void StartPlay(MatchMode mode)
        {
            _mode = mode;
            if (_arStarted) EnterArena();
            else _menu.ShowSafety();
        }

        // Người dùng đã đọc và chấp nhận cảnh báo an toàn.
        void OnSafetyAccepted()
        {
            StartAr();
            if (_room.InRoom) OnRoomCalibrationRequested();
            else EnterArena();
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

            _placer = new AutoArenaPlacer(_calibration.Calibration, _calibration.Settings.PlaceRetrySeconds);
            _arenaView.Setup(_calibration.Arena, _arenaSetup);
            _boundaryMonitor.Setup(_calibration.Arena, _arenaSetup, _arCamera.transform, _arenaView.Settings);
            _arenaSetupPanel.Setup(_arenaSetup, _boundaryMonitor, _calibration.Calibration, _sessionManager);

            _weapons.Setup(_calibration.Arena, _arCamera);
            _shootingHud.Setup(_weapons, _calibration.Calibration, _arCamera.transform);
            _boss.Setup(_arCamera.transform);
            _bossPresenter.Setup(_haptics, _arCamera);
            _versus.Setup(_calibration.Arena, _arCamera, _haptics, _sounds);

            _calibrationPanel.ContinueRequested += OnCalibrationDone;
            _arenaSetupPanel.MarkerRequested += OpenCalibration;
            _arenaSetupPanel.PlayRequested += PlayInArena;
            _shootingHud.PauseRequested += OnPauseButton;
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

        // Người chơi đã tự chọn sân thì ván sau dùng lại sân đó. Còn lại thì mỗi ván game tự đặt sân
        // quanh chỗ đang đứng, vì người chơi có thể đã đi chỗ khác.
        void EnterArena()
        {
            bool chosen = _calibration.Calibration.Phase == CalibrationPhase.Calibrated
                && _arenaSetup.Step == ArenaSetupStep.Confirmed
                && !_arenaSetup.Automatic;
            if (chosen) BeginMatch();
            else PlaceArena();
        }

        void PlaceArena()
        {
            _placer.Begin();
            Show(AppScreen.Placing);
        }

        void TickPlacing()
        {
            // Đang hỏi có thoát hay không thì chưa vào ván.
            if (_screen != AppScreen.Placing || _menu.Current != null) return;
            if (!_placer.Tick(Time.unscaledDeltaTime)) return;
            _arenaSetup.ConfirmAutomatic();
            PlayInArena();
        }

        void OpenArenaSetup()
        {
            _arenaSetup.DropAutomatic();
            Show(HasOrigin ? AppScreen.ArenaSetup : AppScreen.Calibration);
        }

        void OpenCalibration() => Show(AppScreen.Calibration);

        bool HasOrigin =>
            _calibration.Calibration.Phase == CalibrationPhase.Calibrated
            || _calibration.Calibration.Phase == CalibrationPhase.Suspended;

        /// <summary>
        /// Tích thời gian ở menu. Khi vượt ngưỡng và AR đang chạy (không trong phòng),
        /// phiên AR nghỉ: camera tắt, màn hình được phép tối.
        /// Khi vào phòng hoặc điều hướng ra khỏi menu, AR thức dậy trong <see cref="Show"/>.
        /// </summary>
        void TickMenuIdleRest()
        {
            // Vào phòng từ menu không đi qua Show().
            if (_arResting && _room.InRoom)
            {
                WakeAr();
                return;
            }

            // Rest() không làm gì khi phiên chưa Running, nên không được đánh dấu là đang nghỉ.
            if (!_arStarted || _screen != AppScreen.Menu || _room.InRoom || _arResting
                || _sessionManager.Phase != ArSessionPhase.Running)
            {
                _menuIdleSeconds = 0f;
                return;
            }

            _menuIdleSeconds += Time.unscaledDeltaTime;
            if (_menuIdleSeconds >= _sessionManager.MenuIdleRestSeconds)
            {
                _sessionManager.Rest();
                _arResting = true;
            }
        }

        void WakeAr()
        {
            _sessionManager.Wake();
            _arResting = false;
            _menuIdleSeconds = 0f;
        }

        void Show(AppScreen screen)
        {
            // Rời menu → thức phiên AR nếu đang nghỉ.
            if (screen != AppScreen.Menu && _arResting)
                WakeAr();

            _menuIdleSeconds = 0f;
            _screen = screen;
            if (screen != AppScreen.Shooting) _local.Suspend();
            if (screen != AppScreen.Menu) _menu.CloseAll();
            if (screen == AppScreen.Menu) _music.Play(MusicTrack.Menu);
            else _music.Play(screen == AppScreen.Shooting ? MusicTrack.Battle : MusicTrack.None);

            if (!_arStarted) return;
            // Mặt phẳng chỉ dùng để đặt gốc sân, nên tắt quét khi chơi cho máy đỡ nặng.
            _planeDetector.SetDetecting(screen == AppScreen.Calibration || screen == AppScreen.Placing);
            _calibrationPanel.SetOpen(screen == AppScreen.Calibration);
            _arenaSetupPanel.SetOpen(screen == AppScreen.ArenaSetup);
            _sessionStatusPanel.SetOpen(screen != AppScreen.Menu && screen != AppScreen.Shooting);
            _shootingHud.SetOpen(screen == AppScreen.Shooting);
        }

        void HandleBack()
        {
            if (_menu.HandleBack()) return;
            if (_room.InRoom)
            {
                _room.LeaveArena();
                return;
            }
            if (_screen == AppScreen.Shooting) PauseMatch();
            else LeaveToHome();
        }

        // Tập tự do không có gì để mất nên không hỏi.
        void LeaveToHome()
        {
            if (_room.InRoom)
            {
                _room.LeaveArena();
                return;
            }
            if (_local.IsRunning && (_mode.IsTimed || _mode.IsSurvival)) _menu.AskLeaveMatch(GoHome);
            else GoHome();
        }

        void GoHome()
        {
            _local.Abandon();
            _versus.End();
            Show(AppScreen.Menu);
            _menu.ShowHome();
        }

        // Gốc sân không còn: chơi một mình thì tự đặt lại rồi chơi tiếp, còn trong phòng thì phải quét lại marker A.
        // Đang ở menu hoặc tạm dừng thì chờ tới khi người chơi quay lại sân.
        void OnCalibrationPhaseChanged(CalibrationPhase phase)
        {
            // Khi đóng scene, dịch vụ căn chỉnh có thể báo kết thúc sau khi giao diện đã bị hủy.
            if (_calibrationPanel == null || _arenaSetupPanel == null || _shootingHud == null || _weapons == null) return;
            if (HasOrigin || _screen == AppScreen.Menu || _screen == AppScreen.Placing || _local.IsPaused) return;
            if (_screen == AppScreen.Shooting && !_room.InRoom) PlaceArena();
            else Show(AppScreen.Calibration);
        }

        // -----------------------------------------------------------------
        // Nhiều người chơi
        // -----------------------------------------------------------------

        void OnRoomCalibrationRequested()
        {
            if (!_arStarted) _menu.ShowSafety();
            else Show(HasOrigin ? AppScreen.ArenaSetup : AppScreen.Calibration);
        }

        void OnCalibrationDone()
        {
            if (_room.InMatch) ReturnToRoomMatch();
            else Show(AppScreen.ArenaSetup);
        }

        void OnRoomMatchStarted()
        {
            _local.Abandon();
            _shootingHud.ClearMessages();
            _shootingHud.SetMatch(null);
            _versus.Begin(_room.Session);
            ReturnToRoomMatch();
        }

        void ReturnToRoomMatch() => Show(HasOrigin ? AppScreen.Shooting : AppScreen.Calibration);

        void OnRoomMatchEnded()
        {
            _versus.End();
            _sounds.MatchFinish();
            _haptics.Pulse(_finishPulse, _pulseAmplitude);
        }

        void OnPauseButton()
        {
            if (_room.InRoom) _room.OpenMatchMenu();
            else PauseMatch();
        }

        // Có robot hoặc người khác thì cất mục tiêu tập bắn. Riêng trong phòng, kích thước sân theo chủ phòng và
        // gốc sân phải lấy từ marker A.
        void SyncTargets()
        {
            if (!_arStarted) return;
            bool withdrawn = _room.InRoom || _survival.IsRunning;
            if (_targetsWithdrawn != withdrawn) _arenaView.SetTargetsWithdrawn(_targetsWithdrawn = withdrawn);

            if (_arenaShared == _room.InRoom) return;
            _arenaShared = _room.InRoom;
            _arenaSetupPanel.SetInRoom(_arenaShared);
            _calibrationPanel.SetInRoom(_arenaShared);
            if (!_arenaShared) return;
            _arenaSetup.DropAutomatic();
            _calibration.ForgetFloorOrigin();
        }

        // -----------------------------------------------------------------
        // Ván chơi
        // -----------------------------------------------------------------

        void PlayInArena()
        {
            if (_room.InRoom) _room.FinishArena();
            else if (_local.IsRunning) ResumeMatch();
            else BeginMatch();
        }

        void BeginMatch()
        {
            if (_tutorialOnly || !Player.TutorialDone)
            {
                _local = _tutorial;
                _tutorial.Begin(_room.CreateRequest());
            }
            else if (_mode.IsSurvival)
            {
                _local = _survival;
                _survival.Begin(_mode, _room.CreateRequest());
            }
            else
            {
                _local = _match;
                _match.Begin(_mode, _context.LoadoutFor(_mode));
            }
            _shootingHud.ClearMessages();
            ShowMatch();
        }

        void OnTutorialEnded()
        {
            Player.SetTutorialDone(true);
            if (_tutorialOnly) GoHome();
            else BeginMatch();
        }

        void ResumeMatch()
        {
            if (!HasOrigin)
            {
                PlaceArena();
                return;
            }
            _local.Resume();
            ShowMatch();
        }

        // Gốc sân có thể đã mất trong lúc tạm dừng, nên đi qua cùng cửa với lúc vào sân.
        void RestartMatch()
        {
            _local.Abandon();
            EnterArena();
        }

        void ShowMatch()
        {
            Show(AppScreen.Shooting);
            _shootingHud.SetMatch(_match.Current);
        }

        void PauseMatch()
        {
            if (_screen != AppScreen.Shooting || _local.IsPaused) return;
            _local.Pause();
            _shootingHud.SetOpen(false);
            if (_local == _tutorial) _menu.ShowTutorialPause();
            else if (_survival.IsRunning) _menu.ShowPause(_survival.Run);
            else _menu.ShowPause(_match.Current);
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
                bossDefeated = match.BossDefeated,
                utcTicks = DateTime.UtcNow.Ticks
            }, match.Elapsed);
            ProgressReport report = _context.Progress.Record(new MatchActivity
            {
                Seconds = match.Elapsed,
                Kills = match.Kills,
                Shots = match.ShotsFired,
                Hits = match.ShotsHit,
                BossDefeated = match.BossDefeated
            }, DateTime.Now);
            _online.Submit(new ScoreReport(
                match.Mode.Id, match.Score, match.ShotsFired, match.ShotsHit, match.Kills, match.BossDefeated));

            _sounds.MatchFinish();
            _haptics.Pulse(_finishPulse, _pulseAmplitude);
            Show(AppScreen.Menu);
            _menu.ShowResult(match, rank, previousBest, report);
        }

        void OnSurvivalFinished(SurvivalRun run)
        {
            int previousBest = Player.SoloSurvivalBestWave;
            Player.RecordSoloSurvival(run.Waves, run.Kills, run.Shots, run.Hits, run.Seconds);
            ProgressReport report = _context.Progress.Record(new MatchActivity
            {
                Seconds = run.Seconds,
                Kills = run.Kills,
                Shots = run.Shots,
                Hits = run.Hits,
                Waves = run.Waves,
                Orbs = run.Orbs
            }, DateTime.Now);

            _sounds.MatchFinish();
            _haptics.Pulse(_finishPulse, _pulseAmplitude);
            Show(AppScreen.Menu);
            _menu.ShowResult(run, previousBest, report);
        }

        void ApplyOptions()
        {
            PlayerOptions options = Player.Options;
            float soundVolume = options.muted ? 0f : options.soundVolume;
            _music.Volume = options.muted ? 0f : options.musicVolume;
            _sounds.Volume = soundVolume;
            _weapons.SoundVolume = soundVolume;
            _haptics.Enabled = options.haptics;
            _online.Enabled = options.onlineRanking;
            _shootingHud.SetLeftHanded(options.leftHanded);
            _sessionStatusPanel.ShowDiagnostics(options.diagnostics);
        }
    }
}
