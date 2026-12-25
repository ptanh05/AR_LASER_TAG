using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>File CSV ghi nối tiếp dùng cho các phép đo trong bản phát triển.</summary>
    internal sealed class CsvLogFile
    {
        private readonly string _filePath;
        private readonly string _header;

        internal CsvLogFile(string directory, string fileName, string header)
        {
            _filePath = Path.Combine(directory, fileName);
            _header = header;
            Debug.Log("[ARLT] Nhật ký đo: " + _filePath);
        }

        /// <summary>Ghi một dòng. Lỗi ghi file chỉ được cảnh báo, không làm hỏng ứng dụng.</summary>
        internal void Append(params string[] fields)
        {
            try
            {
                bool isNew = !File.Exists(_filePath);
                using (var writer = new StreamWriter(_filePath, append: true, encoding: new UTF8Encoding(false)))
                {
                    if (isNew) writer.WriteLine(_header);
                    writer.WriteLine(string.Join(",", Array.ConvertAll(fields, Quote)));
                }
                Debug.Log("[ARLT] Đã ghi kết quả đo vào " + _filePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ARLT] Không ghi được nhật ký đo: " + ex.Message);
            }
        }

        internal static string Number(float value) => value.ToString("G", CultureInfo.InvariantCulture);
        internal static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
        internal static string Time(DateTime value) => value.ToString("o", CultureInfo.InvariantCulture);

        // Bọc trong nháy kép nếu trường chứa dấu phẩy, nháy kép hoặc dòng mới.
        private static string Quote(string field)
        {
            if (string.IsNullOrEmpty(field)) return "";
            return field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0
                ? field
                : "\"" + field.Replace("\"", "\"\"") + "\"";
        }
    }
}
