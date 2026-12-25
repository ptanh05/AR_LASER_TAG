using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Thông số của một khẩu súng.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Súng", fileName = "Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Tooltip("Mã cố định, dùng để lưu dữ liệu. Không đổi sau khi phát hành.")]
        [SerializeField] private string _id = "";
        [SerializeField] private string _displayName = "";
        [SerializeField] private WeaponFireMode _fireMode = WeaponFireMode.Raycast;

        [Header("Bắn")]
        [SerializeField, Min(0.1f)] private float _damage = 10f;
        [SerializeField, Min(0.1f)] private float _shotsPerSecond = 4f;
        [SerializeField, Min(0.1f)] private float _rangeMeters = 15f;

        [Header("Đạn")]
        [SerializeField, Min(1)] private int _magazineSize = 12;
        [SerializeField, Min(0.1f)] private float _reloadSeconds = 1.2f;

        [Header("Đạn bay (bỏ qua nếu là tia laser)")]
        [SerializeField, Min(0.1f)] private float _projectileSpeed = 12f;
        [SerializeField, Min(0.01f)] private float _projectileRadiusMeters = 0.05f;
        [SerializeField, Min(0f)] private float _blastRadiusMeters = 0.5f;
        [Tooltip("Phần sát thương còn lại ở mép vụ nổ.")]
        [SerializeField, Range(0f, 1f)] private float _blastEdgeDamageRatio = 0.3f;

        [Header("Hiển thị")]
        [SerializeField] private Sprite _icon;
        [SerializeField] private Color _effectColor = Color.cyan;
        [Tooltip("Hai nòng hai bên bắn luân phiên.")]
        [SerializeField] private bool _alternatesMuzzles;
        [SerializeField] private WeaponPresentation _presentation;

        public string Id => _id;
        public string DisplayName => _displayName;
        public WeaponFireMode FireMode => _fireMode;
        public float Damage => _damage;
        public float ShotsPerSecond => _shotsPerSecond;
        public float ShotInterval => 1f / _shotsPerSecond;
        public float RangeMeters => _rangeMeters;
        public int MagazineSize => _magazineSize;
        public float ReloadSeconds => _reloadSeconds;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileRadiusMeters => _projectileRadiusMeters;
        public float BlastRadiusMeters => _blastRadiusMeters;
        public float BlastEdgeDamageRatio => _blastEdgeDamageRatio;
        public Sprite Icon => _icon;
        public Color EffectColor => _effectColor;
        public bool AlternatesMuzzles => _alternatesMuzzles;
        public WeaponPresentation Presentation => _presentation;
    }
}
