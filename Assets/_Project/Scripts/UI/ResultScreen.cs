using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    public sealed class ResultScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _scoreLabelText;
        [SerializeField] private TMP_Text _modeText;
        [SerializeField] private TMP_Text _scoreText;
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _accuracyText;
        [SerializeField] private TMP_Text _shotsText;
        [SerializeField] private TMP_Text _bossText;
        [SerializeField] private TMP_Text _bossLabelText;
        [SerializeField] private XpStrip _xp;
        [SerializeField] private Button _againButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _homeButton;

        public Button AgainButton => _againButton;
        public Button LeaderboardButton => _leaderboardButton;
        public Button HomeButton => _homeButton;

        public void SetProgress(ProgressReport report) => _xp.Show(Texts, report);

        /// <param name="rank">Hạng trong bảng điểm; 0 nếu không vào bảng.</param>
        /// <param name="previousBest">Điểm cao nhất trước ván này; 0 nếu chưa có.</param>
        public void SetResult(PracticeMatch match, int rank, int previousBest)
        {
            // Khôi phục tiêu đề và nhãn điểm (có thể đã bị đổi bởi SetResult(SurvivalRun)).
            _titleText.text = Texts.Get("result.title");
            _scoreLabelText.text = Texts.Get("result.score");
            _bossLabelText.text = Texts.Get("result.boss");
            _leaderboardButton.gameObject.SetActive(true);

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

        /// <summary>
        /// Hiện kết quả ván Sinh Tồn một mình. Ẩn nút Bảng xếp hạng; nút Chơi lại vẫn hoạt động.
        /// </summary>
        /// <param name="run">Dữ liệu ván vừa chơi.</param>
        /// <param name="previousBest">Kỷ lục đợt trước ván này; 0 nếu chưa có.</param>
        public void SetResult(SurvivalRun run, int previousBest)
        {
            _titleText.text = Texts.Get("survival_solo.result_title");
            _scoreLabelText.text = Texts.Get("survival_solo.result_wave");
            _modeText.text = Context.ModeName(run.Mode);
            _scoreText.text = run.Waves.ToString("N0", TextCatalog.Numbers);

            if (run.Waves == 0)
                _rankText.text = Texts.Get("survival_solo.result_encourage");
            else if (previousBest == 0)
                _rankText.text = Texts.Get("survival_solo.result_first_record");
            else if (run.Waves > previousBest)
                _rankText.text = Texts.Format("survival_solo.result_record", previousBest);
            else
                _rankText.text = Texts.Format("survival_solo.result_hold", previousBest);

            _killsText.text = run.Kills.ToString("N0", TextCatalog.Numbers);
            _accuracyText.text = Texts.Format("format.percent", run.Accuracy * 100f);
            _shotsText.text = Texts.Format("result.shots", run.Hits, run.Shots);
            _bossLabelText.text = Texts.Get("result.time");
            _bossText.text = TextCatalog.Clock(Mathf.RoundToInt(run.Seconds));

            // Ẩn bảng xếp hạng; HorizontalLayoutGroup tự dàn lại hai nút còn lại.
            _leaderboardButton.gameObject.SetActive(false);
        }
    }
}
