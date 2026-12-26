using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Đọc vị trí marker in giấy từ <see cref="ARTrackedImageManager"/>.
    /// ImageManager phải được tắt trong scene; chỉ bật giữa <see cref="StartDetection"/> và <see cref="StopDetection"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARMarkerTracker : MonoBehaviour, IMarkerTracker
    {
        [SerializeField] private ARTrackedImageManager _imageManager;

        // Bật lại nhận diện thì AR Foundation vẫn giữ ảnh của lần trước ở trạng thái Tracking với vị trí cũ,
        // nên chỉ tin những ảnh đã được cập nhật kể từ lần bật gần nhất.
        private readonly HashSet<TrackableId> _seenSinceStart = new HashSet<TrackableId>();

        public void StartDetection()
        {
            if (_imageManager.enabled) return;
            _seenSinceStart.Clear();
            _imageManager.enabled = true;
        }

        public void StopDetection()
        {
            // Khi đóng scene, ImageManager có thể bị hủy trước.
            if (_imageManager != null) _imageManager.enabled = false;
        }

        private void OnEnable() => _imageManager.trackablesChanged.AddListener(OnImagesChanged);

        private void OnDisable()
        {
            if (_imageManager != null) _imageManager.trackablesChanged.RemoveListener(OnImagesChanged);
        }

        private void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> changes)
        {
            foreach (ARTrackedImage image in changes.added) _seenSinceStart.Add(image.trackableId);
            foreach (ARTrackedImage image in changes.updated) _seenSinceStart.Add(image.trackableId);
        }

        public bool TryGetMarkerPose(string markerName, out Pose worldPose)
        {
            worldPose = Pose.identity;

            // Khi phiên AR dừng, các ảnh vẫn giữ trạng thái Tracking cũ, nên phải hỏi cả phiên AR.
            var state = ARSession.state;
            bool isSessionRunning = state == ARSessionState.SessionTracking || state == ARSessionState.SessionInitializing;
            if (!isSessionRunning || !_imageManager.isActiveAndEnabled) return false;

            // Đọc thẳng danh sách của AR Foundation: chỉ có vài marker, và không phải tự giữ
            // một bản sao có thể còn sót ảnh đã bị gỡ.
            foreach (var image in _imageManager.trackables)
            {
                if (image.trackingState != TrackingState.Tracking || image.referenceImage.name != markerName) continue;
                if (!_seenSinceStart.Contains(image.trackableId)) continue;
                worldPose = new Pose(image.transform.position, image.transform.rotation);
                return true;
            }

            return false;
        }
    }
}
