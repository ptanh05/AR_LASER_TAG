using System;
using UnityEngine;

namespace ARLaserTag.Gameplay
{
    public enum TargetMotionKind
    {
        /// <summary>Đứng yên.</summary>
        None,
        /// <summary>Đi tới lui trên một đoạn thẳng.</summary>
        Slide,
        /// <summary>Bay lượn theo một đường cong khép kín.</summary>
        Fly,
        /// <summary>Đứng yên trong mỗi chu kỳ, biến mất ở cuối chu kỳ rồi hiện ở chỗ khác.</summary>
        Jump
    }

    /// <summary>
    /// Chuyển động của một mục tiêu quanh vị trí gốc, tính thẳng từ thời gian. Cùng thời gian luôn cho
    /// cùng vị trí, nên hai máy chung đồng hồ sẽ thấy mục tiêu ở cùng chỗ.
    /// </summary>
    [Serializable]
    public struct TargetMotion
    {
        public TargetMotionKind Kind;

        [Tooltip("Biên độ theo chiều ngang, tính theo tỉ lệ vùng đặt mục tiêu.")]
        [Range(0f, 0.5f)] public float Across;
        [Tooltip("Biên độ theo chiều dài, tính theo tỉ lệ vùng đặt mục tiêu.")]
        [Range(0f, 0.5f)] public float Along;
        [Min(0f)] public float HeightMeters;

        [Min(0.1f)] public float PeriodSeconds;
        [Tooltip("Chỉ dùng cho kiểu Jump: thời gian biến mất ở cuối mỗi chu kỳ.")]
        [Min(0f)] public float HiddenSeconds;

        /// <summary>Vị trí tại một thời điểm; luôn nằm trong vùng đặt mục tiêu.</summary>
        public TargetLayout.Spot At(TargetLayout.Spot home, float seconds)
        {
            Vector3 offset = Offset(seconds);
            home.Across = Mathf.Clamp01(home.Across + offset.x * Across);
            home.HeightMeters += offset.y * HeightMeters;
            home.Along = Mathf.Clamp01(home.Along + offset.z * Along);
            return home;
        }

        public bool IsVisible(float seconds) =>
            Kind != TargetMotionKind.Jump || Mathf.Repeat(seconds, PeriodSeconds) < PeriodSeconds - HiddenSeconds;

        // Mọi kiểu đều bắt đầu ở vị trí gốc.
        private Vector3 Offset(float seconds)
        {
            if (Kind == TargetMotionKind.None) return Vector3.zero;
            if (Kind == TargetMotionKind.Jump)
            {
                int step = Mathf.FloorToInt(seconds / PeriodSeconds) % 3;
                return Vector3.one * (step == 0 ? 0f : step == 1 ? 1f : -1f);
            }

            float angle = seconds / PeriodSeconds * Mathf.PI * 2f;
            return Kind == TargetMotionKind.Slide
                ? Vector3.one * Mathf.Sin(angle)
                : new Vector3(Mathf.Sin(angle), Mathf.Sin(angle * 3f), Mathf.Sin(angle * 2f));
        }
    }
}
