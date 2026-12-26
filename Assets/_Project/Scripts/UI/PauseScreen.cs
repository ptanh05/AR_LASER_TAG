using ARLaserTag.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    public sealed class PauseScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _detailText;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _arenaButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _homeButton;

        public Button ResumeButton => _resumeButton;
        public Button RestartButton => _restartButton;
        public Button ArenaButton => _arenaButton;
        public Button SettingsButton => _settingsButton;
        public Button HomeButton => _homeButton;

        public void SetMatch(PracticeMatch match)
        {
            string mode = Context.ModeName(match.Mode);
            _detailText.text = match.Mode.IsTimed
                ? Texts.Format("pause.detail", mode, TextCatalog.Clock(Mathf.CeilToInt(match.TimeRemaining)), match.Score)
                : Texts.Format("pause.detail_free", mode, match.Score);
        }

        public void SetTutorial() => _detailText.text = Texts.Get("pause.detail_tutorial");

        /// <summary>Cập nhật dòng chi tiết cho ván Sinh Tồn một mình đang tạm dừng.</summary>
        public void SetMatch(SurvivalRun run)
        {
            // Đợt đang chơi = Waves đã vượt + 1
            _detailText.text = Texts.Format("pause.detail_waves",
                Context.ModeName(run.Mode), run.Waves + 1, run.Kills);
        }
    }
}
