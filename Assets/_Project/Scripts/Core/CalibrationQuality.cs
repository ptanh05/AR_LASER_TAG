namespace ARLaserTag.Core
{
    /// <summary>
    /// Mức dao động giữa các mẫu của một lần quét. Đây KHÔNG phải sai số thật:
    /// các mẫu có thể rất sát nhau mà vẫn cùng lệch. Sai số thật nằm ở <see cref="MarkerCheckResult"/>.
    /// </summary>
    public readonly struct CalibrationQuality
    {
        public CalibrationQuality(
            int sampleCount, int usedSampleCount, float positionSpreadMeters, float yawSpreadDegrees)
        {
            SampleCount = sampleCount;
            UsedSampleCount = usedSampleCount;
            PositionSpreadMeters = positionSpreadMeters;
            YawSpreadDegrees = yawSpreadDegrees;
        }

        /// <summary>Tổng số mẫu đã lấy.</summary>
        public int SampleCount { get; }

        /// <summary>Số mẫu còn lại sau khi bỏ mẫu lệch.</summary>
        public int UsedSampleCount { get; }

        /// <summary>Căn trung bình bình phương khoảng cách từ các mẫu được dùng đến vị trí trung bình.</summary>
        public float PositionSpreadMeters { get; }

        /// <summary>Căn trung bình bình phương độ lệch góc của các mẫu được dùng so với góc trung bình.</summary>
        public float YawSpreadDegrees { get; }
    }
}
