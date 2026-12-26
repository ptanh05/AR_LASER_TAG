using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một dòng của bảng kết quả trận nhiều người.</summary>
    [DisallowMultipleComponent]
    public sealed class RankRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private Image _avatar;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _deathsText;
        [SerializeField] private GameObject _mark;
        [SerializeField] private Image _teamStripe;

        /// <param name="teamColor">null là không chia đội.</param>
        public void Show(RoomPlayer player, int rank, bool isMe, TextCatalog texts, Color? teamColor)
        {
            _rankText.SetText("{0}", rank);
            _avatar.sprite = _avatars.Get(player.Avatar);
            _nameText.text = player.Left ? texts.Format("room_result.left", player.Name) : player.Name;
            _teamStripe.gameObject.SetActive(teamColor.HasValue);
            if (teamColor.HasValue)
            {
                _teamStripe.color = teamColor.Value;
                _nameText.text = texts.Format("room_result.in_team", _nameText.text, RoomTexts.TeamName(texts, player.Team));
            }
            _killsText.SetText("{0}", player.Kills);
            _deathsText.SetText("{0}", player.Deaths);
            _mark.SetActive(isMe);
        }
    }
}
