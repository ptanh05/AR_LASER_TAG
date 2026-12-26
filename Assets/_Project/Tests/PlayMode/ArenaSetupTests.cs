using System.Collections;
using ARLaserTag.AR;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Luồng M3 đầu cuối qua chính các nút trên màn hình: quét marker A, chỉnh và xác nhận sân,
    /// thấy mục tiêu, cảnh báo biên, mất theo dõi và đo độ trôi.
    /// </summary>
    [TestFixture]
    public class ArenaSetupTests : ArenaPlayTestBase
    {
        private const float k_PlacementTolerance = 0.02f;

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator Setup_ResizeConfirm_ShowsFiveTargetsAtArenaPositions()
        {
            yield return CalibrateAndOpenSetup();

            Assert.IsTrue(_view.ArenaRoot.gameObject.activeInHierarchy, "[ARLT] Phải thấy đường viền khi chỉnh sân.");
            foreach (PracticeTarget t in _view.Targets)
                Assert.IsFalse(IsShown(t), "[ARLT] Chưa xác nhận sân thì chưa hiện mục tiêu.");

            ClickNamed(_setupPanel, "WidthPlusButton");
            ClickNamed(_setupPanel, "LengthMinusButton");
            Assert.AreEqual(4.5f, _view.Flow.Size.Width, 1e-4f);
            Assert.AreEqual(4.5f, _view.Flow.Size.Length, 1e-4f);

            Click(_setupPanel, "Xác nhận sân");
            yield return null;

            Assert.AreEqual(5, _view.Targets.Count);
            Assert.IsFalse(IsShown(FindButtonByLabel(_setupPanel, "Xác nhận sân")));
            foreach (PracticeTarget target in _view.Targets)
            {
                Assert.IsTrue(IsShown(target));
                Vector3 arenaPoint = _calibration.Arena.Frame.WorldToArena(target.BoardPosition);
                Assert.GreaterOrEqual(ArenaLayout.DistanceInside(_view.Flow.Size, arenaPoint), 0.5f - 1e-3f);
            }

            // Mục tiêu giữa sân: giữa chiều ngang, 65% vùng đã trừ lề, cao 1 m.
            Vector3 expected = ArenaToWorld(new Vector3(0f, 1f, Mathf.Lerp(0.5f, 4f, 0.65f)));
            Assert.Less(Vector3.Distance(expected, _view.Targets[2].BoardPosition), k_PlacementTolerance);

            // Đi lại không được làm mục tiêu di chuyển.
            Vector3 before = _view.Targets[2].BoardPosition;
            yield return SetCameraWorldPose(ArenaToWorld(new Vector3(0.5f, 1.5f, 1.5f)), Quaternion.Euler(0f, 90f, 0f));
            Assert.Less(Vector3.Distance(before, _view.Targets[2].BoardPosition), 0.001f);

            // Mở phần marker rồi quay lại vẫn giữ sân đã xác nhận.
            Click(_setupPanel, "Kiểm tra marker");
            Assert.IsNotNull(FindVisibleContent(_calibrationPanel));
            Assert.IsNull(FindVisibleContent(_setupPanel));
            Click(_calibrationPanel, "Đặt sân");
            Assert.AreEqual(ArenaSetupStep.Confirmed, _view.Flow.Step);

            Click(_setupPanel, "Chỉnh lại sân");
            yield return null;
            Assert.IsFalse(IsShown(_view.Targets[0]), "[ARLT] Đang chỉnh sân thì ẩn mục tiêu.");
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator Boundary_WarnsNearEdgeAndOutside()
        {
            yield return CalibrateAndOpenSetup();
            Transform banner = _setupPanel.transform.Find("BoundaryBanner");
            Assert.IsNotNull(banner);

            // Camera còn đứng trên marker A, tức ngay trên biên, nhưng sân chưa được xác nhận.
            Assert.IsFalse(banner.gameObject.activeSelf, "[ARLT] Chưa xác nhận sân thì chưa cảnh báo.");

            Click(_setupPanel, "Xác nhận sân");
            yield return SetCameraWorldPose(ArenaToWorld(new Vector3(0f, 1.5f, 2.5f)), Quaternion.identity);
            Assert.AreEqual(BoundaryZone.Inside, _boundary.Zone);
            Assert.IsFalse(banner.gameObject.activeSelf);

            yield return SetCameraWorldPose(ArenaToWorld(new Vector3(1.7f, 1.5f, 2.5f)), Quaternion.identity);
            Assert.AreEqual(BoundaryZone.NearEdge, _boundary.Zone);
            Assert.IsTrue(banner.gameObject.activeInHierarchy);

            yield return SetCameraWorldPose(ArenaToWorld(new Vector3(2.3f, 1.5f, 2.5f)), Quaternion.identity);
            Assert.AreEqual(BoundaryZone.Outside, _boundary.Zone);

            // Cảnh báo phải còn khi đang mở phần marker.
            Click(_setupPanel, "Kiểm tra marker");
            Assert.IsTrue(banner.gameObject.activeInHierarchy);

            yield return SetCameraWorldPose(ArenaToWorld(new Vector3(0f, 1.5f, 2.5f)), Quaternion.identity);
            Assert.IsFalse(banner.gameObject.activeSelf);
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator TrackingLost_HidesArena_RecoveryShowsSamePlace()
        {
            yield return CalibrateAndOpenSetup();
            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Vector3 before = _view.Targets[0].BoardPosition;

            _tracking.SetStatus(TrackingStatus.Lost(TrackingIssue.InsufficientFeatures));
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.Phase == CalibrationPhase.Suspended,
                k_TimeoutPhase, "Phải tạm dừng khi mất theo dõi");
            yield return null;
            Assert.IsFalse(IsShown(_view.Targets[0]), "[ARLT] Mất theo dõi thì phải ẩn sân và mục tiêu.");
            Assert.IsFalse(IsShown(FindButtonByLabel(_setupPanel, "Chỉnh lại sân")));

            _tracking.SetStatus(TrackingStatus.Good);
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutPhase, "Phải phục hồi");
            yield return null;
            Assert.IsTrue(IsShown(_view.Targets[0]));
            Assert.Less(Vector3.Distance(before, _view.Targets[0].BoardPosition), 0.001f);
            Assert.AreEqual(ArenaSetupStep.Confirmed, _view.Flow.Step, "[ARLT] Không bắt người chơi xác nhận lại.");
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator SoloPlayer_PlacesArenaOnFloor_WithoutMarker()
        {
            var session = FindInScene<ARSessionManager>();
            FindArena();
            yield return AcceptWarningAndWaitForRunning(session);
            var images = FindInScene<ARTrackedImageManager>();

            Button place = FindButtonByLabel(_calibrationPanel, "Đặt sân ở đây");
            Assert.IsTrue(IsShown(place));
            Assert.IsFalse(place.interactable, "[ARLT] Chưa thấy sàn thì chưa đặt được.");

            // Đứng cạnh marker, nhìn chếch xuống sàn về hướng 90 độ.
            Vector3 standing = k_MarkerAPos + new Vector3(0f, 1.4f, 0f);
            Quaternion looking = Quaternion.Euler(60f, 90f, 0f);
            // Bộ giả lập chỉ quét tiếp khi camera nhúc nhích, nên phải rung nhẹ như tay người cầm.
            float start = Time.unscaledTime;
            for (int i = 0; !place.interactable && Time.unscaledTime - start < k_TimeoutPlane; i++)
                yield return SetCameraWorldPose(standing + Vector3.up * (0.03f * (i % 2)), looking);
            Assert.IsTrue(place.interactable, "[ARLT] Phải thấy sàn");
            yield return SetCameraWorldPose(standing, looking);
            AssertPanelShows(_calibrationPanel, "Đã thấy sàn");

            place.onClick.Invoke();
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutPhase, "Phải đặt được sân trên sàn");
            Assert.IsNotNull(FindVisibleContent(_setupPanel), "[ARLT] Đặt xong phải sang thẳng bước chỉnh sân.");
            Assert.IsNull(FindVisibleContent(_calibrationPanel));
            Assert.IsFalse(images.enabled, "[ARLT] Không dùng marker thì không được bật nhận diện ảnh.");

            // Người chơi đứng ngay trong mép gần, sân trải ra trước mặt.
            Vector3 inArena = _calibration.Arena.Frame.WorldToArena(standing);
            Assert.Less(Vector3.Distance(new Vector3(0f, 1.4f, 0.75f), inArena), 0.03f, inArena.ToString());

            Click(_setupPanel, "Xác nhận sân");
            yield return null;
            Assert.IsTrue(IsShown(_view.Targets[0]));
            Assert.AreEqual(BoundaryZone.Inside, _boundary.Zone, "[ARLT] Vừa đặt xong không được báo sát biên.");

            Click(_setupPanel, "Đặt lại sân");
            yield return null;
            Assert.IsFalse(IsShown(FindButtonByLabel(_calibrationPanel, "Kiểm tra bằng marker B")));
            Click(_calibrationPanel, "Giữ sân cũ");
            Assert.AreEqual(ArenaSetupStep.Confirmed, _view.Flow.Step);

            // Vào phòng nhiều người thì gốc này vô nghĩa với máy khác, phải quét marker A.
            _calibration.ForgetFloorOrigin();
            Assert.AreEqual(CalibrationPhase.NotStarted, _calibration.Calibration.Phase);
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator DriftCheck_InSimulation_MeasuresNearZero()
        {
            yield return CalibrateAndOpenSetup();
            var images = FindInScene<ARTrackedImageManager>();
            Assert.IsFalse(images.enabled, "[ARLT] Căn chỉnh xong phải tắt nhận diện ảnh cho máy đỡ nặng.");
            Click(_setupPanel, "Kiểm tra marker");
            Click(_calibrationPanel, "Đo độ trôi");
            Assert.IsTrue(images.enabled);
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.LastDrift.HasValue,
                k_TimeoutCheck, "Phải đo xong độ trôi");

            Assert.Less(_calibration.Calibration.LastDrift.Value.DistanceMeters, 0.01f);
            AssertPanelShows(_calibrationPanel, "Độ trôi sau");
        }
    }
}
