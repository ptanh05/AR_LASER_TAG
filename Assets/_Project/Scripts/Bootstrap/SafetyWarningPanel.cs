using System;
using ARLaserTag.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>
    /// Cảnh báo an toàn bắt buộc trước khi bắt đầu phiên AR.
    /// Người dùng phải nhấn "Đã hiểu" để tiếp tục.
    /// </summary>
    public sealed class SafetyWarningPanel : UiScreen
    {
        [SerializeField] private Button _acceptButton;
        [SerializeField] private Button _privacyButton;

        public Button PrivacyButton => _privacyButton;

        public event Action Accepted;

        protected override void Awake()
        {
            base.Awake();
            _acceptButton.onClick.AddListener(() => Accepted?.Invoke());
        }
    }
}
