using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Đọc vị trí marker in giấy từ <see cref="ARTrackedImageManager"/>.
    /// ImageManager phải được tắt trong scene; <see cref="StartDetection"/> bật nó lên.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ARMarkerTracker : MonoBehaviour, IMarkerTracker
    {
        [SerializeField] private ARTrackedImageManager _imageManager;

        public void StartDetection()
        {
            _imageManager.enabled = true;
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
                worldPose = new Pose(image.transform.position, image.transform.rotation);
                return true;
            }

            return false;
        }
    }
}
