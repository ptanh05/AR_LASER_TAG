using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Menu mở giữa trận nhiều người. Trận vẫn tiếp tục khi menu đang mở.</summary>
    public sealed class MatchMenuScreen : MenuScreen
    {
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _leaveButton;

        public Button ResumeButton => _resumeButton;
        public Button SettingsButton => _settingsButton;
        public Button LeaveButton => _leaveButton;
    }
}
