using System;
using ARLaserTag.Core;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Đọc trạng thái ARSession mỗi frame, ánh xạ và lọc nhiễu, phát sự kiện khi thay đổi.
    /// Triển khai <see cref="ITrackingMonitor"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARTrackingMonitor : MonoBehaviour, ITrackingMonitor
    {
        [SerializeField] private ArTrackingSettings _settings;

        private TrackingStatusFilter _filter;

        // ── ITrackingMonitor ───────────────────────────────────────────────

        public TrackingStatus Status { get; private set; } = TrackingStatus.NotAvailable;
        public event Action<TrackingStatus> StatusChanged;

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void Awake()
        {
            _filter = new TrackingStatusFilter(
                _settings.LossConfirmSeconds,
                _settings.RecoveryConfirmSeconds);
        }

        private void Update()
        {
            var raw = TrackingStatusMapper.Map(ARSession.state, ARSession.notTrackingReason);
            bool changed = _filter.Update(raw, Time.unscaledDeltaTime);

            if (!changed) return;

            Status = _filter.Current;
            Debug.Log($"[ARLT] Tracking thay đổi: {Status}");
            StatusChanged?.Invoke(Status);
        }

        private void OnDisable()
        {
            var previous = Status;
            _filter.Reset();
            Status = TrackingStatus.NotAvailable;
            if (previous != TrackingStatus.NotAvailable)
            {
                Debug.Log($"[ARLT] Tracking thay đổi: {Status}");
                StatusChanged?.Invoke(Status);
            }
        }
    }
}
