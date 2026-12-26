using System.Collections.Generic;

namespace ARLaserTag.Player
{
    /// <summary>Một ván đã cộng được những gì, để màn hình kết quả kể lại.</summary>
    public sealed class ProgressReport
    {
        public ProgressReport(int matchXp, int questXp, bool capped, LevelState before, LevelState after,
            LevelTitle title, IReadOnlyList<QuestDefinition> completed)
        {
            MatchXp = matchXp;
            QuestXp = questXp;
            Capped = capped;
            Before = before;
            After = after;
            Title = title;
            Completed = completed;
        }

        public int MatchXp { get; }
        public int QuestXp { get; }
        public int Xp => MatchXp + QuestXp;

        /// <summary>Đã nhận đủ kinh nghiệm từ các ván trong ngày nên ván này bị cắt bớt.</summary>
        public bool Capped { get; }

        public LevelState Before { get; }
        public LevelState After { get; }
        public bool LeveledUp => After.Level > Before.Level;

        /// <summary>Danh hiệu sau ván này; null nếu chưa có.</summary>
        public LevelTitle Title { get; }
        public bool TitleIsNew => Title != null && Title.Level > Before.Level;

        /// <summary>Các nhiệm vụ xong trong ván này.</summary>
        public IReadOnlyList<QuestDefinition> Completed { get; }
    }
}
