using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    /// <summary>Vị trí các mục tiêu tập bắn, khai báo theo tỉ lệ để tự dàn lại khi đổi kích thước sân.</summary>
    [CreateAssetMenu(menuName = "AR Laser Tag/Target Layout", fileName = "PracticeTargetLayout")]
    public sealed class TargetLayout : ScriptableObject
    {
        [Serializable]
        public struct Spot
        {
            [Tooltip("0 là mép trái, 1 là mép phải của vùng đặt mục tiêu.")]
            [Range(0f, 1f)] public float Across;

            [Tooltip("0 là mép gần marker A, 1 là mép xa của vùng đặt mục tiêu.")]
            [Range(0f, 1f)] public float Along;

            [Min(0f)] public float HeightMeters;

            [Tooltip("Loại mục tiêu đặt ở đây. Boss không dùng ô này.")]
            public PracticeTarget Prefab;

            public Spot(float across, float along, float heightMeters, PracticeTarget prefab = null)
            {
                Across = across;
                Along = along;
                HeightMeters = heightMeters;
                Prefab = prefab;
            }
        }

        [SerializeField] private Spot[] _spots = { };

        public IReadOnlyList<Spot> Spots => _spots;
    }
}
