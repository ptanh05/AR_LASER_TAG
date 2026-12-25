using UnityEngine;

namespace ARLaserTag.Weapons
{
    /// <summary>Các đường cong chuyển động của súng. Đầu vào và đầu ra đều từ 0 tới 1.</summary>
    public static class WeaponMotion
    {
        // Mốc thời gian trong một lần nạp: rút băng, chờ, lắp băng mới, nâng súng lên.
        private const float k_MagazineLeaves = 0.12f;
        private const float k_MagazineGone = 0.35f;
        private const float k_MagazineReturns = 0.55f;
        private const float k_MagazineSeated = 0.82f;

        /// <summary>Độ giật còn lại: bật lên tức thì rồi chậm dần về 0.</summary>
        public static float Kick(float secondsSinceShot, float duration)
        {
            float left = 1f - Mathf.Clamp01(secondsSinceShot / duration);
            return left * left;
        }

        /// <summary>
        /// Độ hạ súng khi đổi: nửa đầu khẩu cũ hạ xuống, nửa sau khẩu mới nâng lên.
        /// 1 là hạ hết và khuất khỏi màn hình.
        /// </summary>
        public static float Lowered(float switchProgress) =>
            Smooth(1f - Mathf.Abs(Mathf.Clamp01(switchProgress) * 2f - 1f));

        /// <summary>Độ nghiêng súng trong lúc nạp.</summary>
        public static float ReloadTilt(float reloadProgress) =>
            Smooth(reloadProgress / k_MagazineLeaves) * Smooth((1f - reloadProgress) / (1f - k_MagazineSeated));

        /// <summary>Băng đạn: 0 nằm trong súng, 1 đã rời hẳn.</summary>
        public static float MagazineOut(float reloadProgress) =>
            reloadProgress < k_MagazineReturns
                ? Smooth((reloadProgress - k_MagazineLeaves) / (k_MagazineGone - k_MagazineLeaves))
                : Smooth((k_MagazineSeated - reloadProgress) / (k_MagazineSeated - k_MagazineReturns));

        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
