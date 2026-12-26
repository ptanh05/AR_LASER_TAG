using System.Collections.Generic;
using ARLaserTag.Weapons;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    // Phần của phòng chơi phục vụ chế độ Sinh Tồn: cho robot biết người chơi ở đâu và báo kết quả ra mọi máy.
    public sealed partial class RoomServer : ISurvivalHost
    {
        // Null khi phòng không chơi Sinh Tồn.
        private readonly SurvivalDirector _survival;

        /// <summary>Còn ai đang đứng; người vừa rớt mạng được chờ thêm một chút.</summary>
        private bool AnyoneStands()
        {
            foreach (Seat seat in _seats)
            {
                RoomPlayer p = seat.Player;
                if (p.IsAlive && !p.Left && (p.Connected || _now - seat.DisconnectedAt < _survivalSettings.GraceSeconds))
                    return true;
            }
            return false;
        }

        /// <summary>Bắn laser vào robot; rút ngắn <paramref name="distance"/> nếu trúng.</summary>
        private int FindEnemy(Vector3 origin, Vector3 direction, double viewTime, ref float distance)
        {
            // Người chơi thấy cầu ở giờ hiện tại, không bị hiện chậm như robot.
            double orbTime = System.Math.Min(_now, viewTime + _settings.InterpolationSeconds);
            if (!_survival.TryHit(origin, direction, distance, 0f, viewTime, orbTime, out int id, out float hit)) return 0;
            distance = hit;
            return id;
        }

        private void StrikeEnemy(Seat shooter, int id, int weaponIndex)
        {
            if (_survival.Strike(id, shooter.Player.Slot, weaponIndex, _weapons[weaponIndex].Damage)) AddKills(shooter, 1);
        }

        private void BlastEnemies(in Projectile p, int direct, Vector3 point)
        {
            WeaponDefinition weapon = _weapons[p.WeaponIndex];
            AddKills(p.Owner, _survival.Blast(point, direct, p.Owner.Player.Slot, p.WeaponIndex, weapon));
        }

        private void AddKills(Seat shooter, int count)
        {
            if (count == 0) return;
            shooter.Player.Kills += count;
            _dirty = true;
        }

        private void SendEnemies()
        {
            if (_survival.EnemyCount == 0) return;
            using FastBufferWriter writer = Begin(DownKind.Enemies, 280);
            writer.WriteValueSafe(_now);
            writer.WriteValueSafe((byte)_survival.EnemyCount);
            for (int i = 0; i < _survival.EnemyCount; i++)
            {
                _survival.Describe(i, out int id, out int kind, out float ratio, out Vector3 position, out float yaw);
                writer.WriteValueSafe(id);
                writer.WriteValueSafe((byte)kind);
                // Còn máu dù rất ít thì không được gửi thành 0.
                writer.WriteValueSafe((byte)Mathf.CeilToInt(ratio * 255f));
                writer.WriteValueSafe(position);
                writer.WriteValueSafe(yaw);
            }
            Broadcast(writer, false);
        }

        /// <summary>Người vừa nối lại không nhận được các cầu đã bay ra lúc họ vắng mặt.</summary>
        private void SendOrbsTo(ulong client)
        {
            if (_survival == null || State.Phase != RoomPhase.Playing) return;
            foreach (RoomOrb orb in _survival.Orbs)
            {
                using FastBufferWriter writer = Describe(orb);
                _output.Send(client, writer, true);
            }
        }

        private static FastBufferWriter Describe(in RoomOrb orb)
        {
            FastBufferWriter writer = Begin(DownKind.Orb, 48);
            writer.WriteValueSafe(orb.Id);
            writer.WriteValueSafe(orb.Origin);
            writer.WriteValueSafe(orb.Velocity);
            writer.WriteValueSafe(orb.BornAt);
            return writer;
        }

        // ---- ISurvivalHost

        void ISurvivalHost.CollectTargets(List<SurvivalTarget> into)
        {
            foreach (Seat seat in _seats)
            {
                if (!seat.Player.Connected || !seat.Player.IsAlive || !seat.Poses.TrySample(_now, out Pose pose)) continue;
                into.Add(new SurvivalTarget(seat.Player.Slot, new PlayerBody(pose, _settings), pose.position, seat.Tracking));
            }
        }

        void ISurvivalHost.HurtPlayer(int slot, float amount)
        {
            foreach (Seat seat in _seats)
                if (seat.Player.Slot == slot && seat.Player.IsAlive)
                {
                    Damage(null, seat, 0, amount);
                    return;
                }
        }

        void ISurvivalHost.HealPlayer(int slot, float amount)
        {
            foreach (Seat seat in _seats)
            {
                // Đạn nổ có thể tới nơi sau khi người bắn đã gục.
                if (seat.Player.Slot != slot || !seat.Player.IsAlive) continue;
                seat.Player.Health = Mathf.Min(_settings.Health, seat.Player.Health + amount);
                _dirty = true;
                return;
            }
        }

        void ISurvivalHost.RestoreTeam()
        {
            foreach (Seat seat in _seats)
            {
                if (seat.Player.Left) continue;
                // Người còn đứng giữ nguyên băng đạn đang dùng.
                if (seat.Player.IsAlive)
                    seat.Player.Health = Mathf.Min(_settings.Health, seat.Player.Health + _settings.Health * _survivalSettings.HealPerWave);
                else Revive(seat);
            }
            _dirty = true;
        }

        void ISurvivalHost.OnEnemyHit(in EnemyHit hit)
        {
            using FastBufferWriter writer = Begin(DownKind.EnemyHit, 16);
            writer.WriteValueSafe((byte)hit.Shooter);
            writer.WriteValueSafe((byte)hit.Weapon);
            writer.WriteValueSafe(hit.Enemy);
            writer.WriteValueSafe(hit.Damage);
            writer.WriteValueSafe(hit.Killed);
            Broadcast(writer, true);
        }

        void ISurvivalHost.OnOrbLaunched(in RoomOrb orb)
        {
            using FastBufferWriter writer = Describe(orb);
            Broadcast(writer, true);
        }

        void ISurvivalHost.OnOrbGone(in OrbGone gone)
        {
            using FastBufferWriter writer = Begin(DownKind.OrbGone, 24);
            writer.WriteValueSafe(gone.Id);
            writer.WriteValueSafe((byte)gone.End);
            writer.WriteValueSafe((byte)gone.Slot);
            writer.WriteValueSafe(gone.Point);
            Broadcast(writer, true);
        }

        void ISurvivalHost.OnStateChanged() => _dirty = true;
    }
}
