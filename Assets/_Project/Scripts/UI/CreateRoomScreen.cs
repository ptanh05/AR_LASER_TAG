using System;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Chọn luật chơi rồi mở phòng trên máy này.</summary>
    public sealed class CreateRoomScreen : MenuScreen
    {
        [SerializeField] private MultiplayerSettings _settings;
        [Tooltip("Mỗi nút ứng với một giá trị của RoomMode, theo thứ tự.")]
        [SerializeField] private ChoiceRow _modes;
        [SerializeField] private TMP_Text _modeText;
        [Tooltip("Luật khi người chơi đấu với nhau.")]
        [SerializeField] private GameObject _versusRules;
        [SerializeField] private ChoiceRow _durations;
        [SerializeField] private ChoiceRow _killLimits;
        [Tooltip("Luật khi chơi Sinh Tồn.")]
        [SerializeField] private GameObject _survivalRules;
        [SerializeField] private ChoiceRow _waves;
        [SerializeField] private Button _createButton;

        public ChoiceRow Modes => _modes;
        public ChoiceRow Durations => _durations;
        public ChoiceRow KillLimits => _killLimits;
        public ChoiceRow Waves => _waves;
        public Button CreateButton => _createButton;

        public event Action<RoomRules> CreateRequested;

        protected override void OnSetup()
        {
            var modes = (RoomMode[])Enum.GetValues(typeof(RoomMode));
            _modes.Changed += index => ShowMode(modes[index]);
            _modes.Setup(modes.Select(m => RoomTexts.ModeName(Texts, m)).ToList(), 0);
            IReadOnlyList<int> durations = _settings.DurationsSeconds;
            IReadOnlyList<int> limits = _settings.KillLimits;
            _durations.Setup(durations.Select(s => Texts.Format("room.minutes", s / 60)).ToList(), 1);
            _killLimits.Setup(limits.Select(k => RoomTexts.KillLimit(Texts, k)).ToList(), 1);
            IReadOnlyList<int> waves = _settings.Survival.WaveOptions;
            _waves.Setup(waves.Select(w => Texts.Format("room.waves", w)).ToList(), 1);
            _createButton.onClick.AddListener(() => CreateRequested?.Invoke(modes[_modes.Selected] == RoomMode.Survival
                ? new RoomRules(0, 0, RoomMode.Survival, waves[_waves.Selected])
                : new RoomRules(durations[_durations.Selected], limits[_killLimits.Selected], modes[_modes.Selected])));
        }

        private void ShowMode(RoomMode mode)
        {
            _modeText.text = RoomTexts.ModeDescription(Texts, mode);
            _versusRules.SetActive(mode != RoomMode.Survival);
            _survivalRules.SetActive(mode == RoomMode.Survival);
        }
    }
}
