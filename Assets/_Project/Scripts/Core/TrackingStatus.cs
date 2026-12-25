using System;

namespace ARLaserTag.Core
{
    public enum TrackingQuality
    {
        /// <summary>Phiên AR chưa chạy nên chưa có dữ liệu theo dõi.</summary>
        NotAvailable,

        /// <summary>Phiên AR đang chạy nhưng vị trí hiện tại không đáng tin.</summary>
        Lost,
        Good
    }

    public enum TrackingIssue
    {
        None,
        Initializing,
        Relocalizing,
        InsufficientLight,
        InsufficientFeatures,
        ExcessiveMotion,
        CameraUnavailable,
        Unknown
    }

    /// <summary>Chất lượng theo dõi vị trí tại một thời điểm, độc lập với AR Foundation.</summary>
    public readonly struct TrackingStatus : IEquatable<TrackingStatus>
    {
        public static readonly TrackingStatus NotAvailable = new(TrackingQuality.NotAvailable, TrackingIssue.None);
        public static readonly TrackingStatus Good = new(TrackingQuality.Good, TrackingIssue.None);

        public TrackingStatus(TrackingQuality quality, TrackingIssue issue)
        {
            Quality = quality;
            Issue = issue;
        }

        public TrackingQuality Quality { get; }
        public TrackingIssue Issue { get; }

        public static TrackingStatus Lost(TrackingIssue issue) => new(TrackingQuality.Lost, issue);

        public bool Equals(TrackingStatus other) => Quality == other.Quality && Issue == other.Issue;
        public override bool Equals(object obj) => obj is TrackingStatus other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Quality, (int)Issue);
        public override string ToString() => $"{Quality}/{Issue}";

        public static bool operator ==(TrackingStatus left, TrackingStatus right) => left.Equals(right);
        public static bool operator !=(TrackingStatus left, TrackingStatus right) => !left.Equals(right);
    }
}
