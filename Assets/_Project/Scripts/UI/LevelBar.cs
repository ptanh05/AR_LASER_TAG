using ARLaserTag.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>Cấp hiện tại, danh hiệu và thanh kinh nghiệm.</summary>
    [DisallowMultipleComponent]
    public sealed class LevelBar : MonoBehaviour
    {
        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private TMP_Text _xpText;
        [SerializeField] private RectTransform _fill;

        [Tooltip("Các hình đổi theo màu của danh hiệu, ví dụ khung ảnh đại diện.")]
        [SerializeField] private Graphic[] _tinted;
        [SerializeField] private Color _plainColor = Color.white;

        public void Show(TextCatalog texts, PlayerProgress progress) => Show(texts, progress.Level, progress.Title);

        public void Show(TextCatalog texts, LevelState level, LevelTitle title)
        {
            _levelText.text = title != null
                ? texts.Format("progress.level_title", level.Level, title.Name)
                : texts.Format("progress.level", level.Level);
            _xpText.text = level.IsMax ? texts.Get("progress.max") : texts.Format("progress.xp", level.Xp, level.NextXp);
            _fill.anchorMax = new Vector2(level.Ratio, 1f);
            foreach (Graphic graphic in _tinted) graphic.color = title?.Color ?? _plainColor;
        }
    }
}
