using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Soi phần đang hiện của giao diện để tìm lỗi mà mắt thường dễ bỏ sót.</summary>
    internal static class UiInspection
    {
        // 48 dp trên màn hình chuẩn 1920×1080, theo CLAUDE.md.
        private const float k_MinTouchSize = 136f;
        private const float k_TextTolerance = 2f;

        public static List<string> Problems(Component root)
        {
            Canvas.ForceUpdateCanvases();
            var problems = new List<string>();
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(false)) CheckText(text, problems);
            foreach (Selectable control in root.GetComponentsInChildren<Selectable>(false)) CheckTouch(control, problems);
            return problems;
        }

        private static void CheckText(TMP_Text text, List<string> problems)
        {
            // TextMeshPro tự thêm ký tự rỗng này vào ô nhập.
            string content = text.text.Replace("\u200B", "");
            if (string.IsNullOrEmpty(content)) return;

            string where = $"{Path(text.transform)} \"{(content.Length > 40 ? content.Substring(0, 40) + "…" : content)}\"";
            if (content.StartsWith("[")) problems.Add($"{where}: thiếu chữ trong file dịch");

            string drawn = new string(content.Where(c => !char.IsControl(c)).ToArray());
            text.font.HasCharacters(drawn, out List<char> missing);
            if (missing != null && missing.Count > 0) problems.Add($"{where}: phông thiếu {string.Join(" ", missing)}");

            // Ô nhập một dòng tự cuộn theo con trỏ nên chữ dài hơn ô là bình thường.
            TMP_InputField input = text.GetComponentInParent<TMP_InputField>();
            if (input != null && input.textComponent == text && input.lineType == TMP_InputField.LineType.SingleLine) return;

            text.ForceMeshUpdate();
            Vector2 room = text.rectTransform.rect.size, used = text.textBounds.size;
            // Chữ một dòng luôn được phép cao hơn ô một chút vì phông chừa chỗ cho dấu tiếng Việt.
            bool cut = text.isTextOverflowing && text.overflowMode != TextOverflowModes.Overflow;
            bool tooTall = text.textInfo.lineCount > 1 && used.y > room.y + k_TextTolerance;
            if (cut || tooTall || used.x > room.x + k_TextTolerance)
                problems.Add($"{where}: chữ tràn ô, cần {used} mà chỉ có {room}");
        }

        private static void CheckTouch(Selectable control, List<string> problems)
        {
            Vector2 size = ((RectTransform)control.transform).rect.size;
            bool scrolling = control is Scrollbar;
            if (!scrolling && !(control is Slider) && Mathf.Min(size.x, size.y) < k_MinTouchSize - 0.5f)
                problems.Add($"{Path(control.transform)}: vùng chạm {size} nhỏ hơn {k_MinTouchSize}");
            string untouchable = scrolling ? null : Finger.WhyUntouchable(control.transform);
            if (untouchable != null) problems.Add($"{Path(control.transform)}: {untouchable}");
        }

        private static string Path(Transform t) =>
            t.parent == null || t.parent.GetComponent<Canvas>() != null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
