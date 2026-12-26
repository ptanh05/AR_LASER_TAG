using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    // Phần của máy khách phục vụ chế độ Sinh Tồn: bản sao robot và cầu năng lượng.
    public sealed partial class RoomClient
    {
        private readonly List<RoomEnemy> _enemies = new List<RoomEnemy>(12);
        private readonly List<RoomOrb> _orbs = new List<RoomOrb>(12);

        // Gói vị trí đi đường khác với gói báo hạ nên có thể tới sau; không được làm robot đã vỡ hiện lại.
        private readonly HashSet<int> _destroyed = new HashSet<int>();
        private double _enemiesAt = double.NegativeInfinity;

        /// <summary>Robot đang có trong sân.</summary>
        public IReadOnlyList<RoomEnemy> Enemies => _enemies;

        /// <summary>Cầu năng lượng đang bay; có thể còn lẫn cầu vừa hết hạn, xem <see cref="RoomOrb.IsOver"/>.</summary>
        public IReadOnlyList<RoomOrb> Orbs => _orbs;

        /// <summary>Báo trước khi bỏ robot khỏi danh sách nếu nó bị hạ.</summary>
        public event Action<EnemyHit> EnemyHitConfirmed;
        public event Action<RoomOrb> OrbLaunched;
        public event Action<OrbGone> OrbEnded;

        public bool TryGetPose(RoomEnemy enemy, double localTime, out Pose pose) =>
            enemy.Poses.TrySample(ViewTime(localTime), out pose);

        public RoomEnemy FindEnemy(int id)
        {
            for (int i = 0; i < _enemies.Count; i++)
                if (_enemies[i].Id == id) return _enemies[i];
            return null;
        }

        private void ClearSurvival()
        {
            _enemies.Clear();
            _orbs.Clear();
            _destroyed.Clear();
            _enemiesAt = double.NegativeInfinity;
        }

        private void ReadEnemies(FastBufferReader reader)
        {
            reader.ReadValueSafe(out double hostTime);
            reader.ReadValueSafe(out byte count);
            if (State == null || State.Phase != RoomPhase.Playing || hostTime <= _enemiesAt) return;
            _enemiesAt = hostTime;
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out int id);
                reader.ReadValueSafe(out byte kind);
                reader.ReadValueSafe(out byte health);
                reader.ReadValueSafe(out Vector3 position);
                reader.ReadValueSafe(out float yaw);
                if (_destroyed.Contains(id) || kind >= _settings.Survival.Enemies.Count) continue;
                RoomEnemy enemy = FindEnemy(id);
                if (enemy == null) _enemies.Add(enemy = new RoomEnemy(id, kind));
                enemy.HealthRatio = health / 255f;
                enemy.Poses.Add(hostTime, new Pose(position, Quaternion.Euler(0f, yaw, 0f)));
            }
        }

        private void ReadEnemyHit(FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte shooter);
            reader.ReadValueSafe(out byte weapon);
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out float damage);
            reader.ReadValueSafe(out bool killed);
            EnemyHitConfirmed?.Invoke(new EnemyHit(shooter, weapon, id, damage, killed));
            if (!killed) return;
            _destroyed.Add(id);
            _enemies.RemoveAll(e => e.Id == id);
        }

        private void ReadOrb(FastBufferReader reader, double localTime)
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out Vector3 origin);
            reader.ReadValueSafe(out Vector3 velocity);
            reader.ReadValueSafe(out double bornAt);
            double now = HostTime(localTime);
            for (int i = _orbs.Count - 1; i >= 0; i--)
                if (_orbs[i].IsOver(now, _settings.Survival.OrbSeconds)) _orbs.RemoveAt(i);
            var orb = new RoomOrb(id, origin, velocity, bornAt);
            _orbs.Add(orb);
            OrbLaunched?.Invoke(orb);
        }

        private void ReadOrbGone(FastBufferReader reader)
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out byte end);
            reader.ReadValueSafe(out byte slot);
            reader.ReadValueSafe(out Vector3 point);
            for (int i = _orbs.Count - 1; i >= 0; i--)
                if (_orbs[i].Id == id) _orbs.RemoveAt(i);
            OrbEnded?.Invoke(new OrbGone(id, (OrbEnd)end, slot, point));
        }
    }
}
