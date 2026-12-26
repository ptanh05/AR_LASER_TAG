using System;
using System.Collections.Generic;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using Unity.Netcode;
using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Gói máy khách gửi chủ phòng.</summary>
    internal enum UpKind : byte
    {
        Pose,
        Calibrated,
        Ready,
        Loadout,
        Shot,
        Team
    }

    /// <summary>Gói chủ phòng gửi mọi người.</summary>
    internal enum DownKind : byte
    {
        Welcome,
        State,
        Poses,
        Shot,
        Explosion,
        Hit,
        Closing,
        Enemies,
        EnemyHit,
        Orb,
        OrbGone
    }

    /// <summary>Nơi chủ phòng gửi gói đi; tách riêng để thử luật chơi mà không cần mạng.</summary>
    internal interface IServerOutput
    {
        void Send(ulong client, FastBufferWriter data, bool reliable);
        void Broadcast(List<ulong> clients, FastBufferWriter data, bool reliable);
        void Kick(ulong client);
    }

    internal interface IClientOutput
    {
        void Send(FastBufferWriter data, bool reliable);
    }

    internal static class RoomProtocol
    {
        public const int MaxPacketBytes = 4096;
        private const float k_FarthestMeters = 100f;

        /// <summary>Lỗi do nội dung gói tin chứ không phải do code.</summary>
        public static bool IsBadPacket(Exception e) =>
            e is OverflowException || e is ArgumentException || e is IndexOutOfRangeException;

        public static bool IsSane(Vector3 v) =>
            Mathf.Abs(v.x) < k_FarthestMeters && Mathf.Abs(v.y) < k_FarthestMeters && Mathf.Abs(v.z) < k_FarthestMeters;

        public static bool TryNormalize(ref Vector3 direction)
        {
            float length = direction.magnitude;
            if (!(length > 0.5f && length < 2f)) return false;
            direction /= length;
            return true;
        }

        public static bool TryNormalize(ref Quaternion q)
        {
            float length = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            if (!(length > 0.5f && length < 2f)) return false;
            q = new Quaternion(q.x / length, q.y / length, q.z / length, q.w / length);
            return true;
        }

        public static void Write(ref FastBufferWriter writer, RoomState state)
        {
            writer.WriteValueSafe((byte)state.Phase);
            writer.WriteValueSafe((byte)state.Rules.Mode);
            writer.WriteValueSafe((sbyte)state.WinningTeam);
            writer.WriteValueSafe(state.Rules.DurationSeconds);
            writer.WriteValueSafe(state.Rules.KillLimit);
            writer.WriteValueSafe((byte)state.Rules.Waves);
            writer.WriteValueSafe((byte)state.Wave);
            writer.WriteValueSafe((byte)state.WavesCleared);
            writer.WriteValueSafe((byte)state.EnemiesLeft);
            writer.WriteValueSafe(state.NextWaveAt);
            writer.WriteValueSafe(state.Arena.Width);
            writer.WriteValueSafe(state.Arena.Length);
            writer.WriteValueSafe((byte)state.MaxPlayers);
            writer.WriteValueSafe(state.PhaseEndsAt);
            writer.WriteValueSafe((byte)state.PlayerList.Count);
            foreach (RoomPlayer p in state.PlayerList)
            {
                writer.WriteValueSafe((byte)p.Slot);
                writer.WriteValueSafe(p.Name);
                writer.WriteValueSafe((byte)p.Avatar);
                writer.WriteValueSafe((byte)p.Primary);
                writer.WriteValueSafe((byte)p.Secondary);
                writer.WriteValueSafe((byte)((p.Connected ? 1 : 0) | (p.Left ? 2 : 0)
                    | (p.Calibrated ? 4 : 0) | (p.Ready ? 8 : 0) | (p.Team == 1 ? 16 : 0)));
                writer.WriteValueSafe(p.Health);
                writer.WriteValueSafe(p.Kills);
                writer.WriteValueSafe(p.Deaths);
                writer.WriteValueSafe(p.RespawnAt);
                writer.WriteValueSafe(p.ProtectedUntil);
            }
        }

        public static RoomState ReadState(ref FastBufferReader reader)
        {
            var state = new RoomState();
            reader.ReadValueSafe(out byte phase);
            reader.ReadValueSafe(out byte mode);
            reader.ReadValueSafe(out sbyte winningTeam);
            reader.ReadValueSafe(out int duration);
            reader.ReadValueSafe(out int killLimit);
            reader.ReadValueSafe(out byte waves);
            reader.ReadValueSafe(out byte wave);
            reader.ReadValueSafe(out byte wavesCleared);
            reader.ReadValueSafe(out byte enemiesLeft);
            reader.ReadValueSafe(out double nextWaveAt);
            reader.ReadValueSafe(out float width);
            reader.ReadValueSafe(out float length);
            reader.ReadValueSafe(out byte maxPlayers);
            reader.ReadValueSafe(out double endsAt);
            reader.ReadValueSafe(out byte count);
            state.Phase = (RoomPhase)phase;
            state.Rules = new RoomRules(duration, killLimit, (RoomMode)mode, waves);
            state.Wave = wave;
            state.WavesCleared = wavesCleared;
            state.EnemiesLeft = enemiesLeft;
            state.NextWaveAt = nextWaveAt;
            state.WinningTeam = winningTeam;
            state.Arena = new ArenaSize(width, length);
            state.MaxPlayers = maxPlayers;
            state.PhaseEndsAt = endsAt;
            for (int i = 0; i < count; i++)
            {
                var p = new RoomPlayer();
                reader.ReadValueSafe(out byte slot);
                reader.ReadValueSafe(out string name);
                reader.ReadValueSafe(out byte avatar);
                reader.ReadValueSafe(out byte primary);
                reader.ReadValueSafe(out byte secondary);
                reader.ReadValueSafe(out byte flags);
                reader.ReadValueSafe(out float health);
                reader.ReadValueSafe(out int kills);
                reader.ReadValueSafe(out int deaths);
                reader.ReadValueSafe(out double respawnAt);
                reader.ReadValueSafe(out double protectedUntil);
                p.Slot = slot;
                // Máy chủ phòng có thể là bản game bị sửa, nên lọc lại thẻ định dạng chữ trong tên.
                p.Name = PlayerDataService.CleanName(name);
                p.Avatar = avatar;
                p.Primary = primary;
                p.Secondary = secondary;
                p.Connected = (flags & 1) != 0;
                p.Left = (flags & 2) != 0;
                p.Calibrated = (flags & 4) != 0;
                p.Ready = (flags & 8) != 0;
                p.Team = (flags & 16) != 0 ? 1 : 0;
                p.Health = health;
                p.Kills = kills;
                p.Deaths = deaths;
                p.RespawnAt = respawnAt;
                p.ProtectedUntil = protectedUntil;
                state.PlayerList.Add(p);
            }
            return state;
        }
    }
}
