using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Một chế độ chơi. Tên và mô tả nằm trong file chữ, theo khóa mode.{Id}.</summary>
    [Serializable]
    public sealed class MatchMode
    {
        [Tooltip("Mã cố định, dùng để lưu điểm. Không đổi sau khi phát hành.")]
        [SerializeField] private string _id = "";
        [Tooltip("0 là không giới hạn: không đếm ngược, dùng mọi súng, không ghi điểm.")]
        [SerializeField, Min(0f)] private float _durationSeconds;

        public MatchMode(string id, float durationSeconds)
        {
            _id = id;
            _durationSeconds = durationSeconds;
        }

        public string Id => _id;
        public float DurationSeconds => _durationSeconds;
        public bool IsTimed => _durationSeconds > 0f;
    }

    /// <summary>Các chế độ luyện tập và cách tính điểm.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Cấu hình ván chơi", fileName = "MatchSettings")]
    public sealed class MatchSettings : ScriptableObject
    {
        [SerializeField] private MatchMode[] _modes =
        {
            new MatchMode("timed_60", 60f),
            new MatchMode("timed_120", 120f),
            new MatchMode("timed_180", 180f),
            new MatchMode("free", 0f)
        };
        [SerializeField, Min(0)] private int _defaultMode;
        [SerializeField, Min(0f)] private float _countdownSeconds = 3f;

        [Header("Điểm")]
        [SerializeField, Min(0f)] private float _pointsPerDamage = 1f;
        [SerializeField, Min(0)] private int _pointsPerKill = 100;
        [Tooltip("Hạ mục tiêu tiếp theo trong khoảng này thì điểm hạ được nhân lên.")]
        [SerializeField, Min(0f)] private float _streakSeconds = 4f;
        [SerializeField, Min(1)] private int _maxMultiplier = 3;

        public IReadOnlyList<MatchMode> Modes => _modes;
        public MatchMode DefaultMode => _modes[Mathf.Clamp(_defaultMode, 0, _modes.Length - 1)];
        public float CountdownSeconds => _countdownSeconds;
        public float PointsPerDamage => _pointsPerDamage;
        public int PointsPerKill => _pointsPerKill;
        public float StreakSeconds => _streakSeconds;
        public int MaxMultiplier => _maxMultiplier;

        /// <summary>Chế độ có mã đã cho, hoặc chế độ mặc định nếu không có.</summary>
        public MatchMode FindMode(string id)
        {
            foreach (MatchMode mode in _modes)
                if (mode.Id == id) return mode;
            return DefaultMode;
        }
    }
}
