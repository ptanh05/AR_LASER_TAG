using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Danh sách súng mang theo và các thông số dùng chung cho mọi súng.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Cấu hình súng", fileName = "WeaponSettings")]
    public sealed class WeaponSettings : ScriptableObject
    {
        [Tooltip("Thứ tự khi bấm đổi súng.")]
        [SerializeField] private WeaponDefinition[] _weapons = { };
        [SerializeField, Min(0f)] private float _switchSeconds = 0.35f;
        [SerializeField] private LayerMask _hitMask = Physics.DefaultRaycastLayers;

        [Header("Chuyển động của súng")]
        [Tooltip("Súng hạ xuống bao nhiêu khi đổi.")]
        [SerializeField, Min(0f)] private float _lowerMeters = 0.3f;
        [SerializeField] private float _lowerDegrees = 40f;
        [SerializeField] private Vector3 _reloadAngles = new Vector3(-14f, -12f, 22f);
        [SerializeField, Min(0f)] private float _magazineDropMeters = 0.16f;
        [SerializeField, Min(0f)] private float _breathingMeters = 0.002f;
        [SerializeField, Min(0.1f)] private float _breathingSeconds = 4f;

        [Header("Độ sáng của súng (1 là bình thường)")]
        [SerializeField, Range(0f, 2f)] private float _reloadGlow = 0.35f;
        [SerializeField, Range(0f, 2f)] private float _lockedGlow = 0.2f;
        [Tooltip("Sáng thêm khi vừa bắn.")]
        [SerializeField, Range(0f, 1f)] private float _kickGlow = 0.6f;

        [Header("Hiệu ứng bắn")]
        [Tooltip("Đạn bay nhập vào đường ngắm sau quãng đường này.")]
        [SerializeField, Min(0.1f)] private float _muzzleConvergeMeters = 2f;
        [SerializeField, Min(0.001f)] private float _beamMeters = 0.05f;
        [SerializeField, Min(0.01f)] private float _beamSeconds = 0.1f;
        [SerializeField, Min(0.01f)] private float _impactMeters = 0.12f;
        [Tooltip("Hiệu ứng khi mục tiêu vỡ.")]
        [SerializeField, Min(0.01f)] private float _breakMeters = 0.45f;
        [SerializeField, Min(1f)] private float _projectileGlowScale = 5f;
        [Tooltip("Đạn bay để lại một đốm sáng sau mỗi quãng đường này.")]
        [SerializeField, Min(0.05f)] private float _trailStepMeters = 0.25f;
        [SerializeField, Min(0)] private int _impactSparks = 6;
        [SerializeField, Min(0)] private int _blastSparks = 24;
        [SerializeField, Min(0f)] private float _sparkSpeed = 1.6f;
        [SerializeField, Min(0.001f)] private float _sparkMeters = 0.02f;

        public IReadOnlyList<WeaponDefinition> Weapons => _weapons;
        /// <summary>Súng có mã đã cho; null nếu không có.</summary>
        public WeaponDefinition Find(string id)
        {
            foreach (WeaponDefinition weapon in _weapons)
                if (weapon.Id == id) return weapon;
            return null;
        }

        /// <summary>Vị trí trong <see cref="Weapons"/>; -1 nếu không có. Mạng gửi số này thay cho mã súng.</summary>
        public int IndexOf(WeaponDefinition weapon)
        {
            for (int i = 0; i < _weapons.Length; i++)
                if (_weapons[i] == weapon) return i;
            return -1;
        }

        public float SwitchSeconds => _switchSeconds;
        public LayerMask HitMask => _hitMask;
        public float LowerMeters => _lowerMeters;
        public float LowerDegrees => _lowerDegrees;
        public Vector3 ReloadAngles => _reloadAngles;
        public float MagazineDropMeters => _magazineDropMeters;
        public float BreathingMeters => _breathingMeters;
        public float BreathingSeconds => _breathingSeconds;
        public float ReloadGlow => _reloadGlow;
        public float LockedGlow => _lockedGlow;
        public float KickGlow => _kickGlow;
        public float MuzzleConvergeMeters => _muzzleConvergeMeters;
        public float BeamMeters => _beamMeters;
        public float BeamSeconds => _beamSeconds;
        public float ImpactMeters => _impactMeters;
        public float BreakMeters => _breakMeters;
        public float ProjectileGlowScale => _projectileGlowScale;
        public float TrailStepMeters => _trailStepMeters;
        public int ImpactSparks => _impactSparks;
        public int BlastSparks => _blastSparks;
        public float SparkSpeed => _sparkSpeed;
        public float SparkMeters => _sparkMeters;
    }
}
