using System;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    public enum MatchPhase { Countdown, Playing, Finished }

    /// <summary>Đồng hồ và điểm của một ván luyện tập.</summary>
    public sealed class PracticeMatch
    {
        private readonly MatchSettings _settings;
        private float _countdown;
        private float _damage;
        private int _killPoints;
        private int _streak;
        private float _streakRemaining;

        public PracticeMatch(MatchMode mode, MatchSettings settings)
        {
            Mode = mode ?? throw new ArgumentNullException(nameof(mode));
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            Phase = MatchPhase.Playing;
            RestartCountdown();
        }

        public MatchMode Mode { get; }
        public MatchPhase Phase { get; private set; }

        /// <summary>Số giây đếm ngược còn lại, làm tròn lên; 0 khi không đếm.</summary>
        public int CountdownNumber => Phase == MatchPhase.Countdown ? Mathf.CeilToInt(_countdown) : 0;

        public float Elapsed { get; private set; }
        public float TimeRemaining => Mode.IsTimed ? Mathf.Max(Mode.DurationSeconds - Elapsed, 0f) : 0f;

        public int Score => Mathf.RoundToInt(_damage * _settings.PointsPerDamage) + _killPoints;
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public int Kills { get; private set; }
        public bool BossDefeated { get; private set; }

        /// <summary>Phần trăm phát trúng, từ 0 tới 1.</summary>
        public float Accuracy => ShotsFired > 0 ? Mathf.Clamp01((float)ShotsHit / ShotsFired) : 0f;

        /// <summary>Hệ số nhân của lần hạ gần nhất; về 1 khi hết chuỗi.</summary>
        public int Multiplier => Mathf.Clamp(_streak, 1, _settings.MaxMultiplier);

        /// <summary>Đếm ngược lại trước khi chơi tiếp; ván không giới hạn thời gian thì chơi ngay.</summary>
        public void RestartCountdown()
        {
            if (Phase == MatchPhase.Finished || !Mode.IsTimed || _settings.CountdownSeconds <= 0f) return;
            _countdown = _settings.CountdownSeconds;
            Phase = MatchPhase.Countdown;
        }

        public void Tick(float deltaTime)
        {
            if (Phase == MatchPhase.Countdown)
            {
                _countdown -= deltaTime;
                if (_countdown > 0f) return;
                deltaTime = -_countdown;
                Phase = MatchPhase.Playing;
            }
            if (Phase != MatchPhase.Playing) return;

            Elapsed += deltaTime;
            _streakRemaining -= deltaTime;
            if (_streakRemaining <= 0f) _streak = 0;

            if (!Mode.IsTimed || Elapsed < Mode.DurationSeconds) return;
            Elapsed = Mode.DurationSeconds;
            Phase = MatchPhase.Finished;
        }

        public void OnShot()
        {
            if (Phase == MatchPhase.Playing) ShotsFired++;
        }

        /// <summary>Một phát bắn vừa trúng; đạn nổ trúng nhiều mục tiêu vẫn là một phát.</summary>
        public void OnHit(float damage)
        {
            if (Phase != MatchPhase.Playing) return;
            ShotsHit++;
            _damage += damage;
        }

        /// <summary>Một mục tiêu vừa bị hạ. Điểm được nhân theo chuỗi hạ liên tiếp.</summary>
        public void OnKill(int points)
        {
            if (Phase != MatchPhase.Playing) return;
            Kills++;
            _streak++;
            _streakRemaining = _settings.StreakSeconds;
            _killPoints += points * Multiplier;
        }

        public void OnBossDefeated(int points)
        {
            if (Phase != MatchPhase.Playing) return;
            OnKill(points);
            BossDefeated = true;
        }

        /// <summary>Người chơi vừa trúng đạn: mất chuỗi và mất điểm, nhưng điểm không xuống dưới 0.</summary>
        public void OnPlayerHit(int penalty)
        {
            if (Phase != MatchPhase.Playing) return;
            _streak = 0;
            _killPoints -= Mathf.Min(penalty, Score);
        }
    }
}
