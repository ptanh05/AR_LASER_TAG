using System;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    public sealed class SettingsScreen : MenuScreen
    {
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private TMP_Text _musicText;
        [SerializeField] private Slider _soundSlider;
        [SerializeField] private TMP_Text _soundText;
        [SerializeField] private Toggle _hapticsToggle;
        [SerializeField] private Toggle _leftHandedToggle;
        [SerializeField] private Toggle _diagnosticsToggle;
        [SerializeField] private Toggle _onlineToggle;
        [SerializeField] private Button _licensesButton;
        [SerializeField] private Button _privacyButton;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _reviewTutorialButton;
        [SerializeField] private TMP_Text _versionText;

        public Button LicensesButton => _licensesButton;
        public Button PrivacyButton => _privacyButton;
        public Button ResetButton => _resetButton;
        public Button ReviewTutorialButton => _reviewTutorialButton;

        /// <summary>Muốn bật hoặc tắt bảng xếp hạng trên mạng. Công tắc chỉ đổi khi người chơi đã xác nhận.</summary>
        public event Action<bool> OnlineToggled;

        protected override void OnSetup()
        {
            PlayerDataService player = Context.Player;
            _musicSlider.onValueChanged.AddListener(v => { player.EditOptions(o => o.musicVolume = v); Refresh(); });
            _soundSlider.onValueChanged.AddListener(v => { player.EditOptions(o => o.soundVolume = v); Refresh(); });
            _hapticsToggle.onValueChanged.AddListener(on => player.EditOptions(o => o.haptics = on));
            _leftHandedToggle.onValueChanged.AddListener(on => player.EditOptions(o => o.leftHanded = on));
            _diagnosticsToggle.onValueChanged.AddListener(on => player.EditOptions(o => o.diagnostics = on));
            _onlineToggle.onValueChanged.AddListener(on =>
            {
                _onlineToggle.SetIsOnWithoutNotify(!on);
                OnlineToggled?.Invoke(on);
            });
            _versionText.text = Texts.Format("settings.version", Application.version);
        }

        protected override void Refresh()
        {
            PlayerOptions options = Context.Player.Options;
            _musicSlider.SetValueWithoutNotify(options.musicVolume);
            _soundSlider.SetValueWithoutNotify(options.soundVolume);
            _musicText.text = Texts.Format("format.percent", options.musicVolume * 100f);
            _soundText.text = Texts.Format("format.percent", options.soundVolume * 100f);
            _hapticsToggle.SetIsOnWithoutNotify(options.haptics);
            _leftHandedToggle.SetIsOnWithoutNotify(options.leftHanded);
            _diagnosticsToggle.SetIsOnWithoutNotify(options.diagnostics);
            _onlineToggle.SetIsOnWithoutNotify(options.onlineRanking);
        }

        // Thanh trượt đổi liên tục nên chỉ ghi ra file khi rời màn hình.
        private void OnDisable() => Context?.Player.Flush();
    }
}
