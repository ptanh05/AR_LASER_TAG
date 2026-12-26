using System;
using System.Collections.Generic;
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
        [SerializeField] private WeaponRig _rig;
        [SerializeField] private WeaponAudio _audio;

        private readonly ProjectileSystem _projectiles = new ProjectileSystem();
        private IArenaCoordinateSystem _arena;
        private Camera _camera;
        private bool _active;
        private bool _leftMuzzle;

        public WeaponInventory Inventory { get; private set; }

        /// <summary>Người chơi đang giữ nút bắn.</summary>
        public bool TriggerHeld { get; set; }

        /// <summary>Khóa bắn mà vẫn hiện súng, dùng khi đếm ngược và tạm dừng.</summary>
        public bool Locked { get; set; }

        /// <summary>Súng đang được bật và tọa độ sân đáng tin.</summary>
        public bool CanAim => _active && _arena.IsReliable;

        public bool CanShoot => CanAim && !Locked;

        /// <summary>Âm lượng tiếng súng, từ 0 tới 1.</summary>
        public float SoundVolume { set => _audio.MasterVolume = value; }

        /// <summary>Hiệu ứng và âm thanh dùng chung trong sân, để boss không cần bộ riêng.</summary>
        public ShotEffects Effects => _effects;
        public WeaponAudio Audio => _audio;

        /// <summary>Vừa bắn ra một phát theo tia ngắm này, trong tọa độ thế giới.</summary>
        public event Action<WeaponDefinition, Ray> ShotFired;

        /// <summary>Một phát bắn vừa trúng ít nhất một mục tiêu, kể cả khi bị khiên chặn.</summary>
        public event Action<HitSummary> TargetHit;

        public void Setup(IArenaCoordinateSystem arena, Camera playerCamera)
        {
            if (Inventory != null) throw new InvalidOperationException("PlayerWeapons đã được thiết lập.");
            _arena = arena ?? throw new ArgumentNullException(nameof(arena));
            _camera = playerCamera != null ? playerCamera : throw new ArgumentNullException(nameof(playerCamera));
            Inventory = new WeaponInventory(_settings.Weapons, _settings.SwitchSeconds);
            _rig.Setup(Inventory, _camera);
            _projectiles.Exploded += OnExploded;
        }

        /// <summary>Chọn các khẩu mang theo; chỉ gọi khi súng đang tắt.</summary>
        public void Equip(IReadOnlyList<WeaponDefinition> weapons)
        {
            if (_active) throw new InvalidOperationException("Phải tắt súng trước khi đổi túi súng.");
            Inventory = new WeaponInventory(weapons, _settings.SwitchSeconds);
            _rig.SetInventory(Inventory);
        }

        /// <summary>Bật súng với băng đạn đầy, hoặc tắt súng và xóa đạn đang bay.</summary>
        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            TriggerHeld = false;
            Interrupt();
            if (active) Inventory.RefillAll();
            _rig.SetVisible(active);
        }

        private void LateUpdate()
        {
            if (!_active) return;
            if (!_arena.IsReliable)
            {
                // Vị trí đạn không còn khớp với phòng thật; giữ nguyên số đạn và tiến độ nạp.
                Interrupt();
                _rig.Tick(Time.deltaTime, false);
                return;
            }

            ArenaFrame arena = _arena.Frame;
            WeaponState weapon = Inventory.Current;
            bool wasReloading = weapon.IsReloading;
            int shots = Inventory.Tick(Time.deltaTime, TriggerHeld && !Locked);
            if (weapon.IsReloading != wasReloading)
                _audio.Play(wasReloading ? _audio.Sounds.ReloadEnd : _audio.Sounds.ReloadStart);

            if (shots > 0 || _projectiles.Active.Count > 0)
            {
                Physics.SyncTransforms();
                // Đạn đang bay đứng yên khi đếm ngược lại, để phát trúng lúc đó không bị mất điểm.
                if (!Locked) _projectiles.Step(Time.deltaTime, _settings.HitMask, arena);
                for (int i = 0; i < shots; i++) Fire(weapon.Definition, arena);
                ShowProjectiles(arena);
            }
            _rig.Tick(Time.deltaTime, !Locked);
        }

        /// <summary>Đổi sang khẩu cách khẩu đang cầm <paramref name="step"/> vị trí.</summary>
        public void CycleWeapon(int step)
        {
            int before = Inventory.CurrentIndex;
            Inventory.Cycle(step);
            if (Inventory.CurrentIndex != before) _audio.Play(_audio.Sounds.Switch);
        }

        public void Reload()
        {
            if (Inventory.Reload()) _audio.Play(_audio.Sounds.ReloadStart);
        }

        private void Fire(WeaponDefinition weapon, in ArenaFrame arena)
        {
            // Lấy tia qua giữa màn hình chứ không dùng hướng của camera: tâm quang học của camera
            // điện thoại có thể lệch khỏi giữa ảnh.
            Ray ray = _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            ShotFired?.Invoke(weapon, ray);
            _leftMuzzle = weapon.AlternatesMuzzles && !_leftMuzzle;
            Vector3 muzzle = _rig.MuzzlePosition(_leftMuzzle);
            _rig.OnFired(_leftMuzzle);
            _effects.PlayMuzzleFlash(muzzle, weapon.Presentation.FlashMeters, weapon.EffectColor);
            _audio.Play(weapon.Presentation.Fire);

            if (weapon.FireMode == WeaponFireMode.Projectile)
            {
                _projectiles.Launch(weapon, ray.origin, ray.direction, muzzle, arena);
                return;
            }

            bool found = ShotPhysics.TryFindHit(
                ray.origin, ray.direction, weapon.RangeMeters, 0f, _settings.HitMask, arena, out ShotHit hit);
            _effects.PlayBeam(muzzle, found ? hit.Point : ray.GetPoint(weapon.RangeMeters), weapon.EffectColor);
            if (!found) return;

            _effects.PlayImpact(hit.Point, ray.direction, weapon.EffectColor);
            _audio.PlayAt(_audio.Sounds.Impact, hit.Point);
            if (hit.Target == null) return;
            HitSummary summary = default;
            summary.Add(hit.Target.TakeDamage(weapon.Damage));
            Report(summary, hit.Point, weapon);
        }

        private void OnExploded(WeaponDefinition weapon, ShotHit hit)
        {
            _effects.PlayBlast(hit.Point, weapon.BlastRadiusMeters, weapon.EffectColor);
            _audio.PlayAt(weapon.Presentation.Blast, hit.Point);
            Report(ShotPhysics.ApplyBlast(hit, weapon, _settings.HitMask), hit.Point, weapon);
        }

        private void Report(in HitSummary summary, Vector3 point, WeaponDefinition weapon)
        {
            if (summary.Hits == 0 && summary.Blocked == 0) return;
            if (summary.Kills > 0)
            {
                _effects.PlayBreak(point, weapon.EffectColor);
                _audio.PlayAt(_audio.Sounds.TargetBreak, point);
            }
            else
            {
                _audio.Play(summary.Hits > 0 ? _audio.Sounds.TargetHit : _audio.Sounds.ShieldHit);
            }
            TargetHit?.Invoke(summary);
        }

        private void ShowProjectiles(in ArenaFrame arena)
        {
            int count = _projectiles.Active.Count;
            for (int i = 0; i < count; i++)
            {
                ProjectileSystem.Projectile p = _projectiles.Active[i];
                float offsetRatio = Mathf.Clamp01(1f - p.Travelled / _settings.MuzzleConvergeMeters);
                float previous = p.Travelled - p.Weapon.ProjectileSpeed * Time.deltaTime;
                bool leaveTrail = !Locked && Mathf.Floor(p.Travelled / _settings.TrailStepMeters)
                    > Mathf.Floor(previous / _settings.TrailStepMeters);
                _effects.SetProjectile(i, arena.ArenaToWorld(p.Position + p.MuzzleOffset * offsetRatio),
                    p.Weapon.ProjectileRadiusMeters, p.Weapon.EffectColor, leaveTrail);
            }
            _effects.ShowProjectiles(count);
        }

        private void Interrupt()
        {
            _projectiles.Clear();
            _effects.Clear();
        }
    }
}
