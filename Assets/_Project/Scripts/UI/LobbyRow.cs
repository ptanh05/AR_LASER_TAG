using ARLaserTag.Multiplayer;
using ARLaserTag.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một người trong phòng chờ, hoặc một chỗ còn trống.</summary>
    [DisallowMultipleComponent]
    public sealed class LobbyRow : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private GameObject _empty;
        [SerializeField] private AvatarSet _avatars;
        [SerializeField] private Image _avatar;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Color _waitingColor = new Color(1f, 0.54f, 0f);
        [SerializeField] private Color _readyColor = Color.cyan;
        [SerializeField] private Image _primary;
        [SerializeField] private Image _secondary;
        [SerializeField] private GameObject _mark;
        [SerializeField] private Image _teamStripe;

        public string Status => _statusText.text;

        /// <param name="player">null là chỗ trống.</param>
        /// <param name="teamColor">null là không chia đội.</param>
        public void Show(RoomPlayer player, bool isMe, WeaponSettings weapons, TextCatalog texts, Color? teamColor)
        {
            _content.SetActive(player != null);
            _empty.SetActive(player == null);
            _mark.SetActive(player != null && isMe);
            if (player == null) return;

            _avatar.sprite = _avatars.Get(player.Avatar);
            _nameText.text = isMe ? texts.Format("lobby.me", player.Name) : player.Name;
            _primary.sprite = weapons.Weapons[player.Primary].Icon;
            _secondary.sprite = weapons.Weapons[player.Secondary].Icon;

            bool ready = player.Calibrated && (player.IsHost || player.Ready);
            string status = texts.Get(!player.Calibrated ? "lobby.not_calibrated" : ready ? "lobby.ready" : "lobby.not_ready");
            _statusText.text = player.IsHost ? texts.Format("lobby.host", status) : status;
            _teamStripe.gameObject.SetActive(teamColor.HasValue);
            if (teamColor.HasValue)
            {
                _teamStripe.color = teamColor.Value;
                _statusText.text = texts.Format("lobby.in_team", RoomTexts.TeamName(texts, player.Team), _statusText.text);
            }
            _statusText.color = ready ? _readyColor : _waitingColor;
        }
    }
}
