using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ARLaserTag.Player
{
    /// <summary>Một nhiệm vụ của hôm nay và phần đã làm.</summary>
    public readonly struct QuestStatus
    {
        public QuestStatus(QuestDefinition quest, float amount, bool done)
        {
            Quest = quest;
            Amount = amount;
            Done = done;
        }

        public QuestDefinition Quest { get; }
        public float Amount { get; }
        public bool Done { get; }
    }

    /// <summary>
    /// Cộng kinh nghiệm, lên cấp và ba nhiệm vụ mỗi ngày. Giờ lấy từ điện thoại và số liệu nằm trong file lưu nên
    /// người chơi gian lận được; vì vậy ở đây chỉ có danh hiệu và màu khung, không có phần thưởng nào ảnh hưởng người khác.
    /// </summary>
    public sealed class PlayerProgress
    {
        // Cộng dồn số lẻ có thể ra 4,9999 phút thay vì 5.
        private const float k_Rounding = 0.01f;

        private readonly PlayerDataService _player;

        public PlayerProgress(PlayerDataService player, ProgressionSettings settings)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            Settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
        }

        public ProgressionSettings Settings { get; }
        public LevelState Level => Settings.LevelAt(_player.Progress.xp);

        /// <summary>Danh hiệu đang có; null nếu chưa mở cái nào.</summary>
        public LevelTitle Title => Settings.TitleAt(Level.Level);

        /// <param name="now">Giờ trên máy người chơi; ngày mới bắt đầu lúc nửa đêm.</param>
        public IReadOnlyList<QuestStatus> Today(DateTime now)
        {
            StartDay(now);
            return _player.Progress.quests
                .Select(q => new QuestStatus(Settings.FindQuest(q.id), q.amount, q.done)).ToList();
        }

        /// <summary>Gọi đúng một lần khi một ván kết thúc.</summary>
        public ProgressReport Record(in MatchActivity match, DateTime now)
        {
            StartDay(now);
            PlayerProgressData data = _player.Progress;
            LevelState before = Level;

            int earned = Settings.XpFor(match);
            int matchXp = Mathf.Min(earned, Mathf.Max(0, Settings.DailyMatchXp - data.matchXpToday));
            data.matchXpToday += matchXp;

            var completed = new List<QuestDefinition>();
            foreach (QuestProgress progress in data.quests)
            {
                if (progress.done) continue;
                QuestDefinition quest = Settings.FindQuest(progress.id);
                progress.amount = Advance(quest.Kind, progress.amount, match);
                if (progress.amount + k_Rounding < quest.Target) continue;
                progress.done = true;
                completed.Add(quest);
            }
            int questXp = completed.Count * Settings.QuestXp;
            data.xp += matchXp + questXp;
            _player.SaveProgress();

            return new ProgressReport(matchXp, questXp, matchXp < earned, before, Level, Title, completed);
        }

        private float Advance(QuestKind kind, float amount, in MatchActivity match) => kind switch
        {
            QuestKind.Hits => amount + match.Hits,
            QuestKind.Kills => amount + match.Kills,
            QuestKind.Matches => amount + 1,
            QuestKind.Minutes => amount + match.Seconds / 60f,
            QuestKind.Waves => Mathf.Max(amount, match.Waves),
            QuestKind.Orbs => amount + match.Orbs,
            QuestKind.Accuracy => match.Shots >= Settings.AccuracyMinShots
                ? Mathf.Max(amount, match.Accuracy * 100f) : amount,
            QuestKind.Boss => amount + (match.BossDefeated ? 1 : 0),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        // Bản mới có thể bỏ bớt nhiệm vụ, nên file lưu của bản cũ có nhiệm vụ lạ thì chọn lại.
        private void StartDay(DateTime now)
        {
            PlayerProgressData data = _player.Progress;
            int day = (int)(now.Ticks / TimeSpan.TicksPerDay);
            if (data.day == day && data.quests.Count == ProgressionSettings.QuestsPerDay
                && data.quests.All(q => Settings.FindQuest(q.id) != null)) return;

            if (data.day != day) data.matchXpToday = 0;
            data.day = day;
            data.quests = Pick(day).Select(q => new QuestProgress { id = q.Id }).ToList();
        }

        // Ba loại khác nhau. Cùng một ngày thì luôn ra cùng ba nhiệm vụ, nên xóa dữ liệu cũng không đổi được bộ khác.
        private IEnumerable<QuestDefinition> Pick(int day)
        {
            var random = new System.Random(day);
            return Settings.Quests.OrderBy(_ => random.Next())
                .GroupBy(q => q.Kind).Select(sameKind => sameKind.First())
                .Take(ProgressionSettings.QuestsPerDay);
        }
    }
}
