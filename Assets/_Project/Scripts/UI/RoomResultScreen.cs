using System.Collections.Generic;
using ARLaserTag.Multiplayer;
using ARLaserTag.Player;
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
        [Tooltip("Màu huy chương đồng, bạc, vàng.")]
        [SerializeField] private Color[] _medalColors =
        {
            new Color(0.87f, 0.56f, 0.32f), new Color(0.8f, 0.86f, 0.92f), new Color(1f, 0.8f, 0.2f)
        };
        [SerializeField] private RankRow[] _rows;
        [SerializeField] private XpStrip _xp;
        [SerializeField] private Button _lobbyButton;
        [SerializeField] private GameObject _waitText;
        [SerializeField] private Button _leaveButton;

        public Button LobbyButton => _lobbyButton;
        public Button LeaveButton => _leaveButton;
        public string Headline => _headlineText.text;
        public IReadOnlyList<RankRow> Rows => _rows;

        public void Show(RoomState state, int mySlot, ProgressReport report)
        {
            _xp.Show(Texts, report);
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
            if (state.Rules.Mode == RoomMode.Survival) ShowMedal(state);
            else
            {
                _headlineText.text = teams ? TeamHeadline(state) : HeadlineFor(state, ranking, mySlot);
                _headlineText.color = state.WinningTeam >= 0 ? _settings.TeamColors[state.WinningTeam] : _headlineColor;
            }
            bool host = mySlot == 0;
            _lobbyButton.gameObject.SetActive(host);
            _waitText.SetActive(!host);
        }

        private void ShowMedal(RoomState state)
        {
            SurvivalMedal medal = _settings.Survival.MedalFor(state.WavesCleared, state.Rules.Waves);
            if (medal == SurvivalMedal.None)
            {
                _headlineText.text = Texts.Get("room_result.no_wave");
                _headlineText.color = _headlineColor;
                return;
            }
            string key = medal switch
            {
                SurvivalMedal.Gold => "room_result.gold",
                SurvivalMedal.Silver => "room_result.silver",
                _ => "room_result.bronze"
            };
            _headlineText.text = Texts.Format(key, state.WavesCleared, state.Rules.Waves);
            _headlineText.color = _medalColors[(int)medal - 1];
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
