using ARLaserTag.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Ô bấm được, hiện ảnh và tên một khẩu súng.</summary>
    [DisallowMultipleComponent]
    public sealed class WeaponCell : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _badgeText;
        [SerializeField] private GameObject _selectedMark;

        public Button Button => _button;

        /// <param name="badge">Chữ nhỏ ở góc ô; null để ẩn.</param>
        public void Show(WeaponDefinition weapon, string badge, bool selected)
        {
            _icon.sprite = weapon.Icon;
            _nameText.text = weapon.DisplayName;
            _badgeText.gameObject.SetActive(badge != null);
            if (badge != null) _badgeText.text = badge;
            _selectedMark.SetActive(selected);
        }
    }
}
