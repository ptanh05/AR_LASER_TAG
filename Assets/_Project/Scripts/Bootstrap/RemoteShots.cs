using System.Collections.Generic;
using ARLaserTag.Core;
using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using UnityEngine;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Đạn đang bay của người khác, chỉ để hiển thị. Trúng hay không do chủ phòng báo.</summary>
    internal sealed class RemoteShots
    {
        private struct Shot
        {
            public int Id;
            public WeaponDefinition Weapon;
            public Vector3 Position;
            public Vector3 Direction;
            public float Travelled;
            public float Range;
        }

        private readonly List<Shot> _shots = new List<Shot>(16);

        public int Count => _shots.Count;

        public void Add(in ShotSeen shot, WeaponDefinition weapon) => _shots.Add(new Shot
        {
            Id = shot.Projectile,
            Weapon = weapon,
            Position = shot.Origin,
            Direction = shot.Direction,
            Range = shot.Distance
        });

        public void Remove(int id)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
                if (_shots[i].Id == id) _shots.RemoveAt(i);
        }

        public void Clear() => _shots.Clear();

        /// <summary>Dời đạn theo thời gian; đạn bay hết tầm thì tự mất.</summary>
        public void Step(float deltaTime)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                Shot shot = _shots[i];
                float distance = shot.Weapon.ProjectileSpeed * deltaTime;
                shot.Travelled += distance;
                shot.Position += shot.Direction * distance;
                if (shot.Travelled >= shot.Range) _shots.RemoveAt(i);
                else _shots[i] = shot;
            }
        }

        public void Draw(ShotEffects effects, in ArenaFrame arena, float trailStepMeters, float deltaTime)
        {
            for (int i = 0; i < _shots.Count; i++)
            {
                Shot shot = _shots[i];
                float before = shot.Travelled - shot.Weapon.ProjectileSpeed * deltaTime;
                bool leaveTrail = Mathf.Floor(shot.Travelled / trailStepMeters) > Mathf.Floor(before / trailStepMeters);
                effects.SetProjectile(i, arena.ArenaToWorld(shot.Position), shot.Weapon.ProjectileRadiusMeters,
                    shot.Weapon.EffectColor, leaveTrail);
            }
            effects.ShowProjectiles(_shots.Count);
        }
    }
}
