using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Player
{
    public enum QuestKind
    {
        Hits,
        Kills,
        Matches,
        Minutes,

        /// <summary>Số đợt trong một ván, không cộng dồn.</summary>
        Waves,
        Orbs,

        /// <summary>Phần trăm bắn trúng trong một ván, không cộng dồn.</summary>
        Accuracy,
        Boss
    }

    [Serializable]
    public sealed class QuestDefinition
    {
        [Tooltip("Được ghi trong file lưu của người chơi, không đổi sau khi phát hành.")]
        [SerializeField] private string _id;
        [SerializeField] private QuestKind _kind;
        [SerializeField, Min(1)] private int _target;

        public QuestDefinition(string id, QuestKind kind, int target)
        {
            _id = id;
            _kind = kind;
            _target = target;
        }

        public string Id => _id;
        public QuestKind Kind => _kind;
        public int Target => _target;
    }

    /// <summary>Danh hiệu và màu khung ảnh đại diện, mở khi lên đủ cấp.</summary>
    [Serializable]
    public sealed class LevelTitle
    {
        [SerializeField, Min(1)] private int _level;
        [SerializeField] private string _name;
        [SerializeField] private Color _color;

        public LevelTitle(int level, string name, Color color)
        {
            _level = level;
            _name = name;
            _color = color;
        }

        public int Level => _level;
        public string Name => _name;
        public Color Color => _color;
    }

    /// <summary>Đang ở cấp nào và còn bao xa tới cấp sau.</summary>
    public readonly struct LevelState
    {
        public LevelState(int level, int xp, int nextXp)
        {
            Level = level;
            Xp = xp;
            NextXp = nextXp;
        }

        public int Level { get; }

        /// <summary>Kinh nghiệm đã có kể từ khi lên cấp này.</summary>
        public int Xp { get; }

        /// <summary>Kinh nghiệm cần để lên cấp sau; 0 khi đã ở cấp cao nhất.</summary>
        public int NextXp { get; }

        public bool IsMax => NextXp == 0;
        public float Ratio => IsMax ? 1f : (float)Xp / NextXp;
    }

    /// <summary>
    /// Cấp độ, danh hiệu và nhiệm vụ hằng ngày. Tất cả chỉ để trang trí: không mở súng, không làm ai mạnh hơn,
    /// vì số liệu nằm trên máy người chơi.
    /// </summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Cấp độ và nhiệm vụ", fileName = "ProgressionSettings")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        public const int QuestsPerDay = 3;

        [Header("Cấp")]
        [SerializeField, Min(1)] private int _maxLevel = 20;
        [SerializeField, Min(1)] private int _firstLevelXp = 100;
        [SerializeField, Min(0)] private int _extraXpPerLevel = 50;
        [Tooltip("Xếp theo cấp tăng dần.")]
        [SerializeField] private LevelTitle[] _titles =
        {
            new LevelTitle(2, "Tân Binh", new Color(0.87f, 0.56f, 0.32f)),
            new LevelTitle(5, "Xạ Thủ", new Color(0.8f, 0.86f, 0.92f)),
            new LevelTitle(10, "Thợ Săn", new Color(1f, 0.8f, 0.2f)),
            new LevelTitle(15, "Siêu Sao", new Color(0.3f, 1f, 0.75f)),
            new LevelTitle(20, "Huyền Thoại", new Color(0.78f, 0.45f, 1f))
        };

        [Header("Kinh nghiệm mỗi ván")]
        [SerializeField, Min(0)] private int _xpPerMinute = 15;
        [Tooltip("Ván dài hơn thì phần dư không được tính thêm.")]
        [SerializeField, Min(0)] private int _minutesCounted = 5;
        [SerializeField, Min(0)] private int _xpPerKill = 1;
        [SerializeField, Min(0)] private int _killsCounted = 30;
        [SerializeField, Min(0)] private int _xpPerWave = 5;
        [SerializeField, Min(0)] private int _wavesCounted = 10;
        [SerializeField, Min(0)] private int _xpForWin = 10;
        [Tooltip("Tổng kinh nghiệm từ các ván trong một ngày. Nhiệm vụ không tính vào đây.")]
        [SerializeField, Min(0)] private int _dailyMatchXp = 200;

        [Header("Nhiệm vụ")]
        [SerializeField, Min(0)] private int _questXp = 50;
        [Tooltip("Ván bắn ít phát hơn thì không xét nhiệm vụ bắn chính xác.")]
        [SerializeField, Min(1)] private int _accuracyMinShots = 20;
        [SerializeField] private QuestDefinition[] _quests =
        {
            new QuestDefinition("hits_40", QuestKind.Hits, 40),
            new QuestDefinition("hits_80", QuestKind.Hits, 80),
            new QuestDefinition("kills_10", QuestKind.Kills, 10),
            new QuestDefinition("kills_20", QuestKind.Kills, 20),
            new QuestDefinition("matches_2", QuestKind.Matches, 2),
            new QuestDefinition("matches_3", QuestKind.Matches, 3),
            new QuestDefinition("minutes_5", QuestKind.Minutes, 5),
            new QuestDefinition("minutes_10", QuestKind.Minutes, 10),
            new QuestDefinition("waves_3", QuestKind.Waves, 3),
            new QuestDefinition("waves_5", QuestKind.Waves, 5),
            new QuestDefinition("orbs_3", QuestKind.Orbs, 3),
            new QuestDefinition("orbs_6", QuestKind.Orbs, 6),
            new QuestDefinition("accuracy_50", QuestKind.Accuracy, 50),
            new QuestDefinition("boss_1", QuestKind.Boss, 1)
        };

        public int DailyMatchXp => _dailyMatchXp;
        public int QuestXp => _questXp;
        public int AccuracyMinShots => _accuracyMinShots;
        public IReadOnlyList<LevelTitle> Titles => _titles;
        public IReadOnlyList<QuestDefinition> Quests => _quests;

        public LevelState LevelAt(int totalXp)
        {
            int level = 1, xp = totalXp;
            while (level < _maxLevel && xp >= XpToLeave(level)) xp -= XpToLeave(level++);
            return new LevelState(level, xp, level < _maxLevel ? XpToLeave(level) : 0);
        }

        private int XpToLeave(int level) => _firstLevelXp + (level - 1) * _extraXpPerLevel;

        /// <summary>Danh hiệu cao nhất đã mở; null nếu chưa có.</summary>
        public LevelTitle TitleAt(int level) => Array.FindLast(_titles, t => t.Level <= level);

        /// <summary>Null nếu bản game này không còn nhiệm vụ đó.</summary>
        public QuestDefinition FindQuest(string id) => Array.Find(_quests, q => q.Id == id);

        public int XpFor(in MatchActivity match) => Mathf.RoundToInt(
            _xpPerMinute * Mathf.Min(match.Seconds / 60f, _minutesCounted)
            + _xpPerKill * Mathf.Min(match.Kills, _killsCounted)
            + _xpPerWave * Mathf.Min(match.Waves, _wavesCounted)
            + (match.Won ? _xpForWin : 0));
    }
}
