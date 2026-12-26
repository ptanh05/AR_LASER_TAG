using System.Collections;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Chơi một mình không phải đặt sân: game tự đặt quanh người chơi rồi đếm ngược luôn.</summary>
    [TestFixture]
    public class AutoArenaTests : MatchPlayTestBase
    {
        private const float k_Tolerance = 0.03f;
        private static readonly Vector3 k_Standing = new Vector3(0.5f, 1.4f, 0.5f);

        private Transform Banner => _setupPanel.transform.Find("BoundaryBanner");

        // Bấm chơi khi máy chưa làm quen xong với căn phòng.
        private IEnumerator PressPlayBeforeTracking()
        {
            FindArena();
            _hud = FindInScene<ShootingHud>();
            _weapons = FindInScene<PlayerWeapons>();
            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.Initializing));
            yield return AcceptWarningAndWaitForRunning(FindInScene<ARSessionManager>(), "timed_60", autoPlace: true);
            yield return SetCameraWorldPose(k_Standing, Quaternion.Euler(0f, 90f, 0f));
        }

        private IEnumerator WaitForHud() =>
            WaitUntilOrFail(() => FindVisibleContent(_hud) != null, k_TimeoutPhase, "Phải tự vào ván");

        private void AssertPlayerIsAtTheStartOfTheArena(Vector3 standing)
        {
            Vector3 inArena = _calibration.Arena.Frame.WorldToArena(standing);
            Assert.Less(new Vector2(inArena.x, inArena.z - 0.75f).magnitude, k_Tolerance, inArena.ToString());
            Assert.That(inArena.y, Is.InRange(0.8f, 2f), "[ARLT] Sàn đoán được phải ở dưới chân.");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Solo_StartsByItself_AndArenaCanStillBeChosen()
        {
            yield return PressPlayBeforeTracking();
            Assert.IsNull(FindVisibleContent(_hud));
            Assert.IsNull(FindVisibleContent(_calibrationPanel), "[ARLT] Không bắt người chơi căn chỉnh.");
            Assert.IsNull(FindVisibleContent(_setupPanel), "[ARLT] Không bắt người chơi đặt sân.");
            Assert.IsNotNull(FindVisibleContent(FindInScene<SessionStatusPanel>()), "[ARLT] Phải nói vì sao còn chờ.");

            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitForHud();
            yield return null;
            AssertPlayerIsAtTheStartOfTheArena(k_Standing);
            foreach (PracticeTarget target in _view.Targets) Assert.IsTrue(target.gameObject.activeInHierarchy);
            Assert.AreEqual(4, HiddenEdges(), "[ARLT] Sân tự đặt không có biên để vẽ.");
            yield return WaitForCountdown();

            yield return SetCameraWorldPose(k_Standing + Vector3.left * 2f, Quaternion.Euler(0f, 90f, 0f));
            Assert.IsFalse(Banner.gameObject.activeSelf, "[ARLT] Không cảnh báo theo một biên người chơi không hề chọn.");

            // Ai muốn có biên thì tự chỉnh; từ đó mới vẽ và cảnh báo.
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("ArenaButton", null);
            yield return null;
            Assert.AreEqual(ArenaSetupStep.Adjusting, _view.Flow.Step);
            Assert.AreEqual(0, HiddenEdges());
            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Assert.AreEqual(BoundaryZone.Outside, _boundary.Zone);
            Click(_setupPanel, "Bắt đầu tập bắn");
            yield return null;
            Assert.IsNotNull(FindVisibleContent(_hud));

            // Sân đã tự chọn thì ván sau giữ nguyên.
            Vector3 before = _view.Targets[k_CenterTarget].BoardPosition;
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("RestartButton", null);
            Assert.IsNotNull(FindVisibleContent(_hud));
            Assert.Less(Vector3.Distance(before, _view.Targets[k_CenterTarget].BoardPosition), 0.01f);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Solo_NextRoundFollowsThePlayer_AndLostOriginResumesTheRound()
        {
            yield return PressPlayBeforeTracking();
            PressBack();
            Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Đang chờ vẫn thoát được.");
            _tracking.SetStatus(TrackingStatus.Good);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("Home", MenuDriver.Screen, "[ARLT] Đã thoát thì không tự vào ván.");

            yield return MenuDriver.TapTo("PlayButton", null);
            yield return WaitForHud();
            AssertPlayerIsAtTheStartOfTheArena(k_Standing);
            yield return WaitForCountdown();
            yield return new WaitForSeconds(1.2f);
            string time = HudText("TimeText");

            // Mất hẳn gốc sân giữa ván: tự đặt lại quanh chỗ đang đứng, đếm ngược rồi chơi tiếp ván cũ.
            Vector3 moved = k_Standing + new Vector3(1f, 0f, 1f);
            yield return SetCameraWorldPose(moved, Quaternion.identity);
            _calibration.ForgetFloorOrigin();
            Assert.AreEqual(CalibrationPhase.NotStarted, _calibration.Calibration.Phase);
            yield return WaitForHud();
            yield return null;
            AssertPlayerIsAtTheStartOfTheArena(moved);
            Assert.AreEqual(time, HudText("TimeText"), "[ARLT] Phải là ván cũ, đồng hồ đứng yên lúc đặt lại sân.");
            yield return WaitForCountdown();

            // Chơi lại ở chỗ khác thì sân đi theo.
            yield return SetCameraWorldPose(k_Standing, Quaternion.Euler(0f, 200f, 0f));
            Finger.Tap(_hud, "PauseButton");
            yield return MenuDriver.TapTo("RestartButton", null);
            yield return WaitForHud();
            yield return null;
            AssertPlayerIsAtTheStartOfTheArena(k_Standing);
        }

        private int HiddenEdges()
        {
            int hidden = 0;
            foreach (string edge in new[] { "_nearEdge", "_farEdge", "_leftEdge", "_rightEdge" })
            {
                var field = typeof(ArenaView).GetField(
                    edge, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (!((Transform)field.GetValue(_view)).gameObject.activeSelf) hidden++;
            }
            return hidden;
        }
    }
}
