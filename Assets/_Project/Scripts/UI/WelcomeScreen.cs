using System;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Màn hình chào, chỉ hiện ở lần mở game đầu tiên: đặt tên và chọn ảnh đại diện. Không có tài khoản hay mật khẩu.
    /// </summary>
    public sealed class WelcomeScreen : MenuScreen
    {
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private Image _avatar;
        [SerializeField] private AvatarPicker _picker;
        [SerializeField] private TMP_InputField _nameInput;
        [SerializeField] private Button _startButton;

        // Chỉ lưu khi bấm Bắt đầu, để thoát giữa chừng thì lần sau vẫn được chào.
        private int _avatarIndex;

        /// <summary>Tên và ảnh đã được lưu.</summary>
        public event Action Finished;

        protected override void OnSetup()
        {
            _avatarIndex = Context.Player.Avatar;
            _nameInput.characterLimit = PlayerDataService.MaxNameLength;
            _nameInput.onEndEdit.AddListener(CleanInput);
            _picker.Setup(index =>
            {
                _avatarIndex = index;
                ShowAvatar();
            });
            _startButton.onClick.AddListener(() =>
            {
                Context.Player.FinishWelcome(_nameInput.text, _avatarIndex);
                Finished?.Invoke();
            });
        }

        protected override void Refresh() => ShowAvatar();

        private void ShowAvatar()
        {
            _avatar.sprite = _avatars.Get(_avatarIndex);
            _picker.Show(_avatarIndex);
        }

        // Cho thấy ngay tên sẽ được lưu; không còn chữ nào dùng được thì hiện lại lời mời nhập tên.
        private void CleanInput(string name)
        {
            string clean = PlayerDataService.CleanName(name);
            _nameInput.SetTextWithoutNotify(clean == PlayerDataService.DefaultName ? "" : clean);
        }
    }
}
