using System;
using System.Collections.Generic;
using System.IO;
using ARLaserTag.Utilities;
using UnityEngine;

namespace ARLaserTag.Online
{
    /// <summary>Nội dung file online.json. Tên trường là tên trong file, không đổi sau khi phát hành.</summary>
    [Serializable]
    internal sealed class OnlineState
    {
        public string token = "";
        public string name = "";
        public bool deleting;
        public List<WaitingScore> waiting = new List<WaitingScore>();
    }

    /// <summary>Điểm chưa gửi được. Tên trường trùng với nội dung mà POST /scores nhận.</summary>
    [Serializable]
    internal sealed class WaitingScore
    {
        public string matchId = "";
        public string mode = "";
        public int score;
        public int shots;
        public int hits;
        public int kills;
        public bool bossDefeated;
    }

    /// <summary>Lưu khóa người chơi và các điểm chờ gửi, tách khỏi hồ sơ để không vào bản sao lưu của Android.</summary>
    public sealed class OnlineStore
    {
        public const string FileName = "online.json";

        private const int k_TokenLength = 43;

        private readonly string _path;

        public OnlineStore(string folder) => _path = Path.Combine(folder, FileName);

        /// <summary>Thư mục riêng của ứng dụng mà Android không bao giờ sao lưu.</summary>
        public static string DefaultFolder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var folder = activity.Call<AndroidJavaObject>("getNoBackupFilesDir"))
                return folder.Call<string>("getAbsolutePath");
#else
            return Application.persistentDataPath;
#endif
        }

        internal static bool IsToken(string text)
        {
            if (text == null || text.Length != k_TokenLength) return false;
            foreach (char c in text)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false;
            return true;
        }

        internal OnlineState Load()
        {
            OnlineState state = null;
            try
            {
                if (File.Exists(_path)) state = JsonUtility.FromJson<OnlineState>(File.ReadAllText(_path));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning($"[ARLT] Không đọc được dữ liệu bảng xếp hạng: {e.Message}");
            }
            state ??= new OnlineState();
            if (!IsToken(state.token)) state.token = "";
            state.name ??= "";
            state.waiting ??= new List<WaitingScore>();
            state.waiting.RemoveAll(s => s == null || string.IsNullOrEmpty(s.mode) || s.score <= 0);
            return state;
        }

        internal void Save(OnlineState state)
        {
            try
            {
                SafeFile.Write(_path, JsonUtility.ToJson(state));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[ARLT] Không ghi được dữ liệu bảng xếp hạng: {e.Message}");
            }
        }
    }
}
