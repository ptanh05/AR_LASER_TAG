using System;
using ARLaserTag.Core;

namespace ARLaserTag.AR
{
    /// <summary>
    /// Hệ tọa độ sân đấu gắn vào một <see cref="IArenaAnchor"/>. Khung tọa độ được đọc lại từ
    /// anchor ở mỗi lần truy cập để theo kịp bất kỳ sự chỉnh tọa độ thế giới nào của ARCore.
    /// </summary>
    public sealed class ArenaCoordinateSystem : IArenaCoordinateSystem
    {
        private IArenaAnchor _anchor;
        private bool _reliable;

        // ── IArenaCoordinateSystem ─────────────────────────────────────────

        /// <inheritdoc/>
        public bool HasOrigin => _anchor != null;

        /// <inheritdoc/>
        public bool IsReliable => _reliable;

        /// <inheritdoc/>
        public ArenaFrame Frame
        {
            get
            {
                if (_anchor == null) return ArenaFrame.Identity;
                // Luôn tính lại từ anchor; không lưu cache vì tọa độ thế giới có thể thay đổi bất cứ lúc
                return ArenaFrame.FromPose(_anchor.WorldPose);
            }
        }

        // ── Điều khiển ────────────────────────────────────────────────────

        /// <summary>Trạng thái theo dõi của anchor; false khi chưa có gốc sân.</summary>
        public bool IsAnchorTracking => _anchor != null && _anchor.IsTracking;

        /// <summary>
        /// Đặt gốc sân vào <paramref name="anchor"/>. Nếu đang có anchor khác thì gỡ nó trước.
        /// Sau khi đặt, <see cref="HasOrigin"/> = true và <see cref="IsReliable"/> = true.
        /// </summary>
        public void SetOrigin(IArenaAnchor anchor)
        {
            if (anchor == null) throw new ArgumentNullException(nameof(anchor));
            if (_anchor != null && !ReferenceEquals(_anchor, anchor))
                _anchor.Remove();
            _anchor = anchor;
            _reliable = true;
        }

        /// <summary>
        /// Thay đổi trạng thái đáng tin. Bị bỏ qua (giữ false) khi chưa có gốc sân.
        /// </summary>
        public void SetReliable(bool reliable)
        {
            if (_anchor == null) return;
            _reliable = reliable;
        }

        /// <summary>Gỡ anchor; <see cref="HasOrigin"/> = false và <see cref="IsReliable"/> = false.</summary>
        public void Clear()
        {
            _anchor?.Remove();
            _anchor = null;
            _reliable = false;
        }
    }
}
