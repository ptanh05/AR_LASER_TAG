using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Multiplayer;
using ARLaserTag.UI;
using ARLaserTag.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Màn hướng dẫn của người chơi lần đầu, chơi thật từng bước và bấm nút thật.</summary>
    [TestFixture]
    public class TutorialPlayTests : MatchPlayTestBase
    {
        private const float k_StepTimeout = 20f;

        private static readonly Vector3 k_Standing = new Vector3(0.5f, 1.4f, 0.5f);

        private AppBootstrap _bootstrap;
        private VersusMatch _versus;
        private SoloSurvival _solo;
        private TutorialOverlay _overlay;

        protected override bool SkipTutorial => false;

        // ---- Trợ giúp ----

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"[ARLT] Không tìm thấy trường {name}.");
            return (T)field.GetValue(target);
        }

        private bool InTutorial => GetField<ILocalMatch>(_bootstrap, "_local") is TutorialMatch { IsRunning: true };
        private bool OverlayShown => FindVisibleContent(_overlay) != null;
        private string StepText => OverlayText("TutorialStepText");
        private string CounterText => OverlayText("TutorialCounterText");

        private string OverlayText(string name) => _overlay.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == name).text;
        private RectTransform Part(string name) => _overlay.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == name);
        private RectTransform HudPart(string name) => _hud.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == name);

        private IEnumerator Play(string mode = "survival_solo")
        {
            FindArena();
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _versus = FindInScene<VersusMatch>();
            _overlay = FindInScene<TutorialOverlay>();
            _bootstrap = FindInScene<AppBootstrap>();
            _solo = GetField<SoloSurvival>(_bootstrap, "_survival");

            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            yield return AcceptWarningAndWaitForRunning(FindInScene<ARSessionManager>(), mode, autoPlace: true);
            yield return SetCameraWorldPose(k_Standing, Quaternion.Euler(0f, 90f, 0f));
            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitUntilOrFail(() => FindVisibleContent(_hud) != null, k_TimeoutPhase, "Phải tự vào ván");
            yield return null;
        }

        private IEnumerator WaitUntilArmed() =>
            WaitUntilOrFail(() => _weapons.CanShoot, k_CountdownTimeout + 5f, "Đếm ngược phải kết thúc");

        private IEnumerator WaitForStep(string text) =>
            WaitUntilOrFail(() => StepText == text, k_StepTimeout, $"Phải tới bước \"{text}\"");

        private Vector3 RobotPosition()
        {
            RoomClient client = _solo.Session.Client;
            SurvivalEnemy body = client.Enemies.Count > 0 ? _versus.Survival.BodyOf(client.Enemies[0].Id) : null;
            return body != null ? body.transform.position : ArenaToWorld(new Vector3(0f, 1.5f, 2f));
        }

        // Quả cầu gần nhất còn bay; chưa có quả nào thì nhìn robot để nó bắn.
        private Vector3 OrbPosition()
        {
            Vector3 eye = Camera.main.transform.position;
            BossOrb nearest = Object.FindObjectsByType<BossOrb>(FindObjectsSortMode.None)
                .Where(o => o.isActiveAndEnabled)
                .OrderBy(o => (o.transform.position - eye).sqrMagnitude).FirstOrDefault();
            return nearest != null ? nearest.transform.position : RobotPosition();
        }

        private IEnumerator SkipTutorialStep()
        {
            yield return null;
            Finger.Tap(_overlay, "SkipTutorialButton");
            yield return null;
        }

        private void AssertInRealSurvival()
        {
            Assert.IsFalse(InTutorial);
            Assert.IsFalse(OverlayShown);
            Assert.IsTrue(_solo.IsRunning, "[ARLT] Học xong phải vào đúng chế độ đã chọn.");
            Assert.IsTrue(HudPart("VersusBar").gameObject.activeInHierarchy, "[ARLT] Ván thật phải có thanh trên.");
            Assert.AreSame(GetField<SurvivalSettings>(_bootstrap, "_soloSurvival"), _solo.Session.Survival,
                "[ARLT] Ván thật không được dùng luật của màn hướng dẫn.");
        }

        // ---- Chơi hết hướng dẫn ----

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator FirstPlay_LearnsEveryStepByDoingIt_ThenTheChosenMatchStarts()
        {
            yield return Play();
            var problems = new List<string>();
            Assert.IsTrue(InTutorial);
            Assert.IsTrue(OverlayShown, "[ARLT] Hiện ngay từ lúc đếm ngược để kịp đọc.");
            Assert.AreEqual("Xoay người tìm robot, đưa nó vào giữa màn hình", StepText);
            Assert.AreEqual("1/4", CounterText);
            Assert.IsFalse(HudPart("VersusBar").gameObject.activeInHierarchy, "[ARLT] Thanh trên nhường chỗ cho lời hướng dẫn.");
            Assert.IsFalse(Part("TutorialPointer").gameObject.activeInHierarchy);
            problems.AddRange(UiInspection.Problems(_hud));
            problems.AddRange(UiInspection.Problems(_overlay));
            float start = Time.time;
            yield return WaitUntilArmed();

            // Bước 1: nhìn thấy robot.
            while (StepText.StartsWith("Xoay"))
            {
                Assert.Less(Time.time - start, k_StepTimeout, "[ARLT] Nhìn thẳng vào robot thì phải qua bước.");
                yield return LookAt(RobotPosition());
            }
            Assert.AreEqual("Đặt tâm ngắm lên robot rồi giữ nút BẮN", StepText);
            Assert.AreEqual("2/4", CounterText);
            yield return LookAt(RobotPosition());
            yield return null;
            AssertPointsAt("FireButton");
            problems.AddRange(UiInspection.Problems(_overlay));

            // Bước 2: bắn robot.
            yield return ShootAt(RobotPosition, () => !StepText.StartsWith("Đặt"), k_StepTimeout, "Bắn trúng robot phải qua bước");
            Assert.AreEqual("Robot bắn cầu năng lượng. Ngắm quả cầu và bắn vỡ nó!", StepText);
            Assert.AreEqual("3/4", CounterText);
            Assert.IsFalse(Part("TutorialPointer").gameObject.activeInHierarchy);
            problems.AddRange(UiInspection.Problems(_overlay));

            // Bước 3: bắn vỡ cầu. Nếu súng tự nạp trong lúc này thì bước 4 được tính luôn.
            bool shown4 = false;
            yield return ShootAt(OrbPosition, () => !StepText.StartsWith("Robot"), 25f, "Bắn vỡ cầu phải qua bước");
            if (StepText.StartsWith("Bấm"))
            {
                shown4 = true;
                Assert.AreEqual("4/4", CounterText);
                yield return null;
                AssertPointsAt("ReloadButton");
                problems.AddRange(UiInspection.Problems(_overlay));
                Finger.Tap(_hud, "ReloadButton");
                yield return null;
            }
            yield return WaitForStep("Xong! Bạn đã sẵn sàng");
            Assert.AreEqual(100f, _solo.Session.Client.Me.Health, "[ARLT] Trong lúc học không ai mất máu.");
            Debug.Log($"[ARLT] Học xong sau {Time.time - start:0} giây, kể cả đếm ngược; bước nạp đạn riêng: {shown4}.");

            yield return WaitUntilOrFail(() => !OverlayShown, 5f, "Lời chúc phải tự tắt");
            AssertInRealSurvival();
            Assert.IsTrue(Saved().TutorialDone);
            Assert.AreEqual(0, Saved().Stats.matches, "[ARLT] Học không tính là một ván.");
            Assert.AreEqual(0, Saved().Stats.kills);
            Assert.AreEqual(0, SavedProgress().xp, "[ARLT] Học không cho kinh nghiệm.");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // Mũi tên phải nằm sát nút, về phía giữa màn hình, và chỉ vào nút.
        private void AssertPointsAt(string button)
        {
            RectTransform pointer = Part("TutorialPointer"), target = HudPart(button);
            Assert.IsTrue(pointer.gameObject.activeInHierarchy, $"[ARLT] Phải chỉ vào {button}.");
            Vector3 toTarget = target.TransformPoint(target.rect.center) - pointer.position;
            Assert.Greater(Vector3.Dot(toTarget.normalized, pointer.right), 0.99f, $"[ARLT] Mũi tên không hướng vào {button}.");
            Assert.Less(Mathf.Abs(pointer.position.x - Screen.width / 2f), Mathf.Abs(target.position.x - Screen.width / 2f));
            Assert.Less(toTarget.magnitude, (target.rect.width * 0.5f + 120f) * target.lossyScale.x, "[ARLT] Mũi tên ở quá xa nút.");
        }

        // Ở bài chơi hết, súng thường tự nạp trước khi tới bước này nên bước được tính luôn.
        [UnityTest]
        [Timeout(60000)]
        public IEnumerator ReloadStep_PointsAtTheButton_AndTappingItFinishes()
        {
            yield return Play();
            yield return WaitUntilArmed();
            int full = _weapons.Inventory.Current.Ammo;
            yield return ShootAt(() => ArenaToWorld(new Vector3(0f, 0.1f, -2f)), () => _weapons.Inventory.Current.Ammo < full, 5f, "Phải bắn được");
            TutorialSteps steps = GetField<TutorialSteps>(GetField<ILocalMatch>(_bootstrap, "_local"), "_steps");
            steps.NotifyRobotInFrame(true, 60f);
            steps.NotifyRobotKill();
            steps.NotifyOrbDestroyed();
            yield return null;
            yield return null;
            Assert.AreEqual("Bấm nút Nạp năng lượng để nạp đạn", StepText);
            Assert.AreEqual("4/4", CounterText);
            AssertPointsAt("ReloadButton");
            List<string> problems = UiInspection.Problems(_overlay);
            Assert.IsEmpty(problems, string.Join("\n", problems));

            Finger.Tap(_hud, "ReloadButton");
            yield return WaitForStep("Xong! Bạn đã sẵn sàng");
            Assert.IsFalse(Part("TutorialPointer").gameObject.activeInHierarchy);
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator NextRobot_ComesWithoutTheMatchStartSound()
        {
            yield return Play();
            yield return WaitUntilArmed();
            AudioSource sound = GetField<AudioSource>(FindInScene<UiSounds>(), "_source");
            yield return WaitUntilOrFail(() => !sound.isPlaying, 5f, "Tiếng bắt đầu phải dứt");
            bool heard = false;
            yield return ShootAt(RobotPosition, () => (heard |= sound.isPlaying) || _solo.Session.Client.State.Wave > 1,
                k_StepTimeout, "Hạ robot thì phải có con khác ra");
            yield return null;
            Assert.IsFalse(heard || sound.isPlaying, "[ARLT] Đang học mà nghe tiếng bắt đầu trận.");
        }

        // ---- Bỏ qua ----

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Skip_StartsTheChosenMatch_AndNeverShowsAgain()
        {
            yield return Play();
            yield return SkipTutorialStep();
            AssertInRealSurvival();
            Assert.IsTrue(Saved().TutorialDone);

            // Mở lại game như ngày hôm sau.
            yield return OpenScene();
            yield return Play();
            AssertInRealSurvival();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FirstPlayOfATimedMode_ShowsTheTutorial_ThenTheTimedMatchWorks()
        {
            yield return Play("timed_60");
            Assert.IsTrue(InTutorial);
            Assert.IsTrue(OverlayShown);
            foreach (PracticeTarget target in _view.Targets)
                Assert.IsFalse(target.gameObject.activeInHierarchy, "[ARLT] Lúc học chỉ có robot, không có bia.");

            yield return SkipTutorialStep();
            Assert.IsFalse(OverlayShown);
            Assert.IsFalse(_versus.Hud.IsShown);
            yield return WaitForCountdown();
            foreach (PracticeTarget target in _view.Targets) Assert.IsTrue(target.gameObject.activeInHierarchy);
            _target = _view.Targets[k_CenterTarget];
            yield return LookAt(_target.BoardPosition);
            yield return KillTarget();
            Assert.Greater(Score(), 0);
            yield return RunOutTheClock();
            Assert.AreEqual(1, Saved().Stats.matches);
        }

        // ---- Rời giữa chừng ----

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Pause_HidesTheHint_AndKeepsTheStep()
        {
            yield return Play();
            yield return WaitUntilArmed();
            float start = Time.time;
            while (StepText.StartsWith("Xoay"))
            {
                Assert.Less(Time.time - start, k_StepTimeout);
                yield return LookAt(RobotPosition());
            }
            string step = StepText;

            PressBack();
            yield return null;
            Assert.AreEqual("Pause", MenuDriver.Screen);
            Assert.IsFalse(OverlayShown, "[ARLT] Lời hướng dẫn không được nằm đè lên bảng tạm dừng.");
            Assert.IsTrue(MenuDriver.Menu.Current.GetComponentsInChildren<TMP_Text>(false).Any(t => t.text == "Đang xem hướng dẫn"));

            // Vào cài đặt lúc này không được xem lại hướng dẫn, vì nó sẽ thay ván đang dừng.
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            Assert.IsFalse(ReviewButton().interactable);
            yield return MenuDriver.TapTo("BackButton", "Pause");

            yield return MenuDriver.TapTo("ResumeButton", null);
            Assert.IsTrue(InTutorial);
            Assert.IsTrue(OverlayShown);
            Assert.AreEqual(step, StepText);

            // Chơi lại thì học lại từ đầu.
            PressBack();
            yield return null;
            yield return MenuDriver.TapTo("RestartButton", null);
            Assert.IsTrue(InTutorial);
            Assert.AreEqual("1/4", CounterText);
            Assert.IsFalse(Saved().TutorialDone);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator GoingHomeHalfway_ShowsTheTutorialNextTime()
        {
            yield return Play();
            PressBack();
            yield return null;
            yield return MenuDriver.TapTo("HomeButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Home");
            Assert.IsFalse(OverlayShown);
            Assert.IsFalse(_solo.IsRunning);
            Assert.IsFalse(Saved().TutorialDone);

            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return MenuDriver.TapTo("Mode_survival_solo", null);
            yield return WaitUntilOrFail(() => OverlayShown, k_TimeoutPhase, "Chưa học xong thì lần sau phải hiện lại");
            Assert.AreEqual("1/4", CounterText);
        }

        // ---- Xem lại từ Cài đặt ----

        private static Button ReviewButton() =>
            MenuDriver.Menu.Current.GetComponentsInChildren<Button>(true).Single(b => b.name == "ReviewTutorialButton");

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Review_FromSettings_EndsAtHome_AndDoesNotStickToTheNextMatch()
        {
            yield return Play();
            yield return SkipTutorialStep();
            PressBack();
            yield return null;
            yield return MenuDriver.TapTo("HomeButton", "Dialog");
            yield return MenuDriver.TapTo("ConfirmButton", "Home");

            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            Assert.IsTrue(ReviewButton().interactable);
            yield return MenuDriver.TapTo("ReviewTutorialButton", null);
            yield return WaitUntilOrFail(() => OverlayShown, k_TimeoutPhase, "Phải vào thẳng hướng dẫn");
            Assert.IsTrue(InTutorial);

            // Học lại từ đầu trong lúc xem lại vẫn là xem lại.
            PressBack();
            yield return null;
            yield return MenuDriver.TapTo("RestartButton", null);
            Assert.IsTrue(InTutorial);
            yield return SkipTutorialStep();
            Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Xem lại xong thì về trang chủ.");
            Assert.IsFalse(_solo.IsRunning);
            Assert.IsFalse(OverlayShown);

            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return MenuDriver.TapTo("Mode_survival_solo", null);
            yield return WaitUntilOrFail(() => _solo.IsRunning, k_TimeoutPhase, "Phải vào ván");
            AssertInRealSurvival();
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator Review_BackedOutAtTheSafetyWarning_DoesNotStickToTheNextMatch()
        {
            _bootstrap = FindInScene<AppBootstrap>();
            yield return MenuDriver.SkipSplash();
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            yield return MenuDriver.TapTo("ReviewTutorialButton", "SafetyWarningPanel");
            Assert.IsTrue(GetField<bool>(_bootstrap, "_reviewingTutorial"));
            MenuDriver.Tap("BackButton");
            yield return null;
            while (MenuDriver.Screen != "Home") yield return MenuDriver.TapTo("BackButton", "Home");
            yield return MenuDriver.TapTo("PracticeButton", "ModeSelect");
            yield return MenuDriver.TapTo("Mode_survival_solo", "SafetyWarningPanel");
            Assert.IsFalse(GetField<bool>(_bootstrap, "_reviewingTutorial"));
        }

        // ---- Tay trái ----

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator LeftHanded_PointerFollowsTheButton()
        {
            yield return Play();
            PressBack();
            yield return null;
            yield return MenuDriver.TapTo("SettingsButton", "Settings");
            MenuDriver.Tap("LeftHandedToggle");
            yield return MenuDriver.TapTo("BackButton", "Pause");
            yield return MenuDriver.TapTo("ResumeButton", null);
            yield return WaitUntilArmed();
            float start = Time.time;
            while (!StepText.StartsWith("Đặt") || !Part("TutorialPointer").gameObject.activeInHierarchy)
            {
                Assert.Less(Time.time - start, k_StepTimeout);
                yield return LookAt(RobotPosition());
            }
            Assert.Less(HudPart("FireButton").position.x, Screen.width / 2f);
            AssertPointsAt("FireButton");
            var problems = UiInspection.Problems(_hud);
            problems.AddRange(UiInspection.Problems(_overlay));
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
