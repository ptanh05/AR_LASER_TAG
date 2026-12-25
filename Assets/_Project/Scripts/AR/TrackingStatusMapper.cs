using ARLaserTag.Core;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARLaserTag.AR
{
    /// <summary>Chuyển đổi trạng thái ARFoundation sang <see cref="TrackingStatus"/> nội bộ.</summary>
    public static class TrackingStatusMapper
    {
        public static TrackingStatus Map(ARSessionState state, NotTrackingReason reason)
        {
            switch (state)
            {
                case ARSessionState.SessionTracking:
                    return TrackingStatus.Good;

                case ARSessionState.SessionInitializing:
                    return TrackingStatus.Lost(MapReason(reason));

                default:
                    return TrackingStatus.NotAvailable;
            }
        }

        private static TrackingIssue MapReason(NotTrackingReason reason)
        {
            switch (reason)
            {
                case NotTrackingReason.None:
                    return TrackingIssue.Initializing;
                case NotTrackingReason.Initializing:
                    return TrackingIssue.Initializing;
                case NotTrackingReason.Relocalizing:
                    return TrackingIssue.Relocalizing;
                case NotTrackingReason.InsufficientLight:
                    return TrackingIssue.InsufficientLight;
                case NotTrackingReason.InsufficientFeatures:
                    return TrackingIssue.InsufficientFeatures;
                case NotTrackingReason.ExcessiveMotion:
                    return TrackingIssue.ExcessiveMotion;
                case NotTrackingReason.Unsupported:
                    return TrackingIssue.Unknown;
                case NotTrackingReason.CameraUnavailable:
                    return TrackingIssue.CameraUnavailable;
                default:
                    return TrackingIssue.Unknown;
            }
        }
    }
}
