using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Hiển thị cảnh báo an toàn bắt buộc trước khi bắt đầu phiên AR.
    /// Người dùng phải nhấn "Đã hiểu" để tiếp tục.
    /// </summary>
    public sealed class SafetyWarningPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text _warningText;
        [SerializeField] Button _acceptButton;

        // Cảnh báo an toàn bằng tiếng Việt — không rút gọn.
        const string k_WarningText =
            "<b>CẢNH BÁO AN TOÀN</b>\n\n" +
            "• Nhìn xung quanh và dọn dẹp không gian trước khi chơi.\n" +
            "• Giữ khoảng cách ít nhất <b>1 mét</b> với những người xung quanh.\n" +
            "• <b>Không chạy</b> trong khi đang chơi.\n" +
            "• Tránh cầu thang, lòng đường và vỉa hè đông người.\n" +
            "• Trẻ em phải có <b>người lớn đi kèm và giám sát</b>.\n" +
            "• Dừng ngay và ngồi xuống nếu bạn cảm thấy <b>chóng mặt</b> hoặc buồn nôn.";

        Action _onAccepted;

        /// <summary>Hiển thị panel và đăng ký callback khi người dùng chấp nhận.</summary>
        public void Show(Action onAccepted)
        {
            _onAccepted = onAccepted;
            if (_warningText != null)
                _warningText.text = k_WarningText;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void Awake()
        {
            _acceptButton.onClick.AddListener(OnAccept);
        }

        void OnAccept()
        {
            Hide();
            var cb = _onAccepted;
            _onAccepted = null;
            cb?.Invoke();
        }
    }
}
