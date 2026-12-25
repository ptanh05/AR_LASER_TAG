using ARLaserTag.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    public sealed class ResultScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _modeText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _accuracyText;
        [SerializeField] private TMP_Text _shotsText;
        [SerializeField] private TMP_Text _bossText;
        [SerializeField] private Button _againButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _homeButton;

        public Button AgainButton => _againButton;
        public Button LeaderboardButton => _leaderboardButton;
        public Button HomeButton => _homeButton;

        /// <param name="rank">Hạng trong bảng điểm; 0 nếu không vào bảng.</param>
        /// <param name="previousBest">Điểm cao nhất trước ván này; 0 nếu chưa có.</param>
        public void SetResult(PracticeMatch match, int rank, int previousBest)
        {
            _modeText.text = Context.ModeName(match.Mode);
            _scoreText.text = match.Score.ToString("N0", TextCatalog.Numbers);
            _rankText.text = rank == 1 && previousBest > 0 ? Texts.Format("result.record", previousBest)
                : rank == 1 ? Texts.Get("result.first_record")
                : rank > 0 ? Texts.Format("result.rank", rank, previousBest)
                : Texts.Format("result.no_rank", previousBest);
            _killsText.text = match.Kills.ToString("N0", TextCatalog.Numbers);
            _accuracyText.text = Texts.Format("format.percent", match.Accuracy * 100f);
            _shotsText.text = Texts.Format("result.shots", match.ShotsHit, match.ShotsFired);
            _bossText.text = Texts.Get(match.BossDefeated ? "result.boss_defeated" : "result.boss_alive");
        }
    }
}
