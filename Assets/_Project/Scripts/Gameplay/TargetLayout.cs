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

            public Spot(float across, float along, float heightMeters)
            {
                Across = across;
                Along = along;
                HeightMeters = heightMeters;
            }
        }

        [SerializeField] private Spot[] _spots =
        {
            new Spot(0f, 0.5f, 1.3f),
            new Spot(0.2f, 1f, 1.6f),
            new Spot(0.5f, 0.65f, 1f),
            new Spot(0.8f, 1f, 1.4f),
            new Spot(1f, 0.5f, 1.7f)
        };

        public IReadOnlyList<Spot> Spots => _spots;
    }
}
