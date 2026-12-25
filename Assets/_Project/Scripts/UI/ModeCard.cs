using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Thẻ giới thiệu một chế độ chơi.</summary>
    [DisallowMultipleComponent]
    public sealed class ModeCard : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _bestText;

        public Button Button => _button;

        public void Show(string modeName, string description, string best)
        {
            _nameText.text = modeName;
            _descriptionText.text = description;
            _bestText.text = best;
        }
    }
}
