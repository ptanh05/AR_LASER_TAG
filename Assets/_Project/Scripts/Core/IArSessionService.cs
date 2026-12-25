using System;

namespace ARLaserTag.Core
{
    /// <summary>Khởi động và báo trạng thái phiên AR.</summary>
    public interface IArSessionService
    {
        ArSessionPhase Phase { get; }
        ArFailureReason FailureReason { get; }

        /// <summary>Gọi sau khi <see cref="Phase"/> và <see cref="FailureReason"/> đã được cập nhật.</summary>
        event Action<ArSessionPhase> PhaseChanged;

        /// <summary>Bắt đầu lần đầu. Không làm gì nếu phiên đã được bắt đầu.</summary>
        void Begin();

        /// <summary>Thử lại từ đầu. Chỉ có tác dụng khi đang ở <see cref="ArSessionPhase.Failed"/>.</summary>
        void Retry();
    }
}
