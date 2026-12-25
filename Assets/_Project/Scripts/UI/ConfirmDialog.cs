using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Hộp thoại hỏi lại trước một việc khó hoàn tác, hoặc báo một tin.</summary>
    public sealed class ConfirmDialog : MenuScreen
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private TMP_Text _confirmLabel;
        [SerializeField] private Button _cancelButton;

        private Action _onConfirmed;

        /// <summary>Người chơi đã chọn; bên mở hộp thoại phải đóng nó.</summary>
        public event Action Answered;

        /// <summary>Đặt câu hỏi, với chữ lấy từ các khóa {key}.title, {key}.body và {key}.ok.</summary>
        /// <param name="onConfirmed">Việc làm khi đồng ý; null nghĩa là chỉ báo tin, không có nút hủy.</param>
        public void SetQuestion(string key, Action onConfirmed)
        {
            _onConfirmed = onConfirmed;
            _titleText.text = Texts.Get(key + ".title");
            _bodyText.text = Texts.Get(key + ".body");
            _confirmLabel.text = Texts.Get(key + ".ok");
            _cancelButton.gameObject.SetActive(onConfirmed != null);
        }

        protected override void OnSetup()
        {
            _cancelButton.onClick.AddListener(() => Answered?.Invoke());
            _confirmButton.onClick.AddListener(() =>
            {
                Action action = _onConfirmed;
                Answered?.Invoke();
                action?.Invoke();
            });
        }
    }
}
