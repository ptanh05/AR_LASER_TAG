using System;
using ARLaserTag.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Đếm mặt phẳng ngang hướng lên (<see cref="PlaneAlignment.HorizontalUp"/>) chưa bị gộp.
    /// Triển khai <see cref="IArPlaneService"/>.
    /// Chế độ phát hiện được thiết lập trong scene; component này không thay đổi nó.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArPlaneDetector : MonoBehaviour, IArPlaneService
    {
        [SerializeField] private ARPlaneManager _planeManager;

        private int _horizontalPlaneCount;

        // ── IArPlaneService ────────────────────────────────────────────────

        /// <inheritdoc/>
        public int HorizontalPlaneCount => _horizontalPlaneCount;

        /// <inheritdoc/>
        public event Action PlanesChanged;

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
                if (plane != null
                    && plane.alignment == PlaneAlignment.HorizontalUp
                    && plane.subsumedBy == null)
                {
                    count++;
                }
            }

            if (count == _horizontalPlaneCount) return;
            _horizontalPlaneCount = count;
            PlanesChanged?.Invoke();
        }
    }
}
