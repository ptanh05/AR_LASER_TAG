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
        [Tooltip("Hạng trên bảng xếp hạng chung; ẩn ở chế độ không xếp hạng.")]
        [SerializeField] private TMP_Text _onlineText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _accuracyText;
        [SerializeField] private TMP_Text _shotsText;
        [SerializeField] private TMP_Text _bossText;
        [SerializeField] private TMP_Text _bossLabelText;
        [SerializeField] private XpStrip _xp;
        [SerializeField] private Button _againButton;
        [SerializeField] private Button _leaderboardButton;
        [SerializeField] private Button _homeButton;

        private MatchMode _ranked;
        private int _request;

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
            _ranked = match.Mode;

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
            _ranked = null;
        }

        protected override void OnSetup() => Context.Online.Changed += OnOnlineChanged;

        private void OnDestroy()
        {
            if (Context != null) Context.Online.Changed -= OnOnlineChanged;
        }

        private void OnOnlineChanged()
        {
            if (IsOpen) Refresh();
        }

        protected override void Refresh()
        {
            // Hạng đang tải cho ván trước không còn được dùng.
            int request = ++_request;
            _onlineText.gameObject.SetActive(_ranked != null);
            if (_ranked == null) return;
            if (!Context.Online.Enabled) _onlineText.text = Texts.Get("result.online_off");
            else if (Context.Online.IsWaiting(_ranked.Id)) _onlineText.text = Texts.Get("result.online_waiting");
            else
            {
                _onlineText.text = Texts.Get("result.online_loading");
                Context.Online.LoadBoard(_ranked.Id, board =>
                {
                    if (request != _request) return;
                    _onlineText.text = board == null ? Texts.Get("result.online_failed")
                        : board.MyRank > 0 ? Texts.Format("result.online_rank", board.MyRank)
                        : Texts.Get("result.online_none");
                });
            }
        }
    }
}
