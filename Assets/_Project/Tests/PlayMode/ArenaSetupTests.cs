using System.Collections;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Luồng M3 đầu cuối qua chính các nút trên màn hình: quét marker A, chỉnh và xác nhận sân,
    /// thấy mục tiêu, cảnh báo biên, mất theo dõi và đo độ trôi.
    /// </summary>
    [TestFixture]
    public class ArenaSetupTests : MarkerRoomTestBase
    {
        private const float k_PlacementTolerance = 0.02f;

        private ArenaCalibrationBehaviour _calibration;
        private CalibrationPanel _calibrationPanel;
        private ArenaSetupPanel _setupPanel;
        private ArenaView _view;
        private ArenaBoundaryMonitor _boundary;
        private StubTrackingMonitor _tracking;

        private static Vector3 ArenaToWorld(Vector3 arenaPoint) =>
            k_MarkerAPos + Quaternion.Euler(0f, k_MarkerAYaw, 0f) * arenaPoint;

        private static bool IsShown(Component c) => c != null && c.gameObject.activeInHierarchy;

        private static void Click(Component panel, string label)
        {
            Button button = FindButtonByLabel(panel, label);
            Assert.IsTrue(IsShown(button), $"[ARLT] Nút '{label}' phải đang hiện.");
            Assert.IsTrue(button.interactable, $"[ARLT] Nút '{label}' phải bấm được.");
            button.onClick.Invoke();
        }

        private static void ClickNamed(Component panel, string name)
        {
            foreach (Button button in panel.GetComponentsInChildren<Button>(false))
            {
                if (button.name != name) continue;
                button.onClick.Invoke();
                return;
            }
            Assert.Fail($"[ARLT] Không thấy nút {name}.");
        }

        // Đi tới bước chỉnh sân.
        private IEnumerator CalibrateAndOpenSetup()
        {
            LogAssert.ignoreFailingMessages = false;
            var session = FindInScene<ARSessionManager>();
            _calibration = FindInScene<ArenaCalibrationBehaviour>();
            _calibrationPanel = FindInScene<CalibrationPanel>();
            _setupPanel = FindInScene<ArenaSetupPanel>();
            _view = FindInScene<ArenaView>();
            _boundary = FindInScene<ArenaBoundaryMonitor>();

            _tracking = new StubTrackingMonitor(TrackingStatus.Good);
            _calibration.SetTrackingMonitor(_tracking);

            yield return AcceptWarningAndWaitForRunning(session);
            Assert.IsFalse(_view.ArenaRoot.gameObject.activeInHierarchy, "[ARLT] Chưa có gốc sân thì không vẽ sân.");
            Assert.IsNull(FindVisibleContent(_setupPanel), "[ARLT] Phần đặt sân phải ẩn khi chưa căn chỉnh.");

            yield return MoveAboveMarker(k_MarkerAPos);
            Click(_calibrationPanel, "Bắt đầu căn chỉnh");
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration, "Phải căn chỉnh xong");
            yield return null;

            Click(_calibrationPanel, "Đặt sân");
            Assert.IsNull(FindVisibleContent(_calibrationPanel), "[ARLT] Hai bảng không được chồng lên nhau.");
            Assert.IsNotNull(FindVisibleContent(_setupPanel));
        }

        private static Transform FindVisibleContent(Component panel)
        {
            Transform content = panel.transform.Find("Content");
            Assert.IsNotNull(content);
            return content.gameObject.activeInHierarchy ? content : null;
        }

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
        public IEnumerator DriftCheck_InSimulation_MeasuresNearZero()
        {
            yield return CalibrateAndOpenSetup();
            Click(_setupPanel, "Kiểm tra marker");
            Click(_calibrationPanel, "Đo độ trôi");
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.LastDrift.HasValue,
                k_TimeoutCheck, "Phải đo xong độ trôi");

            Assert.Less(_calibration.Calibration.LastDrift.Value.DistanceMeters, 0.01f);
            AssertPanelShows(_calibrationPanel, "Độ trôi sau");
        }
    }
}
