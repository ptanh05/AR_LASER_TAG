using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>
    /// Trận đánh boss trong sân: đặt boss, thả cầu năng lượng và báo kết quả. Chỉ chạy theo nhịp của ván,
    /// nên tạm dừng, đếm ngược hay mất theo dõi đều làm boss đứng yên.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossEncounter : MonoBehaviour
    {
        [SerializeField] private BossSettings _settings;
        [SerializeField] private ArenaView _arena;
        [SerializeField] private BossTarget _bossPrefab;
        [SerializeField] private BossOrb _orbPrefab;

        private readonly List<BossOrb> _orbs = new List<BossOrb>();
        private Transform _player;
        private BossTarget _boss;
        private BossPhase _shownPhase;

        /// <summary>Trạng thái của boss; null khi không có boss trong sân.</summary>
        public BossBrain Brain { get; private set; }

        public BossTarget Boss => _boss;
        public IReadOnlyList<BossOrb> Orbs => _orbs;

        public event Action Arrived;
        public event Action<BossPhase> PhaseChanged;

        /// <summary>Boss vừa bắn, kèm vị trí đầu nòng trong tọa độ thế giới.</summary>
        public event Action<Vector3> Fired;

        /// <summary>Một quả cầu vừa bị bắn vỡ, kèm số điểm.</summary>
        public event Action<int> OrbDestroyed;

        /// <summary>Một quả cầu vừa chạm tới người chơi, kèm số điểm bị trừ.</summary>
        public event Action<int> PlayerHit;

        /// <summary>Boss vừa bị hạ, kèm số điểm và vị trí trong tọa độ thế giới.</summary>
        public event Action<int, Vector3> Defeated;

        /// <summary>Gọi một lần, sau khi ArenaView đã được thiết lập.</summary>
        public void Setup(Transform player)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));

            // Tạo sẵn mọi thứ để boss xuất hiện mà không giật hình.
            _boss = Instantiate(_bossPrefab, _arena.TargetsRoot);
            _boss.Defeated += OnBossDefeated;
            _boss.Hide();
            for (int i = 0; i < _settings.MaxOrbs; i++)
            {
                BossOrb orb = Instantiate(_orbPrefab, _arena.TargetsRoot);
                orb.Destroyed += _ => OrbDestroyed?.Invoke(_settings.OrbPoints);
                orb.Hide();
                _orbs.Add(orb);
            }
        }

        public void Begin()
        {
            Stop();
            Brain = new BossBrain(_settings);
            _shownPhase = Brain.Phase;
            _arena.SetTargetsWithdrawn(true);
            _boss.Begin(Brain);
            PlaceBoss(0f);
            Arrived?.Invoke();
        }

        /// <summary>Dọn boss và trả lại các mục tiêu thường.</summary>
        public void Stop()
        {
            if (Brain == null) return;
            Brain = null;
            // Có thể được gọi khi scene đang đóng.
            if (_boss != null) _boss.Hide();
            foreach (BossOrb orb in _orbs)
                if (orb != null) orb.Hide();
            if (_arena != null) _arena.SetTargetsWithdrawn(false);
        }

        public void Tick(float deltaTime)
        {
            if (Brain == null) return;

            bool fires = Brain.Tick(deltaTime);
            PlaceBoss(deltaTime);
            if (Brain.Phase != _shownPhase)
            {
                _shownPhase = Brain.Phase;
                PhaseChanged?.Invoke(_shownPhase);
            }
            MoveOrbs(deltaTime);
            if (fires) Fire();
        }

        private Vector3 PlayerInArena => _arena.ArenaRoot.InverseTransformPoint(_player.position);

        private void PlaceBoss(float deltaTime)
        {
            TargetLayout.Spot spot = _settings.Motion.At(_settings.Spot, Brain.FightSeconds);
            Vector3 position = _arena.Place(spot).Position;
            position.y += _settings.EnterHeightMeters * (1f - Mathf.SmoothStep(0f, 1f, Brain.EnterProgress));
            Vector3 toPlayer = PlayerInArena - position;
            _boss.Show(position, Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg, deltaTime);
        }

        private void MoveOrbs(float deltaTime)
        {
            Vector3 player = PlayerInArena;
            foreach (BossOrb orb in _orbs)
            {
                if (!orb.IsFlying || !orb.Fly(player, _settings.OrbSpeed * deltaTime, _settings.OrbReachMeters)) continue;
                orb.Hide();
                PlayerHit?.Invoke(_settings.OrbPenalty);
            }
        }

        private void Fire()
        {
            foreach (BossOrb orb in _orbs)
            {
                if (orb.IsFlying) continue;
                Vector3 muzzle = _boss.NextMuzzle();
                orb.Launch(_arena.ArenaRoot.InverseTransformPoint(muzzle), _settings.OrbHealth);
                Fired?.Invoke(muzzle);
                return;
            }
        }

        private void OnBossDefeated()
        {
            Vector3 center = _boss.Center;
            Stop();
            Defeated?.Invoke(_settings.Points, center);
        }
    }
}
