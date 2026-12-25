using System.Collections.Generic;
using ARLaserTag.Gameplay;
using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Mười điểm cao nhất trên máy này của từng chế độ tính giờ.</summary>
    public sealed class LeaderboardScreen : MenuScreen
    {
        [Tooltip("Mỗi thẻ ứng với một chế độ tính giờ trong MatchSettings, theo thứ tự.")]
        [SerializeField] private Button[] _tabs;
        [SerializeField] private TMP_Text[] _tabLabels;
        [SerializeField] private GameObject[] _tabMarks;
        [SerializeField] private RecordRow[] _rows;
        [SerializeField] private GameObject _header;
        [SerializeField] private GameObject _emptyMessage;

        private readonly List<MatchMode> _modes = new List<MatchMode>();
        private int _tab;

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
        }

        protected override void Refresh()
        {
            List<MatchRecord> records = Context.Player.Records(_modes[_tab].Id);
            for (int i = 0; i < _tabMarks.Length; i++) _tabMarks[i].SetActive(i == _tab);
            _header.SetActive(records.Count > 0);
            _emptyMessage.SetActive(records.Count == 0);
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < records.Count;
                _rows[i].gameObject.SetActive(used);
                if (used) _rows[i].Show(i + 1, records[i], Texts);
            }
        }
    }
}
