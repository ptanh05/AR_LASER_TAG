using System;
using System.Collections.Generic;
using System.Net;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    public enum SessionStatus
    {
        Offline,
        Connecting,
        Online,
        Reconnecting
    }

    /// <summary>Vì sao rời khỏi phòng.</summary>
    public enum SessionEnd
    {
        /// <summary>Người chơi tự rời.</summary>
        Left,
        HostClosed,
        NotFound,
        Lost,
        RoomFull,
        InMatch,
        WrongVersion,
        CannotHost
    }

    /// <summary>
    /// Nối phòng chơi với gói mạng: mở phòng, vào phòng, chuyển gói tin và tự nối lại khi rớt.
    /// Luật chơi nằm ở <see cref="RoomServer"/>, bản sao để hiển thị nằm ở <see cref="RoomClient"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetSession : MonoBehaviour, IMatchSession
    {
        private const string k_Up = "arlt.up";
        private const string k_Down = "arlt.down";

        [SerializeField] private MultiplayerSettings _settings;
        [SerializeField] private WeaponSettings _weapons;

        private NetworkManager _manager;
        private UnityTransport _transport;
        private RoomAdvertiser _advertiser;
        private JoinRequest _me;
        private string _address;
        private int _port;
        private double _retryAt;
        private double _giveUpAt;
        private bool _hostClosed;
        // NGO báo rớt mạng cả khi chính mình đang bật hoặc tắt nó.
        private bool _restarting;

        public SessionStatus Status { get; private set; }

        /// <summary>Phòng do máy này làm chủ; null nếu là khách.</summary>
        public RoomServer Server { get; private set; }

        /// <summary>Phòng đang tham gia; null khi không ở trong phòng nào.</summary>
        public RoomClient Client { get; private set; }

        public bool IsHost => Server != null;
        public MultiplayerSettings Settings => _settings;
        public SurvivalSettings Survival => _settings.Survival;

        /// <summary>Đồng hồ của máy này, dùng cho mọi phép đổi giờ của phòng.</summary>
        public static double Now => Time.realtimeSinceStartupAsDouble;

        double IMatchSession.Now => Now;

        public event Action StatusChanged;

        /// <summary>Đã ra khỏi phòng; gọi sau khi mọi thứ được dọn xong.</summary>
        public event Action<SessionEnd> Ended;

        /// <summary>Độ trễ khứ hồi tới chủ phòng, tính bằng mili giây; 0 ở máy chủ phòng.</summary>
        public int PingMilliseconds =>
            Status == SessionStatus.Online && !IsHost
                ? (int)_transport.GetCurrentRtt(NetworkManager.ServerClientId)
                : 0;

        internal UnityTransport Transport => _transport;
        internal WeaponSettings Weapons => _weapons;

        internal void Setup(MultiplayerSettings settings, WeaponSettings weapons)
        {
            _settings = settings;
            _weapons = weapons;
        }

        /// <summary>
        /// Mở phòng và vào luôn với tư cách chủ phòng. <paramref name="loopbackOnly"/> dùng khi thử trên một máy
        /// tính, để không phải mở cổng ra mạng ngoài.
        /// </summary>
        public bool Host(JoinRequest me, RoomRules rules, ArenaSize arena, bool loopbackOnly = false, int port = 0)
        {
            Prepare(me);
            _port = port > 0 ? port : _settings.GamePort;
            Server = new RoomServer(_settings, _weapons.Weapons, me.Version, rules, arena, new ServerOutput(this));
            string listen = loopbackOnly ? "127.0.0.1" : "0.0.0.0";
            _transport.SetConnectionData("127.0.0.1", (ushort)_port, listen);
            _manager.NetworkConfig.ConnectionData = me.ToBytes();
            _manager.ConnectionApprovalCallback = Approve;
            if (!_manager.StartHost())
            {
                End(SessionEnd.CannotHost);
                return false;
            }
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(k_Up, OnUpMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(k_Down, OnDownMessage);
            Server.OnConnected(NetworkManager.ServerClientId);
            _advertiser = new RoomAdvertiser(_settings.DiscoveryPort, _settings.BeaconSeconds,
                loopbackOnly ? new[] { IPAddress.Loopback } : null);
            SetStatus(SessionStatus.Online);
            return true;
        }

        /// <summary>Xin vào phòng ở một địa chỉ. Kết quả báo qua <see cref="StatusChanged"/> hoặc <see cref="Ended"/>.</summary>
        public void Join(JoinRequest me, IPAddress address, int port = 0)
        {
            Prepare(me);
            _address = address.ToString();
            _port = port > 0 ? port : _settings.GamePort;
            _giveUpAt = Now + _settings.ConnectSeconds;
            SetStatus(SessionStatus.Connecting);
            Connect();
        }

        /// <summary>Chủ động rời phòng; chủ phòng rời thì phòng đóng.</summary>
        public void Leave()
        {
            if (Status != SessionStatus.Offline) End(SessionEnd.Left);
        }

        private void Prepare(JoinRequest me)
        {
            if (Status != SessionStatus.Offline) throw new InvalidOperationException("Đang ở trong một phòng khác.");
            _me = me ?? throw new ArgumentNullException(nameof(me));
            _hostClosed = false;
            Client = new RoomClient(_settings, new ClientOutput(this));
            Client.Closing += () => _hostClosed = true;
            CreateManager();
        }

        private void CreateManager()
        {
            // Mỗi phòng một NetworkManager mới: tắt cái cũ mất vài khung hình, dùng lại ngay dễ lỗi.
            var root = new GameObject("Network");
            root.SetActive(false);
            _transport = root.AddComponent<UnityTransport>();
            _transport.ConnectTimeoutMS = 500;
            // Phiên này tự canh giờ từng lần thử (xem TryAgain), nên gói mạng không được bỏ cuộc trước.
            _transport.MaxConnectAttempts = Mathf.CeilToInt(_settings.RetrySeconds * 2f) + 2;
            _transport.DisconnectTimeoutMS = Mathf.RoundToInt(_settings.SilenceSeconds * 1000f);
            _manager = root.AddComponent<NetworkManager>();
            _manager.LogLevel = LogLevel.Error;
            _manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = _transport,
                ConnectionApproval = true,
                EnableSceneManagement = false,
                TickRate = 30
            };
            root.SetActive(true);
            _manager.OnClientConnectedCallback += OnConnected;
            _manager.OnClientDisconnectCallback += OnDisconnected;
        }

        private void Connect()
        {
            _restarting = true;
            _retryAt = Now + _settings.RetrySeconds;
            _transport.SetConnectionData(_address, (ushort)_port);
            _manager.NetworkConfig.ConnectionData = _me.ToBytes();
            bool started = _manager.StartClient();
            _restarting = false;
            if (started) _manager.CustomMessagingManager.RegisterNamedMessageHandler(k_Down, OnDownMessage);
        }

        /// <summary>
        /// Bỏ lần nối quá giờ rồi thử lại. Cần cả khi gói mạng không báo lỗi: Unity Transport 2.7.5 mất gói
        /// "chấp nhận kết nối" thì máy khách không bao giờ được báo là đã nối.
        /// </summary>
        private void TryAgain(double now)
        {
            if (_pendingEnd.HasValue || _manager.ShutdownInProgress) return;
            if (now >= _giveUpAt)
            {
                EndLater(Status == SessionStatus.Connecting ? SessionEnd.NotFound : SessionEnd.Lost);
                return;
            }
            if (now < _retryAt) return;
            if (_manager.IsListening)
            {
                _restarting = true;
                _manager.Shutdown();
                return;
            }
            Connect();
        }

        private void Update()
        {
            double now = Now;
            if (Status == SessionStatus.Connecting || Status == SessionStatus.Reconnecting) TryAgain(now);
            if (Status != SessionStatus.Online || Server == null) return;
            Server.Tick(now);
            if (_advertiser != null && _advertiser.IsDue(now)) _advertiser.Send(Notice(), now);
        }

        private RoomNotice Notice()
        {
            int connected = 0;
            foreach (RoomPlayer p in Server.State.Players)
                if (p.Connected) connected++;
            return new RoomNotice
            {
                Port = _port,
                HostName = _me.Name,
                Version = _me.Version,
                Players = connected,
                MaxPlayers = Server.State.MaxPlayers,
                Mode = Server.State.Rules.Mode,
                InLobby = Server.State.Phase == RoomPhase.Lobby
            };
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            JoinResult result = Server.TryJoin(request.ClientNetworkId, JoinRequest.FromBytes(request.Payload), Now);
            response.Approved = result == JoinResult.Accepted;
            response.CreatePlayerObject = false;
            response.Reason = result.ToString();
        }

        private void OnConnected(ulong client)
        {
            if (Server != null)
            {
                // Lượt của chính chủ phòng được xử lý trong Host, sau khi đăng ký nhận gói.
                if (client != NetworkManager.ServerClientId) Server.OnConnected(client);
                return;
            }
            if (!_restarting) SetStatus(SessionStatus.Online);
        }

        private void OnDisconnected(ulong client)
        {
            if (Server != null)
            {
                if (client != NetworkManager.ServerClientId) Server.OnDisconnected(client, Now);
                return;
            }
            if (_restarting) return;
            OnConnectionFailed(_manager.DisconnectReason);
        }

        private void OnConnectionFailed(string reason)
        {
            if (Status == SessionStatus.Offline) return;
            if (_hostClosed)
            {
                EndLater(SessionEnd.HostClosed);
                return;
            }
            if (Enum.TryParse(reason, out JoinResult refused) && refused != JoinResult.Accepted)
            {
                EndLater(refused == JoinResult.RoomFull ? SessionEnd.RoomFull
                    : refused == JoinResult.InMatch ? SessionEnd.InMatch
                    : SessionEnd.WrongVersion);
                return;
            }
            if (Status != SessionStatus.Online) return;
            Client.OnConnectionLost();
            _retryAt = Now;
            _giveUpAt = Now + _settings.ReconnectSeconds;
            SetStatus(SessionStatus.Reconnecting);
        }

        // Đang ở giữa một lời gọi của gói mạng nên chưa được hủy nó; đợi tới LateUpdate.
        private SessionEnd? _pendingEnd;

        private void EndLater(SessionEnd reason) => _pendingEnd ??= reason;

        private void LateUpdate()
        {
            if (!_pendingEnd.HasValue) return;
            SessionEnd reason = _pendingEnd.Value;
            _pendingEnd = null;
            End(reason);
        }

        private void End(SessionEnd reason)
        {
            if (Status == SessionStatus.Online) Server?.Close();
            Release();
            SetStatus(SessionStatus.Offline);
            Ended?.Invoke(reason);
        }

        private void Release()
        {
            _pendingEnd = null;
            _advertiser?.Dispose();
            _advertiser = null;
            Server = null;
            Client = null;
            if (_manager == null) return;
            _manager.OnClientConnectedCallback -= OnConnected;
            _manager.OnClientDisconnectCallback -= OnDisconnected;
            // Cho gói báo đóng phòng kịp đi rồi mới hủy.
            _manager.Shutdown();
            Destroy(_manager.gameObject, 0.5f);
            _manager = null;
            _transport = null;
        }

        private void OnDestroy()
        {
            if (Status == SessionStatus.Online) Server?.Close();
            Status = SessionStatus.Offline;
            Release();
        }

        private void SetStatus(SessionStatus status)
        {
            if (Status == status) return;
            Status = status;
            StatusChanged?.Invoke();
        }

        // ---- Gói tin

        private void OnUpMessage(ulong sender, FastBufferReader reader)
        {
            if (Server == null) return;
            try
            {
                Server.OnMessage(sender, reader, Now);
            }
            catch (Exception e) when (RoomProtocol.IsBadPacket(e))
            {
                Debug.LogWarning($"[ARLT] Bỏ một gói hỏng từ máy {sender}: {e.Message}");
                if (sender != NetworkManager.ServerClientId) _manager.DisconnectClient(sender);
            }
        }

        private void OnDownMessage(ulong sender, FastBufferReader reader)
        {
            if (Client == null) return;
            try
            {
                Client.OnMessage(reader, Now);
            }
            catch (Exception e) when (RoomProtocol.IsBadPacket(e))
            {
                Debug.LogWarning($"[ARLT] Bỏ một gói hỏng từ chủ phòng: {e.Message}");
            }
        }

        private static NetworkDelivery Delivery(bool reliable) =>
            reliable ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.UnreliableSequenced;

        private sealed class ServerOutput : IServerOutput
        {
            private readonly NetSession _session;
            public ServerOutput(NetSession session) => _session = session;

            public void Send(ulong client, FastBufferWriter data, bool reliable)
            {
                if (client == NetworkManager.ServerClientId) ToSelf(data);
                else if (CanSend) _session._manager.CustomMessagingManager.SendNamedMessage(k_Down, client, data, Delivery(reliable));
            }

            // Mỗi lần gọi SendNamedMessage là một lần NGO cấp phát, nên gửi một lần cho cả danh sách.
            public void Broadcast(List<ulong> clients, FastBufferWriter data, bool reliable)
            {
                bool self = clients.Remove(NetworkManager.ServerClientId);
                if (clients.Count > 0 && CanSend)
                    _session._manager.CustomMessagingManager.SendNamedMessage(k_Down, clients, data, Delivery(reliable));
                // Sau cùng, vì xử lý gói này có thể khiến máy chủ gửi tiếp và dùng lại danh sách.
                if (self) ToSelf(data);
            }

            private bool CanSend
            {
                get
                {
                    NetworkManager manager = _session._manager;
                    return manager != null && manager.IsListening && manager.CustomMessagingManager != null;
                }
            }

            private void ToSelf(FastBufferWriter data)
            {
                using var reader = new FastBufferReader(data, Allocator.None);
                _session.OnDownMessage(NetworkManager.ServerClientId, reader);
            }

            public void Kick(ulong client) => _session._manager.DisconnectClient(client);
        }

        private sealed class ClientOutput : IClientOutput
        {
            private readonly NetSession _session;
            public ClientOutput(NetSession session) => _session = session;

            public void Send(FastBufferWriter data, bool reliable)
            {
                NetworkManager manager = _session._manager;
                if (_session.Status != SessionStatus.Online || manager == null || !manager.IsListening) return;
                if (_session.Server != null)
                {
                    using var reader = new FastBufferReader(data, Allocator.None);
                    _session.OnUpMessage(NetworkManager.ServerClientId, reader);
                    return;
                }
                manager.CustomMessagingManager.SendNamedMessage(
                    k_Up, NetworkManager.ServerClientId, data, Delivery(reliable));
            }
        }
    }
}
