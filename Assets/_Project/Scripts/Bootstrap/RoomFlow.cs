using System;
using System.Net;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Đường đi của phần nhiều người: tìm phòng → phòng chờ → trận → kết quả → phòng chờ.
    /// Theo tình trạng phòng do chủ phòng gửi; việc cần tới AR được báo ra ngoài bằng sự kiện.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomFlow : MonoBehaviour
    {
        [SerializeField] private NetSession _session;
        [SerializeField] private JoinRoomScreen _join;
        [SerializeField] private CreateRoomScreen _create;
        [SerializeField] private LobbyScreen _lobby;
        [SerializeField] private MatchMenuScreen _matchMenu;
        [SerializeField] private RoomResultScreen _result;

        // Nhận ra đúng người khi nối lại; chỉ sống trong một lần mở ứng dụng.
        private readonly Guid _token = Guid.NewGuid();

        private MenuFlow _menu;
        private MenuContext _context;
        private ArenaSetupFlow _arena;
        private RoomFinder _finder;
        private RoomPhase? _phase;
        private string _code;
        private bool? _sentCalibrated;
        private int _sentPrimary;
        private int _sentSecondary;
        private double _matchStartedAt;

        /// <summary>Chỉ mở phòng trong máy này, dùng khi chạy test trên máy tính.</summary>
        internal static bool LoopbackForTests;

        public NetSession Session => _session;

        /// <summary>Đã vào hẳn một phòng, kể cả khi đang nối lại.</summary>
        public bool InRoom => _phase.HasValue;

        public bool InMatch => _phase == RoomPhase.Countdown || _phase == RoomPhase.Playing;

        /// <summary>Muốn đặt sân từ phòng chờ.</summary>
        public event Action CalibrationRequested;

        /// <summary>Sắp mở một màn hình menu nên phải rời phần AR.</summary>
        public event Action MenuNeeded;

        /// <summary>Đã ra khỏi phòng.</summary>
        public event Action HomeNeeded;

        public event Action MatchStarted;
        public event Action MatchEnded;
        public event Action ResumeRequested;

        public void Setup(MenuFlow menu, MenuContext context, ArenaSetupFlow arena)
        {
            _menu = menu;
            _context = context;
            _arena = arena;

            menu.Register(_join, LeaveJoinScreen);
            menu.Register(_create);
            menu.Register(_lobby, AskLeave);
            menu.Register(_matchMenu, CloseMatchMenu);
            menu.Register(_result, AskLeave);
            menu.VersusRequested += OpenJoinScreen;

            _join.CreateButton.onClick.AddListener(() => menu.Open(_create));
            _join.JoinRequested += Join;
            _join.CancelButton.onClick.AddListener(_session.Leave);
            _create.CreateRequested += Create;

            _lobby.PrimaryButton.onClick.AddListener(OpenLoadout);
            _lobby.SecondaryButton.onClick.AddListener(OpenLoadout);
            _lobby.CalibrateButton.onClick.AddListener(OpenArena);
            _lobby.TeamButton.onClick.AddListener(SwitchTeam);
            _lobby.ReadyButton.onClick.AddListener(ToggleReady);
            _lobby.StartButton.onClick.AddListener(() => _session.Server?.TryStartMatch());

            _matchMenu.ResumeButton.onClick.AddListener(CloseMatchMenu);
            _matchMenu.SettingsButton.onClick.AddListener(() => menu.OpenSettings(inMatch: true));
            _matchMenu.LeaveButton.onClick.AddListener(AskLeave);

            _result.LobbyButton.onClick.AddListener(() => _session.Server?.ReturnToLobby());
            _result.LeaveButton.onClick.AddListener(AskLeave);

            _session.StatusChanged += OnStatusChanged;
            _session.Ended += OnEnded;
        }

        /// <summary>Đặt sân xong: quay lại phòng chờ, hoặc quay lại trận nếu trận đã bắt đầu.</summary>
        public void FinishArena()
        {
            if (InMatch) ResumeRequested?.Invoke();
            else ShowLobby();
        }

        /// <summary>Bấm quay lại từ phần AR.</summary>
        public void LeaveArena()
        {
            if (InMatch) OpenMatchMenu();
            else ShowLobby();
        }

        public void OpenMatchMenu() => _menu.ShowOnly(_matchMenu);

        // ---- Vào phòng

        private void OpenJoinScreen()
        {
            _join.SetBusy(false);
            _join.ShowRooms(Array.Empty<RoomNotice>(), Application.version, true);
            _menu.Open(_join);
        }

        private void LeaveJoinScreen()
        {
            // Đang kết nối thì chỉ hủy kết nối, chưa rời màn hình.
            if (_session.Status != SessionStatus.Offline) _session.Leave();
            else _menu.Back();
        }

        private void Create(RoomRules rules)
        {
            // Phòng chờ chỉ hiện khi có trạng thái phòng, nên bấm liền hai cái thì cái sau vẫn trúng nút mở phòng.
            if (_session.Status != SessionStatus.Offline) return;
            IPAddress address = LoopbackForTests ? IPAddress.Loopback : LocalNetwork.FindAddress();
            if (address == null)
            {
                _menu.Notify("dialog.no_wifi");
                return;
            }
            // Nhả cổng nghe tin báo trước khi chính máy này phát tin.
            StopFinder();
            _code = RoomCode.Pretty(RoomCode.Encode(address));
            _session.Host(CreateRequest(), rules, _arena.Size, LoopbackForTests);
        }

        private void Join(IPAddress address, int port)
        {
            if (_session.Status != SessionStatus.Offline) return;
            IPAddress mine = LoopbackForTests ? IPAddress.Loopback : LocalNetwork.FindAddress();
            if (mine == null)
            {
                _menu.Notify("dialog.no_wifi");
                return;
            }
            if (!LocalNetwork.IsNearby(address, mine))
            {
                _menu.Notify("dialog.room_not_found");
                return;
            }
            _code = RoomCode.Pretty(RoomCode.Encode(address));
            _join.SetBusy(true);
            _session.Join(CreateRequest(), address, port);
        }

        /// <summary>Người chơi trên máy này cùng hai khẩu súng đã chọn, để vào phòng hoặc vào ván Sinh Tồn một mình.</summary>
        internal JoinRequest CreateRequest()
        {
            PlayerDataService player = _context.Player;
            return new JoinRequest(Application.version, _token, player.Name, player.Avatar,
                IndexOf(_context.Primary), IndexOf(_context.Secondary));
        }

        private int IndexOf(WeaponDefinition weapon) => _context.Weapons.IndexOf(weapon);

        // ---- Theo tình trạng phòng

        private void OnStatusChanged()
        {
            // Client là đối tượng mới ở mỗi phòng; đăng ký lại không bị lặp vì luôn gỡ trước.
            if (_session.Client != null)
            {
                _session.Client.StateChanged -= OnStateChanged;
                _session.Client.StateChanged += OnStateChanged;
            }
            if (_session.Status == SessionStatus.Online)
            {
                _sentCalibrated = null;
                _sentPrimary = _sentSecondary = -1;
            }
            RefreshLobby();
        }

        private void OnStateChanged()
        {
            RoomState state = _session.Client.State;
            RoomPhase? before = _phase;
            bool wasInMatch = InMatch;
            _phase = state.Phase;
            if (before != _phase)
            {
                if (InMatch && !wasInMatch)
                {
                    _matchStartedAt = NetSession.Now;
                    MatchStarted?.Invoke();
                }
                else if (_phase == RoomPhase.Ended) ShowResult(state);
                else if (_phase == RoomPhase.Lobby) ShowLobby();
            }
            RefreshLobby();
        }

        private void RefreshLobby()
        {
            if (_session.Client?.State != null)
                _lobby.Show(_session.Client, _code, _session.Status == SessionStatus.Online);
        }

        private void ShowLobby()
        {
            RefreshLobby();
            MenuNeeded?.Invoke();
            _menu.ShowOnly(_lobby);
        }

        private void ShowResult(RoomState state)
        {
            MatchEnded?.Invoke();
            RoomPlayer me = _session.Client.Me;
            float seconds = (float)(NetSession.Now - _matchStartedAt);
            if (state.Rules.Mode == RoomMode.Survival) _context.Player.RecordSurvival(state.WavesCleared,
                _session.Settings.Survival.MedalFor(state.WavesCleared, state.Rules.Waves) == SurvivalMedal.Gold, seconds);
            else if (me != null) _context.Player.RecordVersus(state.IsWinner(me), seconds);
            ProgressReport report = _context.Progress.Record(new MatchActivity
            {
                Seconds = seconds,
                Kills = me?.Kills ?? 0,
                Waves = state.WavesCleared,
                Won = me != null && state.IsWinner(me)
            }, DateTime.Now);
            _result.Show(state, _session.Client.Slot, report);
            MenuNeeded?.Invoke();
            _menu.ShowOnly(_result);
        }

        private void OnEnded(SessionEnd reason)
        {
            bool entered = InRoom;
            _phase = null;
            _join.SetBusy(false);
            _arena.Unlock();
            if (entered) HomeNeeded?.Invoke();
            string notice = NoticeFor(reason);
            if (notice != null) _menu.Notify(notice);
        }

        private static string NoticeFor(SessionEnd reason) => reason switch
        {
            SessionEnd.Left => null,
            SessionEnd.HostClosed => "dialog.room_closed",
            SessionEnd.NotFound => "dialog.room_not_found",
            SessionEnd.Lost => "dialog.room_lost",
            SessionEnd.RoomFull => "dialog.room_full",
            SessionEnd.InMatch => "dialog.room_in_match",
            SessionEnd.WrongVersion => "dialog.room_version",
            _ => "dialog.room_cannot_host"
        };

        // ---- Trong phòng

        private void OpenArena()
        {
            // Đang đi đặt sân thì chủ phòng chưa được bắt đầu.
            RoomPlayer me = _session.Client?.Me;
            if (me != null && me.Ready) _session.Client.SendReady(false);
            CalibrationRequested?.Invoke();
        }

        private void ToggleReady()
        {
            RoomPlayer me = _session.Client?.Me;
            if (me != null) _session.Client.SendReady(!me.Ready);
        }

        private void OpenLoadout()
        {
            if (_session.Client != null) _menu.OpenRoomLoadout(_session.Client.State.Rules.Mode);
        }

        private void SwitchTeam()
        {
            RoomPlayer me = _session.Client?.Me;
            if (me != null) _session.Client.SendTeam(1 - me.Team);
        }

        private void CloseMatchMenu()
        {
            _menu.CloseAll();
            ResumeRequested?.Invoke();
        }

        private void AskLeave() => _menu.Ask(_session.IsHost ? "dialog.close_room" : "dialog.leave_room", _session.Leave);

        private void Update()
        {
            if (_menu == null) return;
            TickFinder();
            if (InRoom) SyncRoom();
        }

        private void SyncRoom()
        {
            RoomClient client = _session.Client;
            if (client?.State == null) return;

            // Chủ phòng sửa sân khi chưa vào trận; mọi máy khác luôn theo sân của chủ phòng.
            if (_session.IsHost && !client.State.InMatch)
            {
                _arena.Unlock();
                _session.Server.SetArena(_arena.Size);
            }
            else _arena.Lock(client.State.Arena);

            if (_session.Status != SessionStatus.Online || client.Slot < 0) return;
            bool calibrated = _arena.Step == ArenaSetupStep.Confirmed;
            if (_sentCalibrated != calibrated)
            {
                _sentCalibrated = calibrated;
                client.SendCalibrated(calibrated);
            }
            int primary = IndexOf(_context.Primary);
            int secondary = IndexOf(_context.Secondary);
            if (client.State.InMatch || (primary == _sentPrimary && secondary == _sentSecondary)) return;
            _sentPrimary = primary;
            _sentSecondary = secondary;
            client.SendLoadout(primary, secondary);
        }

        // Chỉ nghe tin báo khi màn hình tìm phòng đang mở, để không tốn pin.
        private void TickFinder()
        {
            if (_menu.Current != _join || _session.Status != SessionStatus.Offline)
            {
                StopFinder();
                return;
            }
            bool changed = _finder == null;
            _finder ??= new RoomFinder(_session.Settings.DiscoveryPort, _session.Settings.RoomForgetSeconds);
            changed |= _finder.Tick(NetSession.Now);
            if (changed) _join.ShowRooms(_finder.Rooms, Application.version, _finder.Listening);
        }

        private void StopFinder()
        {
            _finder?.Dispose();
            _finder = null;
        }

        private void OnDestroy()
        {
            StopFinder();
            if (_session == null) return;
            _session.StatusChanged -= OnStatusChanged;
            _session.Ended -= OnEnded;
        }
    }
}
