using System;
using System.IO;
using ARLaserTag.Utilities;
using UnityEngine;

namespace ARLaserTag.Player
{
    public enum LoadStatus
    {
        /// <summary>Chưa từng lưu trên máy này.</summary>
        New,
        Loaded,

        /// <summary>File hỏng; đã giữ lại một bản và bắt đầu lại từ đầu.</summary>
        Recovered,

        /// <summary>Hệ thống không cho đọc file; không ghi đè vì file có thể vẫn còn tốt.</summary>
        Unreadable
    }

    /// <summary>Đọc và ghi file lưu. Lỗi ổ đĩa được trả về chứ không ném ra ngoài.</summary>
    public sealed class SaveStore
    {
        public const string FileName = "player.json";

        private readonly string _path;
        private bool _writable = true;

        public SaveStore(string folder) => _path = Path.Combine(folder, FileName);

        /// <summary>Bản giữ lại khi file lưu bị hỏng.</summary>
        public string CorruptCopyPath => _path + ".corrupt";

        public PlayerData Load(out LoadStatus status)
        {
            status = LoadStatus.New;
            if (!File.Exists(_path)) return new PlayerData();
            try
            {
                PlayerData data = Parse(File.ReadAllText(_path));
                if (data != null)
                {
                    status = LoadStatus.Loaded;
                    return data;
                }
                File.Delete(CorruptCopyPath);
                File.Move(_path, CorruptCopyPath);
                status = LoadStatus.Recovered;
                Debug.LogWarning($"[ARLT] File lưu bị hỏng, đã chuyển sang {CorruptCopyPath}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _writable = false;
                status = LoadStatus.Unreadable;
                Debug.LogWarning($"[ARLT] Không đọc được file lưu: {e.Message}");
            }
            return new PlayerData();
        }

        public bool Save(PlayerData data)
        {
            if (!_writable) return false;
            try
            {
                SafeFile.Write(_path, JsonUtility.ToJson(data));
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[ARLT] Không ghi được file lưu: {e.Message}");
                return false;
            }
        }

        /// <summary>Xóa bản giữ lại của file hỏng, vì trong đó có thể còn tên và điểm cũ.</summary>
        public void DeleteCorruptCopy()
        {
            try
            {
                File.Delete(CorruptCopyPath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[ARLT] Không xóa được {CorruptCopyPath}: {e.Message}");
            }
        }

        private static PlayerData Parse(string json)
        {
            try
            {
                return JsonUtility.FromJson<PlayerData>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
