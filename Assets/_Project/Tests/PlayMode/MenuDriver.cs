using System.Collections;
using ARLaserTag.Bootstrap;
using NUnit.Framework;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Đi qua các màn hình menu bằng đúng những nút người chơi bấm.</summary>
    internal static class MenuDriver
    {
        public static MenuFlow Menu => Object.FindFirstObjectByType<MenuFlow>();

        /// <summary>Tên màn hình đang nhận thao tác; null khi đang ở phần AR.</summary>
        public static string Screen => Menu.Current != null ? Menu.Current.name : null;

        public static void Tap(string button) => Finger.Tap(Menu.Current, button);

        /// <summary>Bấm một nút rồi kiểm tra đã tới đúng màn hình.</summary>
        public static IEnumerator TapTo(string button, string screen)
        {
            // Unity chỉ nhận chạm vào hình đã được vẽ ít nhất một khung hình.
            yield return null;
            Tap(button);
            Assert.AreEqual(screen, Screen, $"[ARLT] Bấm {button} phải tới {screen}.");
            yield return null;
        }

        public static IEnumerator SkipSplash()
        {
            Assert.AreEqual("Splash", Screen);
            yield return TapTo("SkipButton", "Home");
        }

        /// <summary>Từ màn hình khởi động tới cảnh báo an toàn của một chế độ chơi.</summary>
        public static IEnumerator GoToSafetyWarning(string mode)
        {
            yield return SkipSplash();
            yield return TapTo("PracticeButton", "ModeSelect");
            // Chế độ không tính giờ (free, survival_solo) không qua màn Loadout.
            if (mode == "free" || mode == "survival_solo")
            {
                yield return TapTo("Mode_" + mode, "SafetyWarningPanel");
                yield break;
            }
            yield return TapTo("Mode_" + mode, "Loadout");
            yield return TapTo("StartButton", "SafetyWarningPanel");
        }

        public static IEnumerator AcceptWarning() => TapTo("AcceptButton", null);
    }
}
