using TMPro;
using UnityEngine;

namespace ARLaserTag.UI
{
    /// <summary>Một thông số của súng: con số và thanh so sánh với khẩu mạnh nhất.</summary>
    [DisallowMultipleComponent]
    public sealed class StatBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text _valueText;
        [SerializeField] private RectTransform _fill;

        public void Show(string value, float ratio)
        {
            _valueText.text = value;
            _fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
        }
    }
}
