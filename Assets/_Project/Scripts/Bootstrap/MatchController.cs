using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Nối một ván chơi với súng, mục tiêu và boss. Là nơi duy nhất đổi Time.timeScale, nên phải
    /// gọi Dispose để trả thời gian về bình thường khi đóng scene.
    /// </summary>
    public sealed class MatchController : IDisposable
    {
        private readonly PlayerWeapons _weapons;
        private readonly ArenaView _arena;
        private readonly BossEncounter _boss;
        private readonly MatchSettings _settings;
        private int _shownCountdown;
        private bool _bossCame;

        public MatchController(PlayerWeapons weapons, ArenaView arena, BossEncounter boss, MatchSettings settings)
        {
            _weapons = weapons;
            _arena = arena;
            _boss = boss;
            _settings = settings;
            _weapons.ShotFired += OnShotFired;
            _weapons.TargetHit += OnTargetHit;
            _arena.TargetKilled += OnTargetKilled;
            _boss.OrbDestroyed += OnTargetKilled;
            _boss.PlayerHit += OnPlayerHit;
            _boss.Defeated += OnBossDefeated;
        }

        /// <summary>Ván chưa kết thúc, kể cả khi đang tạm dừng hoặc đang chỉnh sân; null nếu không có.</summary>
        public PracticeMatch Current { get; private set; }

        public bool IsPaused { get; private set; }

        /// <summary>Số đếm ngược vừa đổi; 0 là lúc bắt đầu được bắn.</summary>
        public event Action<int> CountdownChanged;

        public event Action<PracticeMatch> Finished;

        public void Begin(MatchMode mode, IReadOnlyList<WeaponDefinition> loadout)
        {
            Abandon();
            Current = new PracticeMatch(mode, _settings);
            _weapons.Equip(loadout);
            _arena.RestoreTargets();
            _bossCame = false;
            Play();
        }

        /// <summary>Chơi tiếp ván đang dở, sau khi đếm ngược lại.</summary>
        public void Resume()
        {
            if (Current == null) throw new InvalidOperationException("Không có ván nào đang dở.");
            Current.RestartCountdown();
            Play();
        }

        /// <summary>Dừng hình tại chỗ; mục tiêu và đạn đứng yên.</summary>
        public void Pause()
        {
            if (Current == null || IsPaused) return;
            IsPaused = true;
            _weapons.Locked = true;
            Time.timeScale = 0f;
        }

        /// <summary>Cất súng để chỉnh sân nhưng giữ lại ván đang dở.</summary>
        public void Suspend()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            if (_weapons != null) _weapons.SetActive(false);
        }

        /// <summary>Bỏ ván đang dở, không ghi điểm.</summary>
        public void Abandon()
        {
            if (Current == null) return;
            Suspend();
            _boss.Stop();
            Current = null;
        }

        /// <summary>Gọi mỗi khung hình khi đang ở màn hình bắn.</summary>
        public void Tick(float deltaTime)
        {
            // Mất theo dõi thì người chơi không bắn được, nên đồng hồ cũng dừng.
            if (Current == null || IsPaused || !_weapons.CanAim) return;

            Current.Tick(deltaTime);
            _weapons.Locked = Current.Phase != MatchPhase.Playing;
            NotifyCountdown();
            if (Current.Phase == MatchPhase.Playing) TickTargets(deltaTime);
            if (Current.Phase != MatchPhase.Finished) return;

            PracticeMatch match = Current;
            Abandon();
            Finished?.Invoke(match);
        }

        public void Dispose()
        {
            Time.timeScale = 1f;
            if (_weapons == null) return;
            _weapons.ShotFired -= OnShotFired;
            _weapons.TargetHit -= OnTargetHit;
            if (_arena != null) _arena.TargetKilled -= OnTargetKilled;
            if (_boss == null) return;
            _boss.OrbDestroyed -= OnTargetKilled;
            _boss.PlayerHit -= OnPlayerHit;
            _boss.Defeated -= OnBossDefeated;
        }

        private void TickTargets(float deltaTime)
        {
            if (Current.Mode.HasBoss && !_bossCame && Current.TimeRemaining <= Current.Mode.BossSeconds)
            {
                _bossCame = true;
                _boss.Begin();
            }
            if (_boss.Brain != null) _boss.Tick(deltaTime);
            else _arena.Tick(deltaTime);
        }

        private void Play()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            _weapons.Locked = Current.Phase != MatchPhase.Playing;
            _weapons.SetActive(true);
            _shownCountdown = 0;
            NotifyCountdown();
        }

        private void NotifyCountdown()
        {
            if (Current.CountdownNumber == _shownCountdown) return;
            _shownCountdown = Current.CountdownNumber;
            CountdownChanged?.Invoke(_shownCountdown);
        }

        private void OnShotFired(WeaponDefinition weapon, Ray ray) => Current?.OnShot();

        private void OnTargetHit(HitSummary hit) => Current?.OnHit(hit.Damage);

        private void OnTargetKilled(int points) => Current?.OnKill(points);

        private void OnPlayerHit(int penalty) => Current?.OnPlayerHit(penalty);

        private void OnBossDefeated(int points, Vector3 position) => Current?.OnBossDefeated(points);
    }
}
