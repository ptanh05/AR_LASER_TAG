using System;
using Unity.Collections;
using Unity.Netcode;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Những gì một máy gửi khi xin vào phòng.</summary>
    public sealed class JoinRequest
    {
        /// <summary>Tăng khi đổi định dạng gói tin.</summary>
        internal const byte Protocol = 2;

        public JoinRequest(string version, Guid token, string name, int avatar, int primary, int secondary)
        {
            Version = version ?? "";
            Token = token;
            Name = name ?? "";
            Avatar = avatar;
            Primary = primary;
            Secondary = secondary;
        }

        /// <summary>Hai máy phải cùng bản game, vì thông số súng nằm trong bản cài.</summary>
        public string Version { get; }

        /// <summary>Số ngẫu nhiên của lần mở game này, để nhận lại chỗ cũ khi rớt mạng. Không lưu, không gửi cho khách khác.</summary>
        public Guid Token { get; }
        public string Name { get; }
        public int Avatar { get; }
        public int Primary { get; }
        public int Secondary { get; }

        internal byte[] ToBytes()
        {
            using var writer = new FastBufferWriter(256, Allocator.Temp, 1024);
            writer.WriteValueSafe(Protocol);
            writer.WriteValueSafe(Version);
            writer.WriteBytesSafe(Token.ToByteArray());
            writer.WriteValueSafe(Name);
            writer.WriteValueSafe((byte)Avatar);
            writer.WriteValueSafe((byte)Primary);
            writer.WriteValueSafe((byte)Secondary);
            return writer.ToArray();
        }

        /// <summary>Đọc lời xin vào phòng; trả về null nếu gói hỏng hoặc khác định dạng.</summary>
        internal static JoinRequest FromBytes(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0 || bytes.Length > 1024) return null;
            using var reader = new FastBufferReader(bytes, Allocator.Temp);
            try
            {
                reader.ReadValueSafe(out byte protocol);
                if (protocol != Protocol) return null;
                reader.ReadValueSafe(out string version);
                var token = new byte[16];
                reader.ReadBytesSafe(ref token, 16);
                reader.ReadValueSafe(out string name);
                reader.ReadValueSafe(out byte avatar);
                reader.ReadValueSafe(out byte primary);
                reader.ReadValueSafe(out byte secondary);
                return new JoinRequest(version, new Guid(token), name, avatar, primary, secondary);
            }
            catch (Exception e) when (RoomProtocol.IsBadPacket(e))
            {
                return null;
            }
        }
    }

    public enum JoinResult
    {
        Accepted,
        WrongVersion,
        RoomFull,
        InMatch
    }
}
