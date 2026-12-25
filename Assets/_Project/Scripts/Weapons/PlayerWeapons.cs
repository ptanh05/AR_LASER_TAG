using System;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>
    /// Súng của người chơi: nhận lệnh từ giao diện, bắn từ giữa màn hình và gây sát thương.
    /// Chạy sau khi sân được đặt lại trong LateUpdate, để tia bắn và mục tiêu cùng một khung hình.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class PlayerWeapons : MonoBehaviour
    {
        [SerializeField] private WeaponSettings _settings;
        [SerializeField] private ShotEffects _effects;

        private readonly ProjectileSystem _projectiles = new ProjectileSystem();
        private IArenaCoordinateSystem _arena;
        private Camera _camera;
        private bool _active;
        private bool _leftMuzzle;

        public WeaponInventory Inventory { get; private set; }

        /// <summary>Người chơi đang giữ nút bắn.</summary>
        public bool TriggerHeld { get; set; }

        /// <summary>Súng đang được bật và tọa độ sân đáng tin.</summary>
        public bool CanShoot => _active && _arena.IsReliable;

        /// <summary>Một phát bắn vừa làm ít nhất một mục tiêu mất máu.</summary>
        public event Action<HitSummary> TargetHit;

        public void Setup(IArenaCoordinateSystem arena, Camera playerCamera)
        {
            if (Inventory != null) throw new InvalidOperationException("PlayerWeapons đã được thiết lập.");
            _arena = arena ?? throw new ArgumentNullException(nameof(arena));
            _camera = playerCamera != null ? playerCamera : throw new ArgumentNullException(nameof(playerCamera));
            Inventory = new WeaponInventory(_settings.Weapons, _settings.SwitchSeconds);
            _projectiles.Exploded += OnExploded;
        }

        /// <summary>Bật súng với băng đạn đầy, hoặc tắt súng và xóa đạn đang bay.</summary>
        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            TriggerHeld = false;
            ClearProjectiles();
            if (active) Inventory.RefillAll();
        }

        private void LateUpdate()
        {
            if (!_active) return;
            if (!_arena.IsReliable)
            {
                // Vị trí đạn không còn khớp với phòng thật; giữ nguyên số đạn và tiến độ nạp.
                ClearProjectiles();
                return;
            }

            ArenaFrame arena = _arena.Frame;
            int shots = Inventory.Tick(Time.deltaTime, TriggerHeld);
            if (shots == 0 && _projectiles.Active.Count == 0) return;

            Physics.SyncTransforms();
            _projectiles.Step(Time.deltaTime, _settings.HitMask, arena);
            for (int i = 0; i < shots; i++) Fire(Inventory.Current.Definition, arena);
            ShowProjectiles(arena);
        }

        private void Fire(WeaponDefinition weapon, in ArenaFrame arena)
        {
            // Lấy tia qua giữa màn hình chứ không dùng hướng của camera: tâm quang học của camera
            // điện thoại có thể lệch khỏi giữa ảnh.
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 muzzle = NextMuzzle(weapon);

            if (weapon.FireMode == WeaponFireMode.Projectile)
            {
                _projectiles.Launch(weapon, ray.origin, ray.direction, muzzle, arena);
                return;
            }

            bool found = ShotPhysics.TryFindHit(
                ray.origin, ray.direction, weapon.RangeMeters, 0f, _settings.HitMask, arena, out ShotHit hit);
            _effects.PlayBeam(muzzle, found ? hit.Point : ray.GetPoint(weapon.RangeMeters), weapon.EffectColor);
            if (!found) return;

            _effects.PlayImpact(hit.Point, weapon.EffectColor);
            if (hit.Target == null) return;
            HitSummary summary = default;
            summary.Add(hit.Target.TakeDamage(weapon.Damage));
            Report(summary);
        }

        private void OnExploded(WeaponDefinition weapon, ShotHit hit)
        {
            _effects.PlayBlast(hit.Point, weapon.BlastRadiusMeters, weapon.EffectColor);
            Report(ShotPhysics.ApplyBlast(hit, weapon, _settings.HitMask));
        }

        private void Report(in HitSummary summary)
        {
            if (summary.Hits > 0) TargetHit?.Invoke(summary);
        }

        private Vector3 NextMuzzle(WeaponDefinition weapon)
        {
            Vector3 offset = _settings.MuzzleOffset;
            _leftMuzzle = weapon.AlternatesMuzzles && !_leftMuzzle;
            if (_leftMuzzle) offset.x = -offset.x;
            return _camera.transform.TransformPoint(offset);
        }

        private void ShowProjectiles(in ArenaFrame arena)
        {
            int count = _projectiles.Active.Count;
            _effects.SetProjectileCount(count);
            for (int i = 0; i < count; i++)
            {
                ProjectileSystem.Projectile p = _projectiles.Active[i];
                float offsetRatio = Mathf.Clamp01(1f - p.Travelled / _settings.MuzzleConvergeMeters);
                _effects.ShowProjectile(i, arena.ArenaToWorld(p.Position + p.MuzzleOffset * offsetRatio),
                    p.Weapon.ProjectileRadiusMeters, p.Weapon.EffectColor);
            }
        }

        private void ClearProjectiles()
        {
            _projectiles.Clear();
            _effects.SetProjectileCount(0);
        }
    }
}
