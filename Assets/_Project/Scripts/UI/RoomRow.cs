using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một phòng tìm thấy trong mạng Wi-Fi.</summary>
    [DisallowMultipleComponent]
    public sealed class RoomRow : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _statusText;

        public Button Button => _button;

        public void Show(RoomNotice room, string version, TextCatalog texts)
        {
            bool full = room.Players >= room.MaxPlayers;
            bool sameVersion = room.Version == version;
            _nameText.text = texts.Format("join.room_of", room.HostName);
            _statusText.text = !sameVersion ? texts.Get("join.other_version")
                : !room.InLobby ? texts.Get("join.in_match")
                : full ? texts.Get("join.full")
                : texts.Format("join.players", room.Players, room.MaxPlayers, RoomTexts.ModeName(texts, room.Mode));
            _button.interactable = sameVersion && room.InLobby && !full;
        }
    }
}
