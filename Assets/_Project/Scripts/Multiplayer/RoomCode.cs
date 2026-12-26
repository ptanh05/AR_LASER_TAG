using System.Net;
using System.Text;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Mã phòng 7 ký tự chứa sẵn địa chỉ mạng của chủ phòng, nên không cần máy chủ tra cứu và vẫn dùng
    /// được khi bộ phát Wi-Fi chặn gói tin quảng bá. 32 bit địa chỉ, 3 bit còn lại để phát hiện gõ sai.
    /// </summary>
    public static class RoomCode
    {
        public const int Length = 7;

        // Bỏ I, L, O, U vì dễ đọc nhầm với 1, 0, V.
        private const string k_Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        private const uint k_CheckModulus = 7;

        public static string Encode(IPAddress address)
        {
            uint value = ToNumber(address);
            ulong bits = ((ulong)value << 3) | (value % k_CheckModulus);
            var code = new char[Length];
            for (int i = Length - 1; i >= 0; i--)
            {
                code[i] = k_Letters[(int)(bits & 31)];
                bits >>= 5;
            }
            return new string(code);
        }

        /// <summary>Đọc mã phòng, hoặc địa chỉ dạng 192.168.1.5 cho người rành mạng.</summary>
        public static bool TryDecode(string text, out IPAddress address)
        {
            address = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (text.IndexOf('.') >= 0)
            {
                return text.Trim().Split('.').Length == 4
                    && IPAddress.TryParse(text.Trim(), out address)
                    && address.GetAddressBytes().Length == 4;
            }

            ulong bits = 0;
            int count = 0;
            foreach (char raw in text)
            {
                if (raw == ' ' || raw == '-') continue;
                int digit = Digit(raw);
                if (digit < 0 || ++count > Length) return false;
                bits = (bits << 5) | (uint)digit;
            }
            if (count != Length) return false;

            uint value = (uint)(bits >> 3);
            if (value == 0 || value % k_CheckModulus != (bits & 7)) return false;
            address = new IPAddress(new[]
                { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value });
            return true;
        }

        /// <summary>Tách mã thành hai cụm cho dễ đọc to.</summary>
        public static string Pretty(string code) =>
            new StringBuilder(code).Insert(3, '-').ToString();

        private static int Digit(char c)
        {
            c = char.ToUpperInvariant(c);
            if (c == 'O') c = '0';
            if (c == 'I' || c == 'L') c = '1';
            return k_Letters.IndexOf(c);
        }

        private static uint ToNumber(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            if (bytes.Length != 4)
                throw new System.ArgumentException("Mã phòng chỉ chứa được địa chỉ IPv4.", nameof(address));
            return ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
        }
    }
}
