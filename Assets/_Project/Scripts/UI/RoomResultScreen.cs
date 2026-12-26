using System.Collections.Generic;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Bảng kết quả trận nhiều người, theo đúng số liệu chủ phòng gửi.</summary>
    public sealed class RoomResultScreen : MenuScreen
    {
        [SerializeField] private TMP_Text _headlineText;
        [SerializeField] private RankRow[] _rows;
        [SerializeField] private Button _lobbyButton;
        [SerializeField] private GameObject _waitText;
        [SerializeField] private Button _leaveButton;

        public Button LobbyButton => _lobbyButton;
        public Button LeaveButton => _leaveButton;
        public string Headline => _headlineText.text;
        public IReadOnlyList<RankRow> Rows => _rows;

        public void Show(RoomState state, int mySlot)
        {
            List<RoomPlayer> ranking = state.Ranking();
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < ranking.Count;
                _rows[i].gameObject.SetActive(used);
                if (used) _rows[i].Show(ranking[i], state.RankOf(ranking[i]), ranking[i].Slot == mySlot, Texts);
            }
            _headlineText.text = HeadlineFor(state, ranking, mySlot);
            bool host = mySlot == 0;
            _lobbyButton.gameObject.SetActive(host);
            _waitText.SetActive(!host);
        }

        private string HeadlineFor(RoomState state, List<RoomPlayer> ranking, int mySlot)
        {
            // Bằng cả số lần hạ lẫn số lần bị hạ thì hòa.
            if (ranking.Count > 1 && state.RankOf(ranking[1]) == 1) return Texts.Get("room_result.draw");
            return ranking[0].Slot == mySlot
                ? Texts.Get("room_result.win")
                : Texts.Format("room_result.winner", ranking[0].Name);
        }
    }
}
