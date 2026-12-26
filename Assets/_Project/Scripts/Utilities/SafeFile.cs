using System.IO;

namespace ARLaserTag.Utilities
{
    public static class SafeFile
    {
        /// <summary>Ghi ra file tạm rồi mới thay file cũ, để mất điện giữa chừng không làm hỏng dữ liệu.</summary>
        public static void Write(string path, string text)
        {
            string temporary = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temporary, text);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
