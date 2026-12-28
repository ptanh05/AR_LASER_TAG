using ARLaserTag.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Một dòng trong bảng xếp hạng chung.</summary>
    [DisallowMultipleComponent]
    public sealed class OnlineRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private Image _avatar;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _scoreText;
        [Tooltip("Hiện ở dòng của người chơi trên máy này.")]
        [SerializeField] private GameObject _myMark;
        [SerializeField] private Color _firstColor = Color.yellow;
        [SerializeField] private Color _textColor = Color.white;
        [SerializeField] private Color _rankColor = Color.gray;

        public void Show(int rank, OnlineEntry entry, bool mine, AvatarSet avatars)
        {
            _rankText.text = rank.ToString();
            _avatar.sprite = avatars.Get(entry.Avatar);
            _nameText.text = entry.Name;
            _scoreText.text = entry.Score.ToString("N0", TextCatalog.Numbers);
            _myMark.SetActive(mine);
            _rankText.color = rank == 1 ? _firstColor : _rankColor;
            _nameText.color = _scoreText.color = rank == 1 ? _firstColor : _textColor;
        }
    }
}
