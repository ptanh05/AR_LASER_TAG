using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Trạm chuyển tiếp UDP nằm giữa khách và chủ phòng, làm trễ và làm mất gói tin như Wi-Fi xấu.
    /// Gói mạng của Unity không còn bộ giả lập kèm theo nên phải tự làm.
    /// </summary>
    internal sealed class SlowNetwork : MonoBehaviour
    {
        private sealed class Packet
        {
            public double Due;
            public Socket Via;
            public EndPoint To;
            public byte[] Data;
        }

        private readonly Dictionary<EndPoint, Socket> _guests = new Dictionary<EndPoint, Socket>();
        private readonly List<Packet> _waiting = new List<Packet>();
        private readonly byte[] _buffer = new byte[2048];
        private readonly System.Random _random = new System.Random(7);
        private Socket _front;
        private EndPoint _host;

        /// <summary>Độ trễ một chiều, tính bằng giây.</summary>
        public float Delay { get; set; }
        public float Jitter { get; set; }
        public float Loss { get; set; }

        /// <summary>Đứt hẳn: mọi gói đều mất.</summary>
        public bool IsCut { get; set; }

        /// <summary>Số lời đáp đầu tiên của chủ phòng bị mất.</summary>
        public int LoseReplies { get; set; }

        public int Port { get; private set; }
        public int Dropped { get; private set; }
        public int Passed { get; private set; }

        public static SlowNetwork Create(int hostPort)
        {
            var network = new GameObject("SlowNetwork").AddComponent<SlowNetwork>();
            network._front = Open();
            network._host = new IPEndPoint(IPAddress.Loopback, hostPort);
            network.Port = ((IPEndPoint)network._front.LocalEndPoint).Port;
            return network;
        }

        /// <summary>Một cổng UDP đang rảnh trên máy này.</summary>
        public static int FreePort()
        {
            using Socket socket = Open();
            return ((IPEndPoint)socket.LocalEndPoint).Port;
        }

        private static Socket Open()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return socket;
        }

        private void Update()
        {
            Receive(_front, null);
            foreach (KeyValuePair<EndPoint, Socket> guest in _guests) Receive(guest.Value, guest.Key);

            double now = NetSession.Now;
            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                Packet packet = _waiting[i];
                if (packet.Due > now) continue;
                _waiting.RemoveAt(i);
                packet.Via.SendTo(packet.Data, packet.To);
            }
        }

        // guest null: gói từ khách gửi lên; khác null: gói từ chủ phòng gửi xuống khách đó.
        private void Receive(Socket socket, EndPoint guest)
        {
            while (true)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                int size;
                try
                {
                    if (socket.Available == 0) return;
                    size = socket.ReceiveFrom(_buffer, ref from);
                }
                catch (SocketException)
                {
                    // Windows báo lỗi ở lần nhận kế tiếp khi máy kia đã đóng cổng.
                    return;
                }

                bool lostReply = guest != null && LoseReplies > 0;
                if (lostReply) LoseReplies--;
                if (lostReply || IsCut || _random.NextDouble() < Loss)
                {
                    Dropped++;
                    continue;
                }
                Passed++;
                var data = new byte[size];
                Array.Copy(_buffer, data, size);
                double due = NetSession.Now + Delay + _random.NextDouble() * Jitter;
                if (guest != null)
                {
                    _waiting.Add(new Packet { Due = due, Via = _front, To = guest, Data = data });
                    continue;
                }
                if (!_guests.TryGetValue(from, out Socket up))
                {
                    up = Open();
                    _guests.Add(from, up);
                    _waiting.Add(new Packet { Due = due, Via = up, To = _host, Data = data });
                    // Danh sách khách vừa đổi; gói còn lại được đọc ở khung hình sau.
                    return;
                }
                _waiting.Add(new Packet { Due = due, Via = up, To = _host, Data = data });
            }
        }

        private void OnDestroy()
        {
            _front?.Dispose();
            foreach (Socket socket in _guests.Values) socket.Dispose();
        }
    }

    /// <summary>Một người chơi không có màn hình: dùng đúng phiên mạng của game và tự gửi vị trí.</summary>
    internal sealed class TestPlayer : MonoBehaviour
    {
        public readonly List<PlayerHit> Hits = new List<PlayerHit>();
        public readonly List<ShotSeen> Shots = new List<ShotSeen>();
        public readonly Guid Token = Guid.NewGuid();

        public NetSession Session { get; private set; }
        public SessionEnd? Ended { get; private set; }
        public Pose Pose { get; set; } = new Pose(new Vector3(0f, 1.5f, 0f), Quaternion.identity);
        public RoomClient Client => Session.Client;
        public RoomPlayer Me => Client?.Me;
        public bool IsIn => Session.Status == SessionStatus.Online && Me != null;

        public static TestPlayer Create(string name, MultiplayerSettings settings, WeaponSettings weapons)
        {
            var player = new GameObject(name).AddComponent<TestPlayer>();
            player.Session = player.gameObject.AddComponent<NetSession>();
            player.Session.Setup(settings, weapons);
            player.Session.Ended += reason => player.Ended = reason;
            return player;
        }

        public JoinRequest Request(string version, int primary = 0, int secondary = 1) =>
            new JoinRequest(version, Token, name, 1, primary, secondary);

        public void Join(int port, string version, int primary = 0, int secondary = 1)
        {
            Ended = null;
            Session.Join(Request(version, primary, secondary), IPAddress.Loopback, port);
            Listen();
        }

        public bool Host(int port, string version, RoomRules rules, ArenaSize? arena = null)
        {
            Ended = null;
            bool opened = Session.Host(Request(version), rules, arena ?? new ArenaSize(4f, 5f), true, port);
            if (opened) Listen();
            return opened;
        }

        /// <summary>Bắn từ chỗ đang đứng vào một điểm trong sân.</summary>
        public void ShootAt(Vector3 point, int weapon = 0) =>
            Client.SendShot(weapon, Pose.position, (point - Pose.position).normalized, NetSession.Now);

        private void Listen()
        {
            Client.HitConfirmed += Hits.Add;
            Client.ShotFired += Shots.Add;
        }

        private void Update()
        {
            if (IsIn) Client.SendPose(Pose, true, NetSession.Now);
        }
    }
}
