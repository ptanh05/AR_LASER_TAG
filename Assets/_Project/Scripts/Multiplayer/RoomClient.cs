using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>
    /// Phòng chơi nhìn từ một máy, kể cả máy của chủ phòng: bản sao tình trạng phòng, vị trí người khác và các
    /// sự kiện để vẽ hiệu ứng. Không tự quyết định sát thương hay điểm.
    /// </summary>
    public sealed partial class RoomClient
    {
        private readonly MultiplayerSettings _settings;
        private readonly IClientOutput _output;
        private readonly HostClock _clock = new HostClock();
        private readonly Dictionary<int, PoseHistory> _poses = new Dictionary<int, PoseHistory>();
        private readonly Dictionary<int, bool> _tracking = new Dictionary<int, bool>();
        private double _nextPose;

        internal RoomClient(MultiplayerSettings settings, IClientOutput output)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _output = output ?? throw new ArgumentNullException(nameof(output));
        }

        /// <summary>Chỗ của máy này trong phòng; -1 khi chưa được xếp chỗ.</summary>
        public int Slot { get; private set; } = -1;

        /// <summary>Tình trạng phòng mới nhất; null khi chưa nhận được.</summary>
        public RoomState State { get; private set; }

        public RoomPlayer Me => State?.Find(Slot);

        public event Action StateChanged;
        public event Action<ShotSeen> ShotFired;
        public event Action<ExplosionSeen> Exploded;
        public event Action<PlayerHit> HitConfirmed;

        /// <summary>Chủ phòng vừa đóng phòng.</summary>
        internal event Action Closing;

        /// <summary>Giờ chủ phòng ước lượng tại máy này.</summary>
        public double HostTime(double localTime) => _clock.ToHost(localTime);

        /// <summary>Thời điểm mà màn hình đang hiện người khác, chậm hơn hiện tại một chút.</summary>
        public double ViewTime(double localTime) => _clock.ToHost(localTime) - _settings.InterpolationSeconds;

        /// <summary>Vị trí điện thoại của một người trong tọa độ sân, đã làm mượt.</summary>
        public bool TryGetPose(int slot, double localTime, out Pose pose)
        {
            pose = Pose.identity;
            return _poses.TryGetValue(slot, out PoseHistory history)
                && history.TrySample(ViewTime(localTime), out pose);
        }

        /// <summary>Máy của người này đang biết chắc vị trí của mình.</summary>
        public bool IsTracking(int slot) => _tracking.TryGetValue(slot, out bool tracking) && tracking;

        // ---- Gửi lên chủ phòng

        /// <summary>Gửi vị trí của máy này theo nhịp trong cấu hình.</summary>
        public void SendPose(Pose arenaPose, bool tracking, double localTime)
        {
            if (Slot < 0 || localTime < _nextPose) return;
            _nextPose = localTime + _settings.PoseInterval;
            using FastBufferWriter writer = Begin(UpKind.Pose, 48);
            writer.WriteValueSafe(_clock.ToHost(localTime));
            writer.WriteValueSafe(tracking);
            writer.WriteValueSafe(arenaPose.position);
            writer.WriteValueSafe(arenaPose.rotation);
            _output.Send(writer, false);
        }

        public void SendCalibrated(bool calibrated) => SendFlag(UpKind.Calibrated, calibrated);

        public void SendReady(bool ready) => SendFlag(UpKind.Ready, ready);

        public void SendTeam(int team) => SendFlag(UpKind.Team, team == 1);

        public void SendLoadout(int primary, int secondary)
        {
            if (Slot < 0) return;
            using FastBufferWriter writer = Begin(UpKind.Loadout, 4);
            writer.WriteValueSafe((byte)primary);
            writer.WriteValueSafe((byte)secondary);
            _output.Send(writer, true);
        }

        public void SendShot(int weapon, Vector3 origin, Vector3 direction, double localTime)
        {
            if (Slot < 0) return;
            using FastBufferWriter writer = Begin(UpKind.Shot, 48);
            writer.WriteValueSafe((byte)weapon);
            writer.WriteValueSafe(origin);
            writer.WriteValueSafe(direction);
            writer.WriteValueSafe(ViewTime(localTime));
            _output.Send(writer, true);
        }

        private void SendFlag(UpKind kind, bool value)
        {
            if (Slot < 0) return;
            using FastBufferWriter writer = Begin(kind, 4);
            writer.WriteValueSafe(value);
            _output.Send(writer, true);
        }

        private static FastBufferWriter Begin(UpKind kind, int size)
        {
            var writer = new FastBufferWriter(size, Allocator.Temp, RoomProtocol.MaxPacketBytes);
            writer.WriteValueSafe((byte)kind);
            return writer;
        }

        // ---- Nhận từ chủ phòng

        /// <summary>Mất đường truyền: giữ tình trạng phòng để hiện, bỏ những gì sẽ được gửi lại.</summary>
        internal void OnConnectionLost()
        {
            Slot = -1;
            _clock.Reset();
            _poses.Clear();
            _tracking.Clear();
            _nextPose = 0;
            ClearSurvival();
        }

        internal void OnMessage(FastBufferReader reader, double localTime)
        {
            reader.ReadValueSafe(out byte kind);
            if (Slot < 0 && (DownKind)kind != DownKind.Welcome) return;
            switch ((DownKind)kind)
            {
                case DownKind.Welcome:
                    reader.ReadValueSafe(out byte mySlot);
                    reader.ReadValueSafe(out double hostTime);
                    _clock.AddSample(hostTime, localTime);
                    Slot = mySlot;
                    break;
                case DownKind.State:
                    State = RoomProtocol.ReadState(ref reader);
                    if (State.Phase != RoomPhase.Playing) ClearSurvival();
                    StateChanged?.Invoke();
                    break;
                case DownKind.Poses:
                    ReadPoses(reader, localTime);
                    break;
                case DownKind.Shot:
                    reader.ReadValueSafe(out byte shooter);
                    reader.ReadValueSafe(out byte weapon);
                    reader.ReadValueSafe(out Vector3 origin);
                    reader.ReadValueSafe(out Vector3 direction);
                    reader.ReadValueSafe(out float distance);
                    reader.ReadValueSafe(out int projectile);
                    ShotFired?.Invoke(new ShotSeen(shooter, weapon, origin, direction, distance, projectile));
                    break;
                case DownKind.Explosion:
                    reader.ReadValueSafe(out byte owner);
                    reader.ReadValueSafe(out byte ownerWeapon);
                    reader.ReadValueSafe(out int id);
                    reader.ReadValueSafe(out Vector3 point);
                    Exploded?.Invoke(new ExplosionSeen(owner, ownerWeapon, id, point));
                    break;
                case DownKind.Hit:
                    reader.ReadValueSafe(out byte attacker);
                    reader.ReadValueSafe(out byte victim);
                    reader.ReadValueSafe(out byte hitWeapon);
                    reader.ReadValueSafe(out float damage);
                    reader.ReadValueSafe(out bool killed);
                    reader.ReadValueSafe(out bool blocked);
                    HitConfirmed?.Invoke(new PlayerHit(attacker, victim, hitWeapon, damage, killed, blocked));
                    break;
                case DownKind.Enemies:
                    ReadEnemies(reader);
                    break;
                case DownKind.EnemyHit:
                    ReadEnemyHit(reader);
                    break;
                case DownKind.Orb:
                    ReadOrb(reader, localTime);
                    break;
                case DownKind.OrbGone:
                    ReadOrbGone(reader);
                    break;
                case DownKind.Closing:
                    Closing?.Invoke();
                    break;
            }
        }

        private void ReadPoses(FastBufferReader reader, double localTime)
        {
            reader.ReadValueSafe(out double hostTime);
            reader.ReadValueSafe(out byte count);
            _clock.AddSample(hostTime, localTime);
            for (int i = 0; i < count; i++)
            {
                reader.ReadValueSafe(out byte slot);
                reader.ReadValueSafe(out bool tracking);
                reader.ReadValueSafe(out double time);
                reader.ReadValueSafe(out Vector3 position);
                reader.ReadValueSafe(out Quaternion rotation);
                if (!_poses.TryGetValue(slot, out PoseHistory history))
                    _poses.Add(slot, history = new PoseHistory());
                history.Add(time, new Pose(position, rotation));
                _tracking[slot] = tracking;
            }
        }
    }
}
