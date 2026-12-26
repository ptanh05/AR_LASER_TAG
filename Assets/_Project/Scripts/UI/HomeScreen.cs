using System;
using System.Collections.Generic;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    public sealed class HomeScreen : MenuScreen
    {
        [SerializeField] private Image _avatar;
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private TMP_Text _playDetailText;
        [SerializeField] private LevelBar _level;
        [SerializeField] private QuestRow[] _quests;

        [SerializeField] private Button _playButton;
        [SerializeField] private Button _versusButton;
        [SerializeField] private Button _practiceButton;
        [SerializeField] private Button _armoryButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _profileButton;
        [SerializeField] private Button _settingsButton;

        public Button PlayButton => _playButton;
        public Button VersusButton => _versusButton;
        public Button PracticeButton => _practiceButton;
        public Button ArmoryButton => _armoryButton;
        public Button LeaderboardButton => _leaderboardButton;
        public Button ProfileButton => _profileButton;
        public Button SettingsButton => _settingsButton;

        protected override void Refresh()
        {
            _avatar.sprite = _avatars.Get(Context.Player.Avatar);
            _nameText.text = Context.Player.Name;
            _level.Show(Texts, Context.Progress);
            IReadOnlyList<QuestStatus> quests = Context.Progress.Today(DateTime.Now);
            for (int i = 0; i < _quests.Length; i++) _quests[i].Show(Texts, quests[i]);

            MatchMode mode = Context.Matches.FindMode(Context.Player.LastMode);
            if (mode.IsSurvival)
            {
                int best = Context.Player.SoloSurvivalBestWave;
                _summaryText.text = Texts.Format("home.summary_survival_solo", Context.Player.Stats.matches, best);
            }
            else
            {
                int best = Context.Player.BestScore(mode.Id);
                _summaryText.text = Texts.Format("home.summary", Context.Player.Stats.matches, best);
            }
            _playDetailText.text = mode.IsTimed
                ? $"{Context.ModeName(mode)}  ·  {Context.Primary.DisplayName}, {Context.Secondary.DisplayName}"
                : Context.ModeName(mode);
        }

        // Để game ở đây qua đêm rồi mở lại thì nhiệm vụ đã sang ngày mới.
        private void OnApplicationPause(bool paused)
        {
            if (!paused && IsOpen) Refresh();
        }
    }
}
