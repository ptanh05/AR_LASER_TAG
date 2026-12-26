using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Một robot theo số liệu của chủ phòng.</summary>
    public sealed class RoomEnemy
    {
        internal readonly PoseHistory Poses = new PoseHistory(24);

        internal RoomEnemy(int id, int kind)
        {
            Id = id;
            Kind = kind;
        }

        public int Id { get; }

        /// <summary>Vị trí trong <see cref="SurvivalSettings.Enemies"/>.</summary>
        public int Kind { get; }
        public float HealthRatio { get; internal set; }
    }

    /// <summary>Cầu năng lượng bay thẳng đều, nên mọi máy tự tính được vị trí theo giờ chủ phòng.</summary>
    public readonly struct RoomOrb
    {
        public RoomOrb(int id, Vector3 origin, Vector3 velocity, double bornAt)
        {
            Id = id;
            Origin = origin;
            Velocity = velocity;
            BornAt = bornAt;
        }

        public int Id { get; }
        public Vector3 Origin { get; }
        public Vector3 Velocity { get; }
        public double BornAt { get; }

        public Vector3 At(double hostTime) => Origin + Velocity * Mathf.Max(0f, (float)(hostTime - BornAt));

        /// <summary>Đã bay hết giờ hoặc chạm sàn.</summary>
        public bool IsOver(double hostTime, float lifeSeconds) =>
            hostTime - BornAt > lifeSeconds || At(hostTime).y < 0f;
    }

    /// <summary>Một robot vừa trúng đạn.</summary>
    public readonly struct EnemyHit
    {
        public EnemyHit(int shooter, int weapon, int enemy, float damage, bool killed)
        {
            Shooter = shooter;
            Weapon = weapon;
            Enemy = enemy;
            Damage = damage;
            Killed = killed;
        }

        public int Shooter { get; }
        public int Weapon { get; }
        public int Enemy { get; }
        public float Damage { get; }
        public bool Killed { get; }
    }

    public enum OrbEnd : byte
    {
        /// <summary>Tan đi khi hết đợt.</summary>
        Faded,

        /// <summary>Bị người chơi bắn vỡ.</summary>
        Shot,

        /// <summary>Chạm vào người chơi.</summary>
        HitPlayer
    }

    public readonly struct OrbGone
    {
        public OrbGone(int id, OrbEnd end, int slot, Vector3 point)
        {
            Id = id;
            End = end;
            Slot = slot;
            Point = point;
        }

        public int Id { get; }
        public OrbEnd End { get; }

        /// <summary>Người bắn vỡ hoặc người bị trúng; không có nghĩa khi cầu tự tan.</summary>
        public int Slot { get; }
        public Vector3 Point { get; }
    }
}
