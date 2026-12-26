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
        [SerializeField] private ChoiceRow _durations;
        [SerializeField] private ChoiceRow _killLimits;
        [SerializeField] private Button _createButton;

        public ChoiceRow Modes => _modes;
        public ChoiceRow Durations => _durations;
        public ChoiceRow KillLimits => _killLimits;
        public Button CreateButton => _createButton;

        public event Action<RoomRules> CreateRequested;

        protected override void OnSetup()
        {
            var modes = (RoomMode[])Enum.GetValues(typeof(RoomMode));
            _modes.Changed += index => _modeText.text = RoomTexts.ModeDescription(Texts, modes[index]);
            _modes.Setup(modes.Select(m => RoomTexts.ModeName(Texts, m)).ToList(), 0);
            IReadOnlyList<int> durations = _settings.DurationsSeconds;
            IReadOnlyList<int> limits = _settings.KillLimits;
            _durations.Setup(durations.Select(s => Texts.Format("room.minutes", s / 60)).ToList(), 1);
            _killLimits.Setup(limits.Select(k => RoomTexts.KillLimit(Texts, k)).ToList(), 1);
            _createButton.onClick.AddListener(() => CreateRequested?.Invoke(
                new RoomRules(durations[_durations.Selected], limits[_killLimits.Selected], modes[_modes.Selected])));
        }
    }
}
