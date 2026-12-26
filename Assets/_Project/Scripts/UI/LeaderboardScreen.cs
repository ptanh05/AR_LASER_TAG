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
    /// <summary>Mười điểm cao nhất của từng chế độ tính giờ, trên máy này hoặc trên mạng.</summary>
    public sealed class LeaderboardScreen : MenuScreen
    {
        private const int k_OnlineScope = 1;

        [Tooltip("Mỗi thẻ ứng với một chế độ tính giờ trong MatchSettings, theo thứ tự.")]
        [SerializeField] private Button[] _tabs;
        [SerializeField] private TMP_Text[] _tabLabels;
        [SerializeField] private GameObject[] _tabMarks;
        [Tooltip("Hai nút: máy này, trên mạng.")]
        [SerializeField] private ChoiceRow _scopes;

        [Header("Trên máy này")]
        [SerializeField] private GameObject _localTable;
        [SerializeField] private RecordRow[] _rows;

        [Header("Trên mạng")]
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private GameObject _onlineTable;
        [SerializeField] private OnlineRow[] _onlineRows;
        [SerializeField] private GameObject _myPanel;
        [SerializeField] private TMP_Text _myNameText;
        [SerializeField] private TMP_Text _myRankText;
        [SerializeField] private TMP_Text _myScoreText;
        [SerializeField] private GameObject _waitingMessage;

        [Header("Thay cho bảng khi không có gì để hiện")]
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionLabel;
        [SerializeField] private TMP_Text _noteText;

        private readonly List<MatchMode> _modes = new List<MatchMode>();
        private int _tab;
        private int _request;

        /// <summary>Muốn bật bảng xếp hạng trên mạng.</summary>
        public event Action OnlineRequested;

        private string ModeId => _modes[_tab].Id;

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
            _scopes.Setup(new[] { Texts.Get("leaderboard.local"), Texts.Get("leaderboard.online") }, 0);
            _scopes.Changed += _ => Refresh();
            _actionButton.onClick.AddListener(() =>
            {
                if (Context.Online.Enabled) Refresh();
                else OnlineRequested?.Invoke();
            });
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

            if (_scopes.Selected != k_OnlineScope)
            {
                ShowLocal();
                return;
            }
            _noteText.text = Texts.Get("leaderboard.online_note");
            if (!Context.Online.Enabled)
            {
                ShowMessage(Texts.Get("leaderboard.online_off"), Texts.Get("leaderboard.turn_on"));
                return;
            }
            ShowMe(null);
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
                ShowMessage(Texts.Get("leaderboard.failed"), Texts.Get("leaderboard.retry"));
                return;
            }
            ShowMe(board);
            if (board.Top.Count == 0)
            {
                ShowMessage(Texts.Get("leaderboard.online_empty"));
                return;
            }
            HideMessage();
            _onlineTable.SetActive(true);
            for (int i = 0; i < _onlineRows.Length; i++)
            {
                bool used = i < board.Top.Count;
                _onlineRows[i].gameObject.SetActive(used);
                if (!used) continue;
                OnlineEntry entry = board.Top[i];
                bool mine = entry.Score == board.MyScore && entry.Name == Context.Online.PlayerName;
                _onlineRows[i].Show(i + 1, entry, mine, _avatars);
            }
        }

        /// <param name="board">Null khi chưa tải xong.</param>
        private void ShowMe(OnlineBoard board)
        {
            string player = Context.Online.PlayerName;
            bool ranked = board != null && board.MyRank > 0;
            _myPanel.SetActive(true);
            _myNameText.text = player.Length > 0 ? player : Texts.Get("leaderboard.no_name");
            _myRankText.text = ranked ? Texts.Format("leaderboard.my_rank", board.MyRank) : "";
            _myScoreText.text = ranked ? Texts.Format("leaderboard.my_score", board.MyScore) : "";
            _waitingMessage.SetActive(Context.Online.IsWaiting(ModeId));
        }

        private void ShowMessage(string message, string action = null)
        {
            _messageText.gameObject.SetActive(true);
            _messageText.text = message;
            _actionButton.gameObject.SetActive(action != null);
            if (action != null) _actionLabel.text = action;
        }

        private void HideMessage()
        {
            _messageText.gameObject.SetActive(false);
            _actionButton.gameObject.SetActive(false);
        }
    }
}
