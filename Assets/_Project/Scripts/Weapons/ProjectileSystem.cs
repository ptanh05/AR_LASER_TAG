using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Các viên đạn đang bay. Vị trí lưu trong tọa độ sân, nên AR chỉnh lại tọa độ thế giới giữa chừng
    /// không làm đạn lệch khỏi mục tiêu.
    /// </summary>
    public sealed class ProjectileSystem
    {
        /// <summary>Một viên đạn; mọi vị trí tính trong tọa độ sân.</summary>
        public struct Projectile
        {
            public WeaponDefinition Weapon;
            public Vector3 Position;
            public Vector3 Direction;
            public Vector3 MuzzleOffset;
            public float Travelled;
        }

        private readonly List<Projectile> _projectiles = new List<Projectile>(16);

        public IReadOnlyList<Projectile> Active => _projectiles;

        /// <summary>Đạn vừa chạm vào sàn hoặc một vật.</summary>
        public event Action<WeaponDefinition, ShotHit> Exploded;

        public void Launch(WeaponDefinition weapon, Vector3 origin, Vector3 direction, Vector3 muzzle, in ArenaFrame arena)
        {
            Vector3 position = arena.WorldToArena(origin);
            _projectiles.Add(new Projectile
            {
                Weapon = weapon,
                Position = position,
                Direction = arena.WorldToArenaDirection(direction),
                MuzzleOffset = arena.WorldToArena(muzzle) - position,
            });
        }

        public void Step(float deltaTime, int mask, in ArenaFrame arena)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile p = _projectiles[i];
                float remaining = p.Weapon.RangeMeters - p.Travelled;
                float distance = Mathf.Min(p.Weapon.ProjectileSpeed * deltaTime, remaining);

                bool exploded = ShotPhysics.TryFindHit(
                    arena.ArenaToWorld(p.Position), arena.ArenaToWorldDirection(p.Direction), distance,
                    p.Weapon.ProjectileRadiusMeters, mask, arena, out ShotHit hit);

                // Hết tầm mà không chạm gì thì đạn tan, không nổ.
                if (exploded || distance >= remaining)
                {
                    _projectiles.RemoveAt(i);
                    if (exploded) Exploded?.Invoke(p.Weapon, hit);
                    continue;
                }

                p.Position += p.Direction * distance;
                p.Travelled += distance;
                _projectiles[i] = p;
            }
        }

        public void Clear() => _projectiles.Clear();
    }
}
