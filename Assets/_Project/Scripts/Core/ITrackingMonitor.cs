using System;

namespace ARLaserTag.Core
{
    /// <summary>Theo dõi chất lượng tracking đã được lọc nhiễu.</summary>
    public interface ITrackingMonitor
    {
        TrackingStatus Status { get; }

        event Action<TrackingStatus> StatusChanged;
    }
}
