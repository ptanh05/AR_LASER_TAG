using UnityEngine.XR.ARFoundation;

namespace ARLaserTag.AR
{
    /// <summary>Kết luận điện thoại có chạy được AR không từ câu trả lời của dịch vụ AR.</summary>
    public static class ArSupportCheck
    {
        public static bool NeedsInstall(ARSessionState state) =>
            // Installing: lần chạy trước bị tắt giữa chừng nhưng việc cài đặt vẫn đang tiếp tục.
            state == ARSessionState.NeedsInstall || state == ARSessionState.Installing;

        /// <summary>
        /// Khi chưa có dịch vụ AR, ARCore trả lời "cần cài" cả với máy không nằm trong danh sách hỗ trợ.
        /// Máy thiếu con quay hồi chuyển thì cài xong cũng không chạy được, nên báo ngay thay vì mời cài.
        /// </summary>
        public static bool IsSupported(ARSessionState state, bool hasGyroscope)
        {
            if (state == ARSessionState.None || state == ARSessionState.Unsupported) return false;
            return hasGyroscope || !NeedsInstall(state);
        }
    }
}
