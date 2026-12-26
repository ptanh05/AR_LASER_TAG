using System;

namespace ARLaserTag.Core
{
    /// <summary>Đặt gốc sân bằng marker A hoặc ngay trên mặt sàn, đo sai số thật bằng marker B và đo độ trôi của gốc sân.</summary>
    public interface IArenaCalibrationService
    {
        CalibrationPhase Phase { get; }
        CalibrationFailureReason FailureReason { get; }

        /// <summary>Vì sao marker đang tìm chưa lấy mẫu được. Có nghĩa khi đang tìm hoặc lấy mẫu (A hoặc B).</summary>
        MarkerViewIssue ViewIssue { get; }

        /// <summary>Số mẫu đã lấy trong lần quét đang chạy (A hoặc B).</summary>
        int SampleCount { get; }
        int TargetSampleCount { get; }

        /// <summary>Độ dao động mẫu của lần căn chỉnh gần nhất; null nếu chưa căn chỉnh xong lần nào.</summary>
        CalibrationQuality? Quality { get; }

        MarkerCheckPhase CheckPhase { get; }

        /// <summary>Loại của phép đo đang chạy hoặc gần nhất.</summary>
        MarkerCheckKind CheckKind { get; }

        /// <summary>Lý do phép đo gần nhất hỏng; None nếu chưa kiểm tra, đang chạy hoặc đã đo được.</summary>
        CalibrationFailureReason CheckFailureReason { get; }

        /// <summary>Kết quả đo marker B gần nhất của gốc sân hiện tại; null nếu chưa đo.</summary>
        MarkerCheckResult? LastCheck { get; }

        /// <summary>Độ trôi đo gần nhất của gốc sân hiện tại; null nếu chưa đo.</summary>
        DriftResult? LastDrift { get; }

        /// <summary>
        /// Vừa phục hồi sau khi mất theo dõi và chưa kiểm tra lại, nên gốc sân có thể đã lệch.
        /// Luôn false khi sân đặt trên sàn, vì khi đó không có marker nào để kiểm tra.
        /// </summary>
        bool VerificationSuggested { get; }

        /// <summary>Camera đang nhìn vào mặt sàn đã phát hiện, tức <see cref="PlaceOnFloor"/> dùng được.</summary>
        bool FloorInView { get; }

        /// <summary>
        /// Gốc sân hiện tại lấy từ marker A. False khi sân đặt trên sàn: gốc đó chỉ có nghĩa trên máy này,
        /// không dùng chung được với máy khác.
        /// </summary>
        bool OriginFromMarker { get; }

        /// <summary>Gọi sau khi <see cref="Phase"/> và <see cref="FailureReason"/> đã được cập nhật.</summary>
        event Action<CalibrationPhase> PhaseChanged;

        /// <summary>Gọi khi bất kỳ thuộc tính nào ở trên thay đổi; dùng để làm mới giao diện.</summary>
        event Action Changed;

        /// <summary>Gọi mỗi khi đo xong marker B, sau khi <see cref="LastCheck"/> được cập nhật.</summary>
        event Action<MarkerCheckResult> MarkerChecked;

        /// <summary>Gọi mỗi khi đo xong độ trôi, sau khi <see cref="LastDrift"/> được cập nhật.</summary>
        event Action<DriftResult> DriftMeasured;

        /// <summary>
        /// Bắt đầu hoặc làm lại việc căn chỉnh; gốc sân cũ bị bỏ. Trả về false và không làm gì
        /// khi đang tìm marker, đang lấy mẫu hoặc đang mất theo dõi.
        /// </summary>
        bool StartCalibration();

        /// <summary>
        /// Đặt gốc sân ngay trên mặt sàn dưới chân người chơi, hướng theo camera; không cần marker.
        /// Gốc sân cũ bị bỏ. Trả về false và không làm gì khi chưa nhìn thấy sàn, đang lấy mẫu
        /// hoặc đang mất theo dõi.
        /// </summary>
        bool PlaceOnFloor();

        /// <summary>
        /// Như <see cref="PlaceOnFloor"/> nhưng không đòi thấy sàn: chưa thấy thì đoán theo độ cao cầm máy.
        /// Dùng để tự đặt sân cho người chơi một mình. Trả về false khi máy chưa theo dõi tốt,
        /// đang lấy mẫu hoặc đang mất theo dõi.
        /// </summary>
        bool PlaceAroundPlayer();

        /// <summary>
        /// Bắt đầu đo marker B. Trả về false và không làm gì nếu chưa căn chỉnh xong
        /// hoặc đang có một lần đo khác.
        /// </summary>
        /// <param name="tapeDistanceMeters">Khoảng cách A–B đo bằng thước, phải lớn hơn 0.</param>
        bool StartMarkerCheck(float tapeDistanceMeters);

        /// <summary>
        /// Quét lại marker A để đo độ trôi; gốc sân giữ nguyên. Marker A phải còn nằm đúng chỗ cũ.
        /// Điều kiện như <see cref="StartMarkerCheck"/>.
        /// </summary>
        bool StartDriftCheck();
    }
}
