using System;
using ARLaserTag.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Đếm mặt phẳng ngang hướng lên (<see cref="PlaneAlignment.HorizontalUp"/>) chưa bị gộp.
    /// và tìm mặt sàn dưới tia nhìn. Việc quét chỉ cần khi đặt sân nên tắt được bằng <see cref="SetDetecting"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArPlaneDetector : MonoBehaviour, IArPlaneService, IFloorProbe
    {
        [SerializeField] private ARPlaneManager _planeManager;

        // Máy yếu chỉ nhận ra từng mảng sàn nhỏ. Sàn nhà phẳng, nên thấy một mảng ở gần chỗ đang nhìn là đủ.
        [SerializeField, Min(0f)] private float _edgeMarginMeters = 1f;

        private int _horizontalPlaneCount;
        private bool _detecting = true;

        // ── IArPlaneService ────────────────────────────────────────────────

        /// <inheritdoc/>
        public int HorizontalPlaneCount => _horizontalPlaneCount;

        /// <inheritdoc/>
        public event Action PlanesChanged;

        /// <summary>
        /// Bật hoặc tắt việc quét mặt phẳng. Các mặt đã thấy vẫn được giữ, nhưng khi tắt thì
        /// <see cref="TryGetFloor"/> luôn trả về false.
        /// </summary>
        public void SetDetecting(bool detecting)
        {
            _detecting = detecting;
            _planeManager.requestedDetectionMode = detecting ? PlaneDetectionMode.Horizontal : PlaneDetectionMode.None;
        }

        // ── IFloorProbe ────────────────────────────────────────────────────

        /// <inheritdoc/>
        public bool TryGetFloor(Ray view, float minDropMeters, out Vector3 worldPoint)
        {
            worldPoint = default;
            if (!_detecting || view.direction.y >= 0f) return false;

            bool found = false;
            foreach (ARPlane plane in _planeManager.trackables)
            {
                if (!IsFloorLike(plane)) continue;

                Transform surface = plane.transform;
                float drop = view.origin.y - surface.position.y;
                if (drop < minDropMeters || (found && surface.position.y >= worldPoint.y)) continue;

                Vector3 point = view.origin + view.direction * (drop / -view.direction.y);
                Vector3 local = surface.InverseTransformPoint(point);
                Vector2 fromCenter = new Vector2(local.x, local.z) - plane.centerInPlaneSpace;
                Vector2 reach = plane.extents + Vector2.one * _edgeMarginMeters;
                if (Mathf.Abs(fromCenter.x) > reach.x || Mathf.Abs(fromCenter.y) > reach.y) continue;

                worldPoint = point;
                found = true;
            }
            return found;
        }

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void OnEnable()
        {
            if (_planeManager == null) return;
            _planeManager.trackablesChanged.AddListener(OnTrackablesChanged);
            Recount();
        }

        private void OnDisable()
        {
            if (_planeManager != null)
                _planeManager.trackablesChanged.RemoveListener(OnTrackablesChanged);
        }

        // ── Nội bộ ────────────────────────────────────────────────────────

        private void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARPlane> _)
            => Recount();

        private void Recount()
        {
            if (_planeManager == null) return;

            int count = 0;
            foreach (var plane in _planeManager.trackables)
            {
                if (IsFloorLike(plane)) count++;
            }

            if (count == _horizontalPlaneCount) return;
            _horizontalPlaneCount = count;
            PlanesChanged?.Invoke();
        }

        private static bool IsFloorLike(ARPlane plane) =>
            plane != null && plane.alignment == PlaneAlignment.HorizontalUp && plane.subsumedBy == null;
    }
}
