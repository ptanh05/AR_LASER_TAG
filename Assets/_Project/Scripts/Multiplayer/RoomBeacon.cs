using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Lời rao của một phòng trong mạng nội bộ.</summary>
    public sealed class RoomNotice
    {
        private static readonly byte[] k_Magic = { (byte)'A', (byte)'R', (byte)'L', (byte)'T' };

        public string HostName { get; internal set; } = "";
        public string Version { get; internal set; } = "";
        public int Port { get; internal set; }
        public int Players { get; internal set; }
        public int MaxPlayers { get; internal set; }
        public bool InLobby { get; internal set; }
        public RoomMode Mode { get; internal set; }

        /// <summary>Địa chỉ nơi gửi; lấy từ gói tin chứ không tin nội dung.</summary>
        public IPAddress Address { get; internal set; }
        internal double LastSeen { get; set; }

        internal byte[] ToBytes()
        {
            using var stream = new MemoryStream(128);
            using var writer = new BinaryWriter(stream, Encoding.UTF8);
            writer.Write(k_Magic);
            writer.Write(JoinRequest.Protocol);
            writer.Write((ushort)Port);
            writer.Write((byte)Players);
            writer.Write((byte)MaxPlayers);
            writer.Write(InLobby);
            writer.Write((byte)Mode);
            writer.Write(Version);
            writer.Write(HostName);
            writer.Flush();
            return stream.ToArray();
        }

        /// <summary>Đọc lời rao; null nếu là gói của phần mềm khác hoặc của giao thức khác.</summary>
        internal static RoomNotice FromBytes(byte[] bytes, int length)
        {
            try
            {
                using var stream = new MemoryStream(bytes, 0, length, false);
                using var reader = new BinaryReader(stream, Encoding.UTF8);
                foreach (byte expected in k_Magic)
                    if (reader.ReadByte() != expected) return null;
                if (reader.ReadByte() != JoinRequest.Protocol) return null;
                var notice = new RoomNotice
                {
                    Port = reader.ReadUInt16(),
                    Players = reader.ReadByte(),
                    MaxPlayers = reader.ReadByte(),
                    InLobby = reader.ReadBoolean(),
                    Mode = (RoomMode)reader.ReadByte(),
                    Version = reader.ReadString(),
                    HostName = Player.PlayerDataService.CleanName(reader.ReadString())
                };
                return Enum.IsDefined(typeof(RoomMode), notice.Mode) ? notice : null;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>Chủ phòng rao phòng đều đặn trong mạng nội bộ.</summary>
    internal sealed class RoomAdvertiser : IDisposable
    {
        private readonly Socket _socket;
        private readonly List<IPEndPoint> _targets = new List<IPEndPoint>();
        private readonly float _interval;
        private double _next;

        public RoomAdvertiser(int discoveryPort, float intervalSeconds, IReadOnlyList<IPAddress> targets = null)
        {
            _interval = intervalSeconds;
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)
            {
                EnableBroadcast = true,
                Blocking = false
            };
            if (targets == null)
            {
                // Có bộ phát chỉ chuyển địa chỉ quảng bá của mạng con, có bộ chỉ chuyển địa chỉ chung.
                var all = new List<IPAddress> { IPAddress.Broadcast };
                foreach (LocalNetwork.Entry entry in LocalNetwork.List())
                {
                    if (entry.Mask == null || entry.Mask.Equals(IPAddress.Any)) continue;
                    all.Add(LocalNetwork.BroadcastOf(entry.Address, entry.Mask));
                }
                targets = all;
            }
            foreach (IPAddress target in targets) _targets.Add(new IPEndPoint(target, discoveryPort));
        }

        public bool IsDue(double now) => now >= _next;

        public void Send(RoomNotice notice, double now)
        {
            _next = now + _interval;
            byte[] bytes = notice.ToBytes();
            foreach (IPEndPoint target in _targets)
            {
                try
                {
                    _socket.SendTo(bytes, target);
                }
                catch (SocketException)
                {
                    // Cổng mạng vừa tắt hoặc không cho quảng bá; người chơi vẫn vào được bằng mã phòng.
                }
            }
        }

        public void Dispose() => _socket.Dispose();
    }

    /// <summary>Nghe lời rao và giữ danh sách phòng đang mở gần đây.</summary>
    public sealed class RoomFinder : IDisposable
    {
        private readonly Socket _socket;
        private readonly AndroidMulticastLock _lock = new AndroidMulticastLock();
        private readonly List<RoomNotice> _rooms = new List<RoomNotice>();
        private readonly byte[] _buffer = new byte[1024];
        private readonly float _forgetSeconds;
        private EndPoint _sender = new IPEndPoint(IPAddress.Any, 0);

        public RoomFinder(int discoveryPort, float forgetSeconds)
        {
            _forgetSeconds = forgetSeconds;
            _socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
            try
            {
                _socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _socket.Bind(new IPEndPoint(IPAddress.Any, discoveryPort));
                Listening = true;
            }
            catch (SocketException)
            {
                // Phần mềm khác giữ cổng: danh sách để trống, vẫn vào được bằng mã phòng.
            }
        }

        public bool Listening { get; }
        public IReadOnlyList<RoomNotice> Rooms => _rooms;

        /// <summary>Nhận các lời rao mới; trả về true nếu danh sách thay đổi.</summary>
        public bool Tick(double now)
        {
            bool changed = _rooms.RemoveAll(r => now - r.LastSeen > _forgetSeconds) > 0;
            // Chặn số gói mỗi khung hình để máy khác không làm treo game bằng cách gửi dồn.
            for (int i = 0; Listening && i < 32; i++)
            {
                RoomNotice notice;
                try
                {
                    if (_socket.Available == 0) break;
                    int length = _socket.ReceiveFrom(_buffer, ref _sender);
                    notice = RoomNotice.FromBytes(_buffer, length);
                }
                catch (SocketException)
                {
                    continue;
                }
                if (notice == null) continue;
                notice.Address = ((IPEndPoint)_sender).Address;
                notice.LastSeen = now;
                changed |= Keep(notice);
            }
            return changed;
        }

        private bool Keep(RoomNotice notice)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                RoomNotice old = _rooms[i];
                if (!old.Address.Equals(notice.Address) || old.Port != notice.Port) continue;
                _rooms[i] = notice;
                return old.Players != notice.Players || old.InLobby != notice.InLobby || old.Mode != notice.Mode
                    || old.HostName != notice.HostName || old.Version != notice.Version;
            }
            if (_rooms.Count >= 16) return false;
            _rooms.Add(notice);
            return true;
        }

        public void Dispose()
        {
            _socket.Dispose();
            _lock.Dispose();
        }
    }
}
