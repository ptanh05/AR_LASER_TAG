using System.Collections;
using System.Linq;
using ARLaserTag.AR;
using ARLaserTag.Bootstrap;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Đi từ cảnh báo an toàn tới bước đặt sân bằng chính các nút trên màn hình.</summary>
    public abstract class ArenaPlayTestBase : MarkerRoomTestBase
    {
        protected ArenaCalibrationBehaviour _calibration;
        protected CalibrationPanel _calibrationPanel;
        protected ArenaSetupPanel _setupPanel;
        protected ArenaView _view;
        protected ArenaBoundaryMonitor _boundary;
        protected StubTrackingMonitor _tracking;

        protected static Vector3 ArenaToWorld(Vector3 arenaPoint) =>
            k_MarkerAPos + Quaternion.Euler(0f, k_MarkerAYaw, 0f) * arenaPoint;

        protected static bool IsShown(Component c) => c != null && c.gameObject.activeInHierarchy;

        /// <summary>Màn hình đang đỏ và có vạch chỉ đúng về phía kẻ bắn.</summary>
        protected static void AssertScreenIsRed(Vector3 source)
        {
            var overlay = FindInScene<DamageOverlay>();
            Assert.Greater(overlay.Level, 0.2f, "[ARLT] Trúng đạn thì màn hình phải đỏ.");
            Image[] shown = overlay.GetComponentsInChildren<Image>().Where(i => i.enabled).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "Wash", "Edge" }, shown.Select(i => i.name));
            float expected = DamageOverlay.ArcAngle(Camera.main.transform, source);
            Assert.IsTrue(shown.Any(i => i.name.StartsWith("Arc") &&
                Mathf.Abs(Mathf.DeltaAngle(i.rectTransform.localEulerAngles.z, expected)) < 8f), "[ARLT] Phải có vạch chỉ về phía kẻ bắn.");
        }

        protected static void AssertScreenIsClear() =>
            Assert.IsFalse(FindInScene<DamageOverlay>().GetComponentsInChildren<Image>().Any(i => i.enabled), "[ARLT] Hết trận thì màn hình phải hết đỏ.");

        protected static void Click(Component panel, string label)
        {
            Button button = FindButtonByLabel(panel, label);
            Assert.IsTrue(IsShown(button), $"[ARLT] Nút '{label}' phải đang hiện.");
            Assert.IsTrue(button.interactable, $"[ARLT] Nút '{label}' phải bấm được.");
            button.onClick.Invoke();
        }

        protected static void ClickNamed(Component panel, string name)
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
        protected IEnumerator CalibrateAndOpenSetup(string mode = "free")
        {
            var session = FindInScene<ARSessionManager>();
            FindArena();
            yield return AcceptWarningAndWaitForRunning(session, mode);
            yield return CalibrateAtMarker();
        }

        protected void FindArena()
        {
            LogAssert.ignoreFailingMessages = false;
            _calibration = FindInScene<ArenaCalibrationBehaviour>();
            _calibrationPanel = FindInScene<CalibrationPanel>();
            _setupPanel = FindInScene<ArenaSetupPanel>();
            _view = FindInScene<ArenaView>();
            _boundary = FindInScene<ArenaBoundaryMonitor>();

            _tracking = new StubTrackingMonitor(TrackingStatus.Good);
            _calibration.SetTrackingMonitor(_tracking);
        }

        /// <summary>Quét marker A rồi mở bước đặt sân; đang ở bảng căn chỉnh.</summary>
        protected IEnumerator CalibrateAtMarker()
        {
            Assert.IsFalse(_view.ArenaRoot.gameObject.activeInHierarchy, "[ARLT] Chưa có gốc sân thì không vẽ sân.");
            Assert.IsNull(FindVisibleContent(_setupPanel), "[ARLT] Phần đặt sân phải ẩn khi chưa căn chỉnh.");

            yield return MoveAboveMarker(k_MarkerAPos);
            Click(_calibrationPanel, "Quét marker A");
            yield return WaitUntilOrFail(
                () => _calibration.Calibration.Phase == CalibrationPhase.Calibrated,
                k_TimeoutCalibration, "Phải căn chỉnh xong");
            yield return null;

            Click(_calibrationPanel, "Đặt sân");
            Assert.IsNull(FindVisibleContent(_calibrationPanel), "[ARLT] Hai bảng không được chồng lên nhau.");
            Assert.IsNotNull(FindVisibleContent(_setupPanel));
        }

        protected static Transform FindVisibleContent(Component panel)
        {
            Transform content = panel.transform.Find("Content");
            Assert.IsNotNull(content);
            return content.gameObject.activeInHierarchy ? content : null;
        }
    }
}
