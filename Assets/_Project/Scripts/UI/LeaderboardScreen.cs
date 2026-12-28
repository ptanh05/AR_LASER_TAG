using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Bảng xếp hạng chung của mọi người chơi và mười điểm cao nhất trên máy này, theo từng chế độ tính giờ.</summary>
    public sealed class LeaderboardScreen : MenuScreen
    {
        private const int k_OnlineScope = 0;

        [Tooltip("Mỗi thẻ ứng với một chế độ tính giờ trong MatchSettings, theo thứ tự.")]
        [SerializeField] private Button[] _tabs;
        [SerializeField] private TMP_Text[] _tabLabels;
        [SerializeField] private GameObject[] _tabMarks;
        [Tooltip("Hai nút: mọi người, máy này.")]
        [SerializeField] private ChoiceRow _scopes;

        [Header("Trên máy này")]
        [SerializeField] private GameObject _localTable;
        [SerializeField] private RecordRow[] _rows;

        [Header("Mọi người")]
        [SerializeField] private GameObject _onlineTable;
        [SerializeField] private OnlineRowList _onlineList;
        [SerializeField] private GameObject _myPanel;
        [SerializeField] private TMP_Text _myNameText;
        [SerializeField] private TMP_Text _myRankText;
        [SerializeField] private TMP_Text _myScoreText;
        [SerializeField] private GameObject _waitingMessage;
        [Tooltip("Thay cho phần của người chơi khi họ chưa tham gia.")]
        [SerializeField] private GameObject _joinPanel;
        [SerializeField] private Button _joinButton;

        [Header("Thay cho bảng khi không có gì để hiện")]
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private TMP_Text _noteText;

        private readonly List<MatchMode> _modes = new List<MatchMode>();
        private int _tab;
        private int _request;

        /// <summary>Muốn gửi điểm lên bảng xếp hạng chung.</summary>
        public event Action JoinRequested;

        /// <summary>Chế độ của thẻ đang xem.</summary>
        public string ModeId => _modes[_tab].Id;

        /// <summary>Chọn thẻ sẽ hiện khi mở; chế độ không xếp hạng thì giữ thẻ cũ.</summary>
        public void SelectMode(string modeId)
        {
            int index = _modes.FindIndex(m => m.Id == modeId);
            if (index >= 0) _tab = index;
        }

        protected override void OnSetup()
        {
            foreach (MatchMode mode in Context.Matches.Modes)
                if (mode.IsTimed) _modes.Add(mode);
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;
                _tabLabels[i].text = Context.ModeName(_modes[i]);
                _tabs[i].onClick.AddListener(() =>
                {
                    _tab = index;
                    Refresh();
                });
            }
            _scopes.Setup(new[] { Texts.Get("leaderboard.online"), Texts.Get("leaderboard.local") }, k_OnlineScope);
            _scopes.Changed += _ => Refresh();
            _retryButton.onClick.AddListener(Refresh);
            _joinButton.onClick.AddListener(() => JoinRequested?.Invoke());
            Context.Online.Changed += OnOnlineChanged;
        }

        private void OnDestroy()
        {
            if (Context != null) Context.Online.Changed -= OnOnlineChanged;
        }

        protected override void Refresh()
        {
            // Bảng đang tải cho lựa chọn trước không còn được dùng.
            int request = ++_request;
            for (int i = 0; i < _tabMarks.Length; i++) _tabMarks[i].SetActive(i == _tab);
            _localTable.SetActive(false);
            _onlineTable.SetActive(false);
            _myPanel.SetActive(false);
            _joinPanel.SetActive(false);

            if (_scopes.Selected != k_OnlineScope)
            {
                ShowLocal();
                return;
            }
            bool joined = Context.Online.Enabled;
            _noteText.text = Texts.Get(joined ? "leaderboard.online_note" : "leaderboard.join_note");
            _joinPanel.SetActive(!joined);
            if (joined) ShowMe(null);
            ShowMessage(Texts.Get("leaderboard.loading"));
            Context.Online.LoadBoard(ModeId, board =>
            {
                if (request == _request) ShowOnline(board);
            });
        }

        private void OnOnlineChanged()
        {
            if (IsOpen && _scopes.Selected == k_OnlineScope) Refresh();
        }

        private void ShowLocal()
        {
            _noteText.text = Texts.Get("leaderboard.note");
            List<MatchRecord> records = Context.Player.Records(ModeId);
            if (records.Count == 0)
            {
                ShowMessage(Texts.Get("leaderboard.empty"));
                return;
            }
            HideMessage();
            _localTable.SetActive(true);
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < records.Count;
                _rows[i].gameObject.SetActive(used);
                if (used) _rows[i].Show(i + 1, records[i], Texts);
            }
        }

        private void ShowOnline(OnlineBoard board)
        {
            if (board == null)
            {
                ShowMessage(Texts.Get("leaderboard.failed"), canRetry: true);
                return;
            }
            if (Context.Online.Enabled) ShowMe(board);
            if (board.Top.Count == 0)
            {
                ShowMessage(Texts.Get("leaderboard.online_empty"));
                return;
            }
            HideMessage();
            _onlineTable.SetActive(true);
            _onlineList.Show(board.Top, FindMe(board));
        }

        private int FindMe(OnlineBoard board)
        {
            for (int i = 0; board.MyRank > 0 && i < board.Top.Count; i++)
                if (board.Top[i].Score == board.MyScore && board.Top[i].Name == Context.Online.PlayerName) return i;
            return -1;
        }

        /// <param name="board">Null khi chưa tải xong.</param>
        private void ShowMe(OnlineBoard board)
        {
            string player = Context.Online.PlayerName;
            bool ranked = board != null && board.MyRank > 0;
            _myPanel.SetActive(true);
            _myNameText.text = player.Length > 0 ? Texts.Format("leaderboard.my_name", player) : Texts.Get("leaderboard.no_name");
            _myRankText.text = ranked ? Texts.Format("leaderboard.my_rank", board.MyRank)
                : board != null && player.Length > 0 ? Texts.Get("leaderboard.no_rank") : "";
            _myScoreText.text = ranked ? Texts.Format("leaderboard.my_score", board.MyScore) : "";
            _waitingMessage.SetActive(Context.Online.IsWaiting(ModeId));
        }

        private void ShowMessage(string message, bool canRetry = false)
        {
            _messageText.gameObject.SetActive(true);
            _messageText.text = message;
            _retryButton.gameObject.SetActive(canRetry);
        }

        private void HideMessage()
        {
            _messageText.gameObject.SetActive(false);
            _retryButton.gameObject.SetActive(false);
        }
    }
}
