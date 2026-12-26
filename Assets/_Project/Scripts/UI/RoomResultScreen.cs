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
        [SerializeField] private MultiplayerSettings _settings;
        [SerializeField] private TMP_Text _headlineText;
        [SerializeField] private Color _headlineColor = new Color(1f, 0.54f, 0f);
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
            bool teams = state.Rules.Mode == RoomMode.Teams;
            for (int i = 0; i < _rows.Length; i++)
            {
                bool used = i < ranking.Count;
                _rows[i].gameObject.SetActive(used);
                if (used)
                    _rows[i].Show(ranking[i], state.RankOf(ranking[i]), ranking[i].Slot == mySlot, Texts,
                        teams ? _settings.TeamColors[ranking[i].Team] : (Color?)null);
            }
            _headlineText.text = teams ? TeamHeadline(state) : HeadlineFor(state, ranking, mySlot);
            _headlineText.color = state.WinningTeam >= 0 ? _settings.TeamColors[state.WinningTeam] : _headlineColor;
            bool host = mySlot == 0;
            _lobbyButton.gameObject.SetActive(host);
            _waitText.SetActive(!host);
        }

        private string TeamHeadline(RoomState state)
        {
            int first = state.TeamScore(0), second = state.TeamScore(1);
            // Điểm đội thắng đứng trước cho khớp với tên đội.
            return state.WinningTeam < 0 ? Texts.Format("room_result.team_draw", first, second)
                : Texts.Format("room_result.team_win", RoomTexts.TeamNameUpper(Texts, state.WinningTeam),
                    state.WinningTeam == 0 ? first : second, state.WinningTeam == 0 ? second : first);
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
