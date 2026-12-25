using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Nút giữ để tác động liên tục. Ngón tay trượt ra ngoài nút vẫn tính là đang giữ;
    /// nút bị khóa, bị ẩn hoặc ứng dụng mất focus thì coi như đã nhả.
    /// </summary>
    public sealed class HoldButton : Selectable
    {
        public bool IsHeld => IsPressed();
    }
}
