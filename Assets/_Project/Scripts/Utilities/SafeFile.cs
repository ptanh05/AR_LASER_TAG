using System.IO;
using System.Text;

namespace ARLaserTag.Utilities
{
    public static class SafeFile
    {
        /// <summary>Ghi ra file tạm rồi mới thay file cũ, để mất điện giữa chừng không làm hỏng dữ liệu.</summary>
        public static void Write(string path, string text)
        {
            string temporary = path + ".tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
                // Thiếu bước này thì máy tắt nguồn ngay sau khi lưu sẽ để lại file rỗng, dù đã đổi tên xong.
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
