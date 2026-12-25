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

        [Header("Hiển thị")]
        [Tooltip("Vị trí nòng súng so với camera (m): phải, lên, trước.")]
        [SerializeField] private Vector3 _muzzleOffset = new Vector3(0.12f, -0.11f, 0.35f);
        [Tooltip("Đạn bay nhập vào đường ngắm sau quãng đường này.")]
        [SerializeField, Min(0.1f)] private float _muzzleConvergeMeters = 2f;
        [SerializeField, Min(0.001f)] private float _beamThicknessMeters = 0.012f;
        [SerializeField, Min(0.01f)] private float _beamSeconds = 0.08f;
        [SerializeField, Min(0.01f)] private float _impactRadiusMeters = 0.06f;
        [SerializeField, Min(0.01f)] private float _burstSeconds = 0.25f;

        public IReadOnlyList<WeaponDefinition> Weapons => _weapons;
        public float SwitchSeconds => _switchSeconds;
        public LayerMask HitMask => _hitMask;
        public Vector3 MuzzleOffset => _muzzleOffset;
        public float MuzzleConvergeMeters => _muzzleConvergeMeters;
        public float BeamThicknessMeters => _beamThicknessMeters;
        public float BeamSeconds => _beamSeconds;
        public float ImpactRadiusMeters => _impactRadiusMeters;
        public float BurstSeconds => _burstSeconds;
    }
}
