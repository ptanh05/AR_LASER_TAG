using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Phần nhìn và nghe của một khẩu súng, tách khỏi thông số bắn.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Hình ảnh súng", fileName = "WeaponPresentation")]
    public sealed class WeaponPresentation : ScriptableObject
    {
        /// <summary>Chuyển động của một bộ phận trên súng.</summary>
        [Serializable]
        public struct MovingPart
        {
            [Tooltip("Tên đối tượng con trong prefab súng.")]
            public string Name;
            [Tooltip("Dịch chuyển khi vừa bắn (m).")]
            public Vector3 RecoilOffset;
            [Tooltip("Tốc độ quay liên tục (độ/giây).")]
            public Vector3 SpinPerSecond;
            [Tooltip("Chỉ chuyển động khi nòng trái bắn.")]
            public bool FollowsLeftMuzzle;
        }

        [SerializeField] private WeaponView _viewPrefab;

        [Header("Cầm súng, so với camera")]
        [Tooltip("Vị trí tay cầm (m): phải, lên, trước.")]
        [SerializeField] private Vector3 _holdPosition = new Vector3(0.1f, -0.17f, 0.34f);
        [Tooltip("Góc nghiêng (độ).")]
        [SerializeField] private Vector3 _holdAngles = new Vector3(-2f, -4f, 0f);

        [Header("Giật")]
        [SerializeField, Min(0f)] private float _kickMeters = 0.02f;
        [SerializeField, Min(0f)] private float _kickDegrees = 3f;
        [SerializeField, Min(0.01f)] private float _kickSeconds = 0.12f;
        [SerializeField] private MovingPart[] _movingParts = { };

        [Header("Hiệu ứng và âm thanh")]
        [SerializeField, Min(0f)] private float _flashMeters = 0.12f;
        [SerializeField] private Sound _fire;
        [Tooltip("Chỉ dùng cho súng bắn đạn bay.")]
        [SerializeField] private Sound _blast;

        public WeaponView ViewPrefab => _viewPrefab;
        public Vector3 HoldPosition => _holdPosition;
        public Vector3 HoldAngles => _holdAngles;
        public float KickMeters => _kickMeters;
        public float KickDegrees => _kickDegrees;
        public float KickSeconds => _kickSeconds;
        public IReadOnlyList<MovingPart> MovingParts => _movingParts;
        public float FlashMeters => _flashMeters;
        public Sound Fire => _fire;
        public Sound Blast => _blast;
    }
}
