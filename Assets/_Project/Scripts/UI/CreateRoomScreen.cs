using System;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Chọn luật chơi rồi mở phòng trên máy này.</summary>
    public sealed class CreateRoomScreen : MenuScreen
    {
        [SerializeField] private MultiplayerSettings _settings;
        [SerializeField] private ChoiceRow _durations;
        [SerializeField] private ChoiceRow _killLimits;
        [SerializeField] private Button _createButton;

        public ChoiceRow Durations => _durations;
        public ChoiceRow KillLimits => _killLimits;
        public Button CreateButton => _createButton;

        public event Action<RoomRules> CreateRequested;

        /// <summary>Chữ cho giới hạn điểm hạ; 0 là không giới hạn.</summary>
        public static string KillLimitText(TextCatalog texts, int limit) =>
            limit > 0 ? texts.Format("room.kill_limit", limit) : texts.Get("room.no_kill_limit");

        protected override void OnSetup()
        {
            IReadOnlyList<int> durations = _settings.DurationsSeconds;
            IReadOnlyList<int> limits = _settings.KillLimits;
            _durations.Setup(durations.Select(s => Texts.Format("room.minutes", s / 60)).ToList(), 1);
            _killLimits.Setup(limits.Select(k => KillLimitText(Texts, k)).ToList(), 1);
            _createButton.onClick.AddListener(() => CreateRequested?.Invoke(
                new RoomRules(durations[_durations.Selected], limits[_killLimits.Selected])));
        }
    }
}
