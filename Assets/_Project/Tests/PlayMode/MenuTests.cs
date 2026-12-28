using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Các màn hình menu, bấm như người chơi thật và đọc lại file lưu để kiểm tra.</summary>
    [TestFixture]
    public class MenuTests : MarkerRoomTestBase
    {
        private const float k_FadeSeconds = 0.3f;
        private const float k_ScreenTimeout = 5f;

        private PlayerDataService Saved() => new PlayerDataService(new SaveStore(SaveFolder));

        private static T Control<T>(string name) where T : Component =>
            MenuDriver.Menu.Current.GetComponentsInChildren<T>(false).Single(c => c.name == name);

        private static string[] ShownTexts() =>
            MenuDriver.Menu.Current.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text).ToArray();

        private static void PressBack() => MenuDriver.PressBack();

        private static IEnumerator CheckScreen(List<string> problems)
        {
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            problems.AddRange(UiInspection.Problems(MenuDriver.Menu.Current));
        }

        [UnityTest]
        public IEnumerator Splash_GoesHomeByItself_WithMusic()
        {
            Assert.AreEqual("Splash", MenuDriver.Screen);
            PressBack();
            Assert.AreEqual("Splash", MenuDriver.Screen);
            yield return WaitUntilOrFail(() => MenuDriver.Screen == "Home", k_ScreenTimeout, "Phải tự về trang chủ");
            Assert.AreEqual(MusicTrack.Menu, FindInScene<MusicPlayer>().Track);
            Assert.IsTrue(FindInScene<MusicPlayer>().GetComponentsInChildren<AudioSource>().Any(s => s.isPlaying));
            Assert.AreEqual(ArSessionPhase.NotStarted, FindInScene<ARSessionManager>().Phase, "[ARLT] Ở menu chưa được mở camera.");
            Assert.AreEqual(60, Application.targetFrameRate, "[ARLT] Menu phải chạy 60 khung hình mỗi giây.");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator EveryScreen_Opens_LooksRight_AndGoesBack()
        {
            var problems = new List<string>();
            yield return CheckScreen(problems);
            yield return MenuDriver.SkipSplash();
            yield return CheckScreen(problems);

            foreach ((string button, string screen) in new[]
                     { ("ProfileButton", "Profile"), ("ArmoryButton", "Armory"), ("LeaderboardButton", "Leaderboard") })
            {
                yield return MenuDriver.TapTo(button, screen);
                yield return CheckScreen(problems);
                yield return MenuDriver.TapTo("BackButton", "Home");
            }

            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("LicensesButton", "Licenses");
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("BackButton", "Settings");
            yield return MenuDriver.TapTo("PrivacyButton", "Privacy");
            yield return CheckScreen(problems);
            LinkButton[] links = MenuDriver.Menu.Current.GetComponentsInChildren<LinkButton>();
            Assert.AreEqual(2, links.Length);
            foreach (LinkButton link in links)
            {
                StringAssert.StartsWith("https://", link.Url);
                Assert.GreaterOrEqual(ListenerCount(link.GetComponent<Button>().onClick), 2, $"[ARLT] {link.name} không mở trang web.");
            }
            yield return MenuDriver.TapTo("BackButton", "Settings");
            yield return MenuDriver.TapTo("BackButton", "Home");

            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("Mode_timed_60", "Loadout");
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("StartButton", "SafetyWarningPanel");
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("PrivacyButton", "Privacy");
            yield return MenuDriver.TapTo("BackButton", "SafetyWarningPanel");
            yield return MenuDriver.TapTo("BackButton", "Loadout");
            yield return MenuDriver.TapTo("BackButton", "ModeSelect");
            yield return MenuDriver.TapTo("BackButton", "Home");

            PressBack();
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("CancelButton", "Home");

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator EscapeKey_GoesBackOneScreen()
        {
            InputSettings.EditorInputBehaviorInPlayMode before = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            Application.runInBackground = true;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                // Cửa sổ Game không có tiêu điểm khi chạy test tự động.
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                yield return MenuDriver.SkipSplash();
                yield return MenuDriver.TapTo("ArmoryButton", "Armory");

                // Ghi thẳng trạng thái phím: khi chạy test tự động, Unity bỏ qua sự kiện của thiết bị giả.
                // Bấm và nhả trong cùng một khung hình, đúng như Android gửi nút Back.
                InputState.Change(keyboard, new KeyboardState(Key.Escape));
                InputState.Change(keyboard, new KeyboardState());
                FindInScene<AppBootstrap>().SendMessage("Update");
                Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Lần bấm Back đầu tiên phải có tác dụng.");
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                Application.runInBackground = runInBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = before;
                InputSystem.settings.backgroundBehavior = background;
            }
        }

        // "Không tạo nút chỉ để trang trí": mỗi nút phải gọi thêm việc gì đó ngoài tiếng bấm.
        [UnityTest]
        public IEnumerator EveryControl_DoesSomething()
        {
            yield return AcceptWarningAndWaitForRunning(FindInScene<ARSessionManager>());
            Canvas canvas = MenuDriver.Menu.GetComponentInParent<Canvas>().rootCanvas;
            var idle = new List<string>();
            int buttons = 0;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                buttons++;
                // Nút quay lại và nút mở trang web chỉ được nối khi màn hình mở lần đầu; bài mở từng màn hình đã kiểm tra chúng.
                if (button.name == "BackButton" || button.GetComponent<LinkButton>() != null) continue;
                bool clicks = button.GetComponentInParent<ShootingHud>(true) == null;
                if (ListenerCount(button.onClick) < (clicks ? 2 : 1)) idle.Add(button.name);
            }
            foreach (Toggle toggle in canvas.GetComponentsInChildren<Toggle>(true))
                if (ListenerCount(toggle.onValueChanged) < 1) idle.Add(toggle.name);
            foreach (Slider slider in canvas.GetComponentsInChildren<Slider>(true))
                if (ListenerCount(slider.onValueChanged) < 1) idle.Add(slider.name);
            Assert.Greater(buttons, 60);
            Assert.IsEmpty(idle, "[ARLT] Không có chức năng: " + string.Join(", ", idle));
        }

        private static int ListenerCount(UnityEventBase source)
        {
            object calls = typeof(UnityEventBase).GetField("m_Calls", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(source);
            var runtime = (ICollection)calls.GetType().GetField("m_RuntimeCalls", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(calls);
            return runtime.Count + source.GetPersistentEventCount();
        }

        [UnityTest]
        public IEnumerator Loadout_PicksBothGuns_AndIsRemembered()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return MenuDriver.TapTo("Mode_timed_120", "Loadout");
            MenuDriver.Tap("Weapon_plasma_gun");
            MenuDriver.Tap("Weapon_laser_sniper");
            Assert.AreEqual("plasma_gun", Saved().PrimaryWeapon);
            Assert.AreEqual("laser_sniper", Saved().SecondaryWeapon);
            Assert.AreEqual("timed_120", Saved().LastMode);

            // Chọn khẩu đang ở ô kia thì hai ô đổi chỗ, không bao giờ mang hai khẩu giống nhau.
            MenuDriver.Tap("PrimarySlot");
            MenuDriver.Tap("Weapon_laser_sniper");
            Assert.AreEqual("laser_sniper", Saved().PrimaryWeapon);
            Assert.AreEqual("plasma_gun", Saved().SecondaryWeapon);
        }

        [UnityTest]
        public IEnumerator Armory_ShowsEveryGun_AndEquips()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("ArmoryButton", "Armory");
            var problems = new List<string>();
            foreach (string id in new[]
                     { "laser_pistol", "laser_rifle", "plasma_gun", "energy_cannon", "laser_sniper", "dual_lasers" })
            {
                MenuDriver.Tap("Weapon_" + id);
                yield return CheckScreen(problems);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));

            MenuDriver.Tap("EquipSecondaryButton");
            Assert.AreEqual("dual_lasers", Saved().SecondaryWeapon);
            Assert.IsFalse(Control<Button>("EquipSecondaryButton").interactable);
            CollectionAssert.Contains(ShownTexts(), "Đang là súng phụ");
            MenuDriver.Tap("EquipPrimaryButton");
            Assert.AreEqual("dual_lasers", Saved().PrimaryWeapon);
        }

        [UnityTest]
        public IEnumerator Home_And_Profile_ShowLevel_AndTodaysQuests()
        {
            // 100 kinh nghiệm để lên cấp 2, còn dư 20.
            var data = new PlayerData { tutorialDone = true };
            data.progress.xp = 120;
            new SaveStore(SaveFolder).Save(data);
            yield return OpenScene();
            yield return MenuDriver.SkipSplash();

            CollectionAssert.Contains(ShownTexts(), "Cấp 2  ·  Tân Binh");
            CollectionAssert.Contains(ShownTexts(), "20 / 150");
            var names = MenuDriver.Menu.Current.GetComponentsInChildren<QuestRow>(false)
                .Select(row => row.GetComponentsInChildren<TMP_Text>(false).First().text).ToList();
            Assert.AreEqual(3, names.Distinct().Count(), string.Join("|", names));

            // Mở lại game vào hôm sau khi vẫn đang ở trang chủ.
            TMP_Text first = MenuDriver.Menu.Current.GetComponentsInChildren<QuestRow>(false)[0]
                .GetComponentsInChildren<TMP_Text>(false).First();
            first.text = "Nhiệm vụ hôm qua";
            MenuDriver.Menu.Current.SendMessage("OnApplicationPause", false);
            Assert.AreEqual(names[0], first.text);

            yield return MenuDriver.TapTo("ProfileButton", "Profile");
            CollectionAssert.Contains(ShownTexts(), "Cấp 2  ·  Tân Binh");
        }

        [UnityTest]
        public IEnumerator Result_WithTheLongestNews_StillFits()
        {
            yield return MenuDriver.SkipSplash();
            var report = new ProgressReport(200, 150, true, new LevelState(19, 900, 1000), new LevelState(20, 0, 0),
                new LevelTitle(20, "Huyền Thoại", Color.magenta), new QuestDefinition[3]);
            var mode = new MatchMode("survival_solo", 0f, survival: true);
            MenuDriver.Menu.ShowResult(new SurvivalRun(mode, 12, 88, 400, 301, 612f, 33), 7, report);
            yield return new WaitForSecondsRealtime(k_FadeSeconds);

            CollectionAssert.Contains(ShownTexts(), "Lên cấp 20!  ·  Danh hiệu mới: Huyền Thoại  ·  Xong 3 nhiệm vụ");
            List<string> problems = UiInspection.Problems(MenuDriver.Menu.Current);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator Profile_NameAndAvatar_AreSavedAndShownAtHome()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("ProfileButton", "Profile");
            MenuDriver.Tap("Avatar3");
            var input = Control<TMP_InputField>("NameInput");
            input.text = "  Tia  <b>Chớp";
            input.onEndEdit.Invoke(input.text);
            Assert.AreEqual("Tia bChớp", input.text);
            Assert.AreEqual("Tia bChớp", Saved().Name);
            Assert.AreEqual(3, Saved().Avatar);
            yield return MenuDriver.TapTo("BackButton", "Home");
            CollectionAssert.Contains(ShownTexts(), "Tia bChớp");
        }

        [UnityTest]
        public IEnumerator WidestName_FitsAtHome()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("ProfileButton", "Profile");
            var input = Control<TMP_InputField>("NameInput");
            input.text = new string('W', PlayerDataService.MaxNameLength);
            input.onEndEdit.Invoke(input.text);
            var problems = new List<string>();
            yield return CheckScreen(problems);
            yield return MenuDriver.TapTo("BackButton", "Home");
            yield return CheckScreen(problems);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest]
        public IEnumerator Profile_BackWhileTyping_OnlyClosesTheKeyboard_AndSavesTheName()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("ProfileButton", "Profile");
            yield return MenuDriver.TypeThenPressBack("NameInput", "Sấm Sét");
            Assert.AreEqual("Sấm Sét", Saved().Name);
            PressBack();
            Assert.AreEqual("Home", MenuDriver.Screen);
        }

        [UnityTest]
        public IEnumerator Settings_ChangeSoundAtOnce_AndAreSavedOnLeaving()
        {
            yield return MenuDriver.SkipSplash();
            yield return new WaitForSecondsRealtime(1f);
            AudioSource music = FindInScene<MusicPlayer>().GetComponentsInChildren<AudioSource>().Single(s => s.isPlaying);
            yield return MenuDriver.TapTo("SettingsButton", "Settings");

            Slider[] sliders = MenuDriver.Menu.Current.GetComponentsInChildren<Slider>();
            Assert.AreEqual(2, sliders.Length);
            sliders[0].value = 0.2f;
            yield return null;
            Assert.AreEqual(0.2f, music.volume, 1e-3f);
            CollectionAssert.Contains(ShownTexts(), "20%");
            sliders[0].value = 0f;
            yield return WaitUntilOrFail(() => !music.isPlaying, k_ScreenTimeout, "Âm lượng 0 thì tắt hẳn nhạc");
            sliders[1].value = 0.4f;
            Assert.AreEqual(0.4f, FindInScene<UiSounds>().Volume, 1e-3f);
            MenuDriver.Tap("HapticsToggle");
            MenuDriver.Tap("DiagnosticsToggle");
            MenuDriver.Tap("LeftHandedToggle");

            yield return MenuDriver.TapTo("BackButton", "Home");
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            PlayerOptions saved = Saved().Options;
            Assert.AreEqual(0f, saved.musicVolume);
            Assert.AreEqual(0.4f, saved.soundVolume, 1e-3f);
            Assert.IsFalse(saved.haptics);
            Assert.IsTrue(saved.diagnostics);
            Assert.IsTrue(saved.leftHanded);
        }

        [UnityTest]
        public IEnumerator Settings_MuteSilencesEverything_AndKeepsTheVolumes()
        {
            yield return MenuDriver.SkipSplash();
            yield return new WaitForSecondsRealtime(1f);
            AudioSource music = FindInScene<MusicPlayer>().GetComponentsInChildren<AudioSource>().Single(s => s.isPlaying);
            var weapons = FindInScene<WeaponAudio>();
            float soundVolume = FindInScene<UiSounds>().Volume;
            Assert.Greater(soundVolume, 0f);
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            Slider[] sliders = MenuDriver.Menu.Current.GetComponentsInChildren<Slider>();
            float musicVolume = sliders[0].value;

            MenuDriver.Tap("MuteToggle");
            yield return WaitUntilOrFail(() => !music.isPlaying, k_ScreenTimeout, "Tắt tiếng thì nhạc phải dừng");
            Assert.AreEqual(0f, FindInScene<UiSounds>().Volume);
            Assert.AreEqual(0f, weapons.MasterVolume);
            Assert.IsTrue(sliders.All(s => !s.interactable), "[ARLT] Đang tắt tiếng mà vẫn kéo được âm lượng.");
            Assert.AreEqual(2, ShownTexts().Count(t => t == "Tắt"));
            var problems = new List<string>();
            yield return CheckScreen(problems);
            CollectionAssert.IsEmpty(problems);
            yield return MenuDriver.TapTo("BackButton", "Home");
            yield return new WaitForSecondsRealtime(k_FadeSeconds);
            Assert.IsTrue(Saved().Options.muted);

            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            MenuDriver.Tap("MuteToggle");
            yield return WaitUntilOrFail(() => music.isPlaying, k_ScreenTimeout, "Bật tiếng lại thì nhạc phải chạy tiếp");
            Assert.AreEqual(musicVolume, sliders[0].value);
            Assert.AreEqual(soundVolume, FindInScene<UiSounds>().Volume);
            Assert.AreEqual(soundVolume, weapons.MasterVolume);
            Assert.IsTrue(sliders.All(s => s.interactable));
        }

        [UnityTest]
        public IEnumerator Reset_AsksFirst_ThenForgetsEverything()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("ProfileButton", "Profile");
            MenuDriver.Tap("Avatar2");
            yield return MenuDriver.TapTo("BackButton", "Home");
            yield return MenuDriver.TapTo("SettingsButton", "Settings");

            yield return MenuDriver.TapTo("ResetButton", "Dialog");
            yield return MenuDriver.TapTo("CancelButton", "Settings");
            Assert.AreEqual(2, Saved().Avatar);

            yield return MenuDriver.TapTo("ResetButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Settings");
            Assert.AreEqual(0, Saved().Avatar);
        }

        [UnityTest]
        public IEnumerator SecondTapBeforeTheDialogIsDrawn_DoesNotReachTheScreenBelow()
        {
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return null;
            Transform reset = MenuDriver.Menu.Current.GetComponentsInChildren<Transform>(false).Single(t => t.name == "ResetButton");

            Finger.Tap(reset);
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            Assert.IsNotNull(Finger.WhyUntouchable(reset), "[ARLT] Chạm liền hai cái là mở hộp thoại hai lần.");

            yield return MenuDriver.TapTo("CancelButton", "Settings");
            Assert.IsNull(Finger.WhyUntouchable(reset), "[ARLT] Đóng hộp thoại rồi mà màn hình bên dưới không bấm được.");
        }

        [UnityTest]
        public IEnumerator CorruptSave_IsReportedOnce_AndGameStillWorks()
        {
            Directory.CreateDirectory(SaveFolder);
            File.WriteAllText(Path.Combine(SaveFolder, SaveStore.FileName), "{hỏng");
            LogAssert.Expect(LogType.Warning, new Regex("File lưu bị hỏng"));
            yield return OpenScene();
            Assert.AreEqual("Splash", MenuDriver.Screen, "[ARLT] Không che màn hình khởi động.");
            MenuDriver.Tap("SkipButton");
            yield return null;
            Assert.AreEqual("Dialog", MenuDriver.Screen);
            CollectionAssert.Contains(ShownTexts(), "Dữ liệu lưu bị hỏng");
            var problems = new List<string>();
            yield return CheckScreen(problems);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            // Hồ sơ mất rồi nên hỏi lại tên.
            yield return MenuDriver.TapTo("ConfirmButton", "Welcome");
            yield return null;
            Assert.AreEqual("Welcome", MenuDriver.Screen);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator SceneReferences_AreAllAssigned()
        {
            var missing = new List<string>();
            foreach (MonoBehaviour behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(behaviour.GetType().Namespace ?? "").StartsWith("ARLaserTag")) continue;
                SerializedProperty property = new SerializedObject(behaviour).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    // Trường của chính Unity, như ảnh khi trỏ chuột, được phép để trống.
                    if (property.propertyPath.StartsWith("m_")) continue;
                    // Màn hình gốc không có nút quay lại.
                    if (property.objectReferenceValue != null || property.name == "_backButton") continue;
                    // Màn hình có ô nhập chữ thì bắt buộc phải tránh được bàn phím ảo.
                    if (property.name == "_keyboard" && behaviour.GetComponentInChildren<TMP_InputField>(true) == null) continue;
                    missing.Add($"{behaviour.name}.{behaviour.GetType().Name}.{property.propertyPath}");
                }
            }
            Assert.IsEmpty(missing, string.Join("\n", missing));
            yield break;
        }
#endif
    }
}
