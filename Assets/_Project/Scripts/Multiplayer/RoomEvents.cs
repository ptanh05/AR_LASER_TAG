using UnityEngine;

namespace ARLaserTag.Multiplayer
{
    /// <summary>Một phát bắn đã được chủ phòng chấp nhận; vị trí tính trong tọa độ sân.</summary>
    public readonly struct ShotSeen
    {
        public ShotSeen(int shooter, int weapon, Vector3 origin, Vector3 direction, float distance, int projectile)
        {
            Shooter = shooter;
            Weapon = weapon;
            Origin = origin;
            Direction = direction;
            Distance = distance;
            Projectile = projectile;
        }

        public int Shooter { get; }
        public int Weapon { get; }
        public Vector3 Origin { get; }
        public Vector3 Direction { get; }

        /// <summary>Tia dừng ở đâu, hoặc đạn bay xa nhất tới đâu.</summary>
        public float Distance { get; }

        /// <summary>Số hiệu viên đạn bay; 0 nếu là tia laser.</summary>
        public int Projectile { get; }
    }

    public readonly struct ExplosionSeen
    {
        public ExplosionSeen(int shooter, int weapon, int projectile, Vector3 point)
        {
            Shooter = shooter;
            Weapon = weapon;
            Projectile = projectile;
            Point = point;
        }

        public int Shooter { get; }
        public int Weapon { get; }
        public int Projectile { get; }
        public Vector3 Point { get; }
    }

    /// <summary>Một người vừa trúng đạn, theo kết luận của chủ phòng.</summary>
    public readonly struct PlayerHit
    {
        public PlayerHit(int shooter, int victim, int weapon, float damage, bool killed, bool blocked)
        {
            Shooter = shooter;
            Victim = victim;
            Weapon = weapon;
            Damage = damage;
            Killed = killed;
            Blocked = blocked;
        }

        public int Shooter { get; }
        public int Victim { get; }
        public int Weapon { get; }
        public float Damage { get; }
        public bool Killed { get; }

        /// <summary>Trúng người đang được bảo vệ sau khi hồi sinh.</summary>
        public bool Blocked { get; }
    }
}
