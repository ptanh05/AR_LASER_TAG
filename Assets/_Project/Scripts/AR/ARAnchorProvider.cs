using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Tạo và quản lý <see cref="ARAnchor"/> qua <see cref="ARAnchorManager"/>.
    /// Triển khai <see cref="IArenaAnchorFactory"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARAnchorProvider : MonoBehaviour, IArenaAnchorFactory
    {
        [SerializeField] private ARAnchorManager _anchorManager;

        // Cờ để phát hiện component bị huỷ trong lúc đợi async.
        private bool _destroyed;

        // ── IArenaAnchorFactory ────────────────────────────────────────────

        /// <inheritdoc/>
        public void Create(Pose worldPose, Action<IArenaAnchor> onCompleted)
        {
            if (onCompleted == null) throw new ArgumentNullException(nameof(onCompleted));

            if (_anchorManager == null || !_anchorManager.isActiveAndEnabled)
            {
                onCompleted(null);
                return;
            }

            StartCreateAsync(worldPose, onCompleted);
        }

        // ── Unity lifecycle ────────────────────────────────────────────────

        private void OnDestroy()
        {
            _destroyed = true;
        }

        // ── Nội bộ ────────────────────────────────────────────────────────

        private async void StartCreateAsync(Pose worldPose, Action<IArenaAnchor> onCompleted)
        {
            Result<ARAnchor> result;
            try
            {
                result = await _anchorManager.TryAddAnchorAsync(worldPose);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARLT] Tạo anchor thất bại: {ex.Message}");
                if (!_destroyed)
                    onCompleted(null);
                return;
            }

            // Kiểm tra component bị huỷ trong lúc await.
            if (_destroyed)
            {
                // Gỡ anchor để không rò rỉ nếu đã tạo thành công.
                if (result.status.IsSuccess() && result.value != null)
                {
                    try
                    {
                        // _anchorManager có thể cũng đã bị huỷ; bỏ qua ngoại lệ.
                        if (_anchorManager != null)
                            _anchorManager.TryRemoveAnchor(result.value);
                    }
                    catch (Exception) { }
                }
                return;
            }

            if (!result.status.IsSuccess() || result.value == null)
            {
                Debug.LogWarning("[ARLT] TryAddAnchorAsync: trạng thái thất bại.");
                onCompleted(null);
                return;
            }

            onCompleted(new ArenaAnchorWrapper(result.value, _anchorManager));
        }

        // ── Lớp bọc IArenaAnchor ──────────────────────────────────────────

        private sealed class ArenaAnchorWrapper : IArenaAnchor
        {
            private ARAnchor _anchor;         // có thể là Unity null sau khi AR Foundation huỷ
            private ARAnchorManager _manager;
            private Pose _lastKnownPose;
            private bool _removed;

            public ArenaAnchorWrapper(ARAnchor anchor, ARAnchorManager manager)
            {
                _anchor = anchor;
                _manager = manager;
                _lastKnownPose = new Pose(anchor.transform.position, anchor.transform.rotation);
            }

            public Pose WorldPose
            {
                get
                {
                    // Cập nhật vị trí mới nhất khi anchor vẫn còn sống.
                    if (_anchor != null)
                        _lastKnownPose = new Pose(_anchor.transform.position, _anchor.transform.rotation);
                    return _lastKnownPose;
                }
            }

            public bool IsTracking
                => _anchor != null && _anchor.trackingState == TrackingState.Tracking;

            public void Remove()
            {
                if (_removed) return;
                _removed = true;
                if (_manager == null || _anchor == null) return;
                try
                {
                    // TryRemoveAnchor ném InvalidOperationException khi manager bị tắt.
                    if (_manager.isActiveAndEnabled)
                        _manager.TryRemoveAnchor(_anchor);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ARLT] Gỡ anchor thất bại: {ex.Message}");
                }
            }
        }
    }
}
