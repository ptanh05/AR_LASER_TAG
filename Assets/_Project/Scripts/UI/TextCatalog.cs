using System;
using System.Collections.Generic;
using System.Globalization;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Chữ trên giao diện của một ngôn ngữ, đọc từ file "khóa = chữ".
    /// Thêm ngôn ngữ mới là thêm một file cùng bộ khóa, không phải sửa code.
    /// </summary>
    public sealed class TextCatalog
    {
        /// <summary>Cách viết số trên giao diện, giống nhau trên mọi máy bất kể ngôn ngữ hệ thống.</summary>
        public static readonly NumberFormatInfo Numbers = new NumberFormatInfo
        {
            NumberDecimalSeparator = ",",
            NumberGroupSeparator = "."
        };

        // TextMeshPro được phép xuống dòng sau dấu gạch nối, làm "Wi-Fi" bị cắt đôi.
        private const string k_WholeWifi = "<nobr>Wi-Fi</nobr>";

        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        /// <exception cref="FormatException">Một dòng sai cú pháp hoặc một khóa bị lặp.</exception>
        public TextCatalog(string source)
        {
            string[] lines = source.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int equals = line.IndexOf('=');
                if (equals <= 0) throw new FormatException($"Dòng {i + 1} của file chữ thiếu dấu '='.");
                string key = line.Substring(0, equals).TrimEnd();
                if (_texts.ContainsKey(key)) throw new FormatException($"Khóa '{key}' bị lặp ở dòng {i + 1}.");
                _texts.Add(key, line.Substring(equals + 1).TrimStart().Replace("\\n", "\n")
                    .Replace("Wi-Fi", k_WholeWifi));
            }
        }

        public IReadOnlyDictionary<string, string> All => _texts;

        /// <summary>Chữ của một khóa. Thiếu khóa thì hiện tên khóa để dễ phát hiện khi thử.</summary>
        public string Get(string key) => _texts.TryGetValue(key, out string text) ? text : $"[{key}]";

        public string Format(string key, params object[] values) => string.Format(Numbers, Get(key), values);

        /// <summary>Thời gian dạng phút:giây.</summary>
        public static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}
