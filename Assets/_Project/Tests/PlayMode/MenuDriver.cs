using System.Collections;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Đi qua các màn hình menu bằng đúng những nút người chơi bấm.</summary>
    internal static class MenuDriver
    {
        // Bàn phím ảo khi cầm ngang che từ khoảng 31% chiều cao màn hình trở xuống, đo với Gboard trên máy ảo Android.
        private const float k_KeyboardTop = 0.3f;
        private const float k_BackGraceSeconds = 0.4f;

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

        // Android báo nút Back thành phím Escape.
        public static void PressBack() => Object.FindFirstObjectByType<AppBootstrap>().SendMessage("HandleBack");

        /// <summary>
        /// Chạm ô nhập rồi gõ: ô phải nằm trên bàn phím ảo, và Back chỉ đóng bàn phím chứ không rời màn hình hay xóa chữ.
        /// </summary>
        public static IEnumerator TypeThenPressBack(string box, string typed)
        {
            UiScreen screen = Menu.Current;
            TMP_InputField input = screen.GetComponentsInChildren<TMP_InputField>(false).Single(i => i.name == box);
            float rest = FromTop(input, bottom: true);
            // Ô nhập có thể nhận Escape trước hoặc sau khi game nhận nút Back.
            foreach (bool inputGoesFirst in new[] { true, false })
            {
                input.text = "";
                yield return null;
                Tap(box);
                yield return null;
                yield return null;
                Assert.IsTrue(input.isFocused, "[ARLT] Chạm vào ô thì phải gõ được.");
                Assert.Less(FromTop(input, bottom: true), k_KeyboardTop, "[ARLT] Bàn phím sẽ che ô nhập.");
                Assert.Greater(FromTop(input, bottom: false), 0.05f, "[ARLT] Phải còn chỗ cho nhãn phía trên ô nhập.");

                input.text = typed;
                if (inputGoesFirst)
                {
                    input.ProcessEvent(Event.KeyboardEvent("escape"));
                    input.DeactivateInputField();
                    yield return null;
                }
                PressBack();
                Assert.AreSame(screen, Menu.Current, "[ARLT] Back khi đang gõ chỉ được đóng bàn phím.");
                yield return null;
                Assert.IsFalse(input.isFocused);
                Assert.AreEqual(typed, input.text, "[ARLT] Đóng bàn phím không được làm mất chữ.");
                Assert.AreEqual(rest, FromTop(input, bottom: true), 0.001f, "[ARLT] Gõ xong thì khung phải về chỗ cũ.");
            }
            yield return new WaitForSecondsRealtime(k_BackGraceSeconds);
        }

        // 0 là mép trên của màn hình, 1 là mép dưới.
        private static float FromTop(Component control, bool bottom)
        {
            var canvas = (RectTransform)control.GetComponentInParent<Canvas>().rootCanvas.transform;
            var box = (RectTransform)control.transform;
            float y = canvas.InverseTransformPoint(box.TransformPoint(bottom ? box.rect.min : box.rect.max)).y;
            return (canvas.rect.yMax - y) / canvas.rect.height;
        }
    }
}
