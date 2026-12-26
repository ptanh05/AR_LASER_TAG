using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Địa chỉ của máy trong mạng nội bộ.</summary>
    public static class LocalNetwork
    {
        /// <summary>Một địa chỉ IPv4 đang dùng trên máy.</summary>
        public readonly struct Entry
        {
            public Entry(string name, IPAddress address, IPAddress mask)
            {
                Name = name ?? "";
                Address = address;
                Mask = mask;
            }

            public string Name { get; }
            public IPAddress Address { get; }
            public IPAddress Mask { get; }
        }

        // Tên cổng mạng Wi-Fi và điểm phát sóng trên Android; các máy cùng phòng nối qua đây.
        private static readonly string[] k_WirelessNames = { "wlan", "swlan", "ap", "wi-fi", "wifi", "wl" };

        // Mạng di động, VPN và mạng ảo: điện thoại khác không tới được.
        private static readonly string[] k_UnreachableNames =
            { "rmnet", "ccmni", "tun", "ppp", "dummy", "vethernet", "docker", "veth", "p2p", "virtual", "vmware", "utun" };

        /// <summary>Địa chỉ mà máy khác cùng Wi-Fi nối tới được; null nếu máy không vào mạng nào.</summary>
        public static IPAddress FindAddress() => Pick(List()) ?? AskRouting();

        public static IPAddress Pick(IReadOnlyList<Entry> entries)
        {
            IPAddress best = null;
            int bestScore = 0;
            foreach (Entry entry in entries)
            {
                int score = Score(entry);
                if (score <= bestScore) continue;
                best = entry.Address;
                bestScore = score;
            }
            return best;
        }

        /// <summary>
        /// Máy kia nằm trong mạng nội bộ. Mã phòng gõ nhầm có thể trỏ ra internet, mà trò chơi cam kết không gửi gì ra đó.
        /// Vài trường học cấp địa chỉ công cộng cho Wi-Fi, nên địa chỉ cùng nửa đầu với máy này cũng được nhận.
        /// </summary>
        public static bool IsNearby(IPAddress other, IPAddress mine)
        {
            byte[] b = other.GetAddressBytes();
            if (IsPrivate(b) || b[0] == 127) return true;
            byte[] m = mine?.GetAddressBytes();
            return m != null && m[0] == b[0] && m[1] == b[1];
        }

        private static bool IsPrivate(byte[] b) =>
            b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] < 32) || (b[0] == 192 && b[1] == 168)
            || (b[0] == 169 && b[1] == 254) || (b[0] == 100 && b[1] >= 64 && b[1] < 128);

        /// <summary>Địa chỉ quảng bá của một mạng con.</summary>
        public static IPAddress BroadcastOf(IPAddress address, IPAddress mask)
        {
            byte[] a = address.GetAddressBytes();
            byte[] m = mask.GetAddressBytes();
            for (int i = 0; i < 4; i++) a[i] = (byte)(a[i] | ~m[i]);
            return new IPAddress(a);
        }

        public static List<Entry> List()
        {
            var entries = new List<Entry>();
            try
            {
                foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus == OperationalStatus.Down) continue;
                    if (network.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (UnicastIPAddressInformation info in network.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        entries.Add(new Entry(network.Name + " " + network.Description, info.Address, info.IPv4Mask));
                    }
                }
            }
            catch (Exception e) when (e is NetworkInformationException || e is NotImplementedException
                || e is NotSupportedException || e is UnauthorizedAccessException)
            {
                // Có máy Android không cho liệt kê; khi đó hỏi bảng định tuyến.
            }
            return entries;
        }

        private static int Score(in Entry entry)
        {
            byte[] b = entry.Address.GetAddressBytes();
            if (b[0] == 127 || b[0] == 0 || (b[0] == 169 && b[1] == 254)) return 0;
            string name = entry.Name.ToLowerInvariant();
            foreach (string part in k_UnreachableNames)
                if (name.Contains(part)) return 0;
            int score = IsPrivate(b) ? 10 : 1;
            foreach (string part in k_WirelessNames)
            {
                if (!name.StartsWith(part, StringComparison.Ordinal)) continue;
                score += 5;
                break;
            }
            return score;
        }

        /// <summary>Hỏi hệ điều hành sẽ dùng địa chỉ nào để đi ra ngoài. "Kết nối" UDP không gửi gói nào.</summary>
        private static IPAddress AskRouting()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect(new IPAddress(new byte[] { 192, 168, 0, 1 }), 9);
                IPAddress address = ((IPEndPoint)socket.LocalEndPoint).Address;
                return IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) ? null : address;
            }
            catch (SocketException)
            {
                return null;
            }
        }
    }
}
