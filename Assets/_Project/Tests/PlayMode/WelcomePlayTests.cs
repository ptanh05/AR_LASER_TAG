using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Bootstrap;
using ARLaserTag.Player;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Lần mở game đầu tiên: màn hình chào, rồi hướng dẫn, rồi trang chủ.</summary>
    [TestFixture]
    public class WelcomePlayTests : MarkerRoomTestBase
    {
        private const float k_FadeSeconds = 0.3f;
        private const float k_TutorialTimeout = 30f;

        protected override bool SkipTutorial => false;
        protected override bool SkipWelcome => false;

        private PlayerDataService Saved() => new PlayerDataService(new SaveStore(SaveFolder));

        private static T Control<T>(string name) where T : Component =>
            MenuDriver.Menu.Current.GetComponentsInChildren<T>(false).Single(c => c.name == name);

        private static void Type(string name)
        {
            var input = Control<TMP_InputField>("NameInput");
            input.text = name;
            input.onEndEdit.Invoke(name);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FirstLaunch_AsksName_ThenTeaches_ThenGoesHome_AndNeverAsksAgain()
        {
            yield return MenuDriver.TapTo("SkipButton", "Welcome");
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            List<string> problems = UiInspection.Problems(MenuDriver.Menu.Current);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.IsTrue(Control<TMP_InputField>("NameInput").placeholder.enabled, "[ARLT] Ô trống phải mời nhập tên.");

            yield return MenuDriver.TypeThenPressBack("NameInput", "Tia");
            Type("  Tia  <b>Chớp");
            Assert.AreEqual("Tia bChớp", Control<TMP_InputField>("NameInput").text);
            MenuDriver.Tap("Avatar3");
            Assert.AreEqual(Control<Image>("Avatar").sprite,
                Control<Button>("Avatar3").GetComponentsInChildren<Image>().Single(i => i.name == "Image").sprite);

            // Lỡ bấm Back thì hỏi trước khi thoát, và không mất chữ đã nhập.
            MenuDriver.PressBack();
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            yield return MenuDriver.TapTo("CancelButton", "Welcome");
            Assert.AreEqual("Tia bChớp", Control<TMP_InputField>("NameInput").text);
            Assert.IsTrue(Saved().NeedsWelcome, "[ARLT] Chưa bấm Bắt đầu thì chưa lưu.");

            yield return MenuDriver.TapTo("StartButton", "SafetyWarningPanel");
            Assert.AreEqual("Tia bChớp", Saved().Name);
            Assert.AreEqual(3, Saved().Avatar);
            yield return MenuDriver.AcceptWarning();
            var overlay = FindInScene<TutorialOverlay>();
            yield return WaitUntilOrFail(
                () => overlay.GetComponentsInChildren<Button>(false).Any(b => b.name == "SkipTutorialButton"),
                k_TutorialTimeout, "Chào xong phải vào hướng dẫn");
            yield return null;
            Finger.Tap(overlay, "SkipTutorialButton");
            yield return null;
            Assert.AreEqual("Home", MenuDriver.Screen);
            Assert.IsTrue(MenuDriver.Menu.Current.GetComponentsInChildren<TMP_Text>(false).Any(t => t.text == "Tia bChớp"));
            Assert.IsTrue(Saved().TutorialDone);

            yield return OpenScene();
            yield return MenuDriver.SkipSplash();
        }

        [UnityTest]
        public IEnumerator Start_WithNoName_Works_AndBackFromTheWarningGoesHome()
        {
            yield return MenuDriver.TapTo("SkipButton", "Welcome");
            Type("★★★");
            Assert.AreEqual("", Control<TMP_InputField>("NameInput").text);
            yield return MenuDriver.TapTo("StartButton", "SafetyWarningPanel");
            Assert.AreEqual(PlayerDataService.DefaultName, Saved().Name);
            yield return MenuDriver.TapTo("BackButton", "Home");
            Assert.IsFalse(Saved().TutorialDone, "[ARLT] Chưa học thì ván đầu tiên vẫn phải hướng dẫn.");
        }
    }
}
