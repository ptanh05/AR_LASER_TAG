using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Trong lúc gõ thì đẩy khung chứa ô nhập lên sát mép trên để bàn phím ảo không che, gõ xong thì trả về chỗ cũ.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class KeyboardLift : MonoBehaviour
    {
        [Tooltip("Khung được đẩy lên, nằm trực tiếp trong màn hình.")]
        [SerializeField] private Image _panel;
        [Tooltip("Khoảng trống phía trên ô nhập, đủ cho nhãn của ô.")]
        [SerializeField, Min(0f)] private float _spaceAbove = 70f;
        [Tooltip("Android có thể đóng bàn phím trước rồi mới báo nút Back; trong khoảng này Back vẫn được coi là để đóng bàn phím.")]
        [SerializeField, Min(0f)] private float _backGraceSeconds = 0.3f;

        private TMP_InputField _input;
        private Vector2 _restPosition;
        private Color _restColor;
        private float _endedAt = float.NegativeInfinity;

        /// <summary>Khung đang được đẩy lên.</summary>
        public bool IsLifted { get; private set; }

        /// <summary>Đóng bàn phím và giữ nguyên chữ đã gõ.</summary>
        /// <returns>False nếu người chơi không gõ gì, nút Back khi đó mang nghĩa bình thường.</returns>
        public bool TryClose()
        {
            if (!IsLifted && Time.unscaledTime - _endedAt > _backGraceSeconds) return false;
            _input.DeactivateInputField();
            return true;
        }

        private void Awake()
        {
            _input = GetComponent<TMP_InputField>();
            _restPosition = _panel.rectTransform.anchoredPosition;
            _restColor = _panel.color;
        }

        private void Update()
        {
            if (_input.isFocused == IsLifted) return;
            if (IsLifted) Lower();
            else Lift();
        }

        private void OnDisable()
        {
            if (IsLifted) Lower();
        }

        private void Lift()
        {
            IsLifted = true;
            var area = (RectTransform)_panel.transform.parent;
            var box = (RectTransform)_input.transform;
            float top = area.InverseTransformPoint(box.TransformPoint(box.rect.max)).y;
            _panel.rectTransform.anchoredPosition =
                _restPosition + new Vector2(0f, Mathf.Max(0f, area.rect.yMax - _spaceAbove - top));
            // Khung đang đè lên tiêu đề nên phải kín, không thì chữ phía sau lộ ra.
            _panel.color = new Color(_restColor.r, _restColor.g, _restColor.b, 1f);
        }

        private void Lower()
        {
            IsLifted = false;
            _endedAt = Time.unscaledTime;
            _panel.rectTransform.anchoredPosition = _restPosition;
            _panel.color = _restColor;
        }
    }
}
