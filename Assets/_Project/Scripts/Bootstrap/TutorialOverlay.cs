using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.Bootstrap
{
    /// <summary>Lời hướng dẫn ở phần trên màn hình, nút Bỏ qua và mũi tên chỉ vào nút cần bấm.</summary>
    [DisallowMultipleComponent]
    public sealed class TutorialOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject _content;
        [SerializeField] private TMP_Text _stepText;
        [SerializeField] private TMP_Text _counterText;
        [SerializeField] private Button _skipButton;

        [Header("Mũi tên chỉ nút, hình gốc chỉ sang phải")]
        [SerializeField] private RectTransform _pointer;
        [Tooltip("Khoảng hở giữa mũi tên và nút.")]
        [SerializeField, Min(0f)] private float _pointerGap = 10f;
        [SerializeField, Min(0.1f)] private float _pulsesPerSecond = 1.4f;
        [Tooltip("Mũi tên thu nhỏ tối đa chừng này phần, để dễ thấy.")]
        [SerializeField, Range(0f, 0.5f)] private float _pulseDepth = 0.25f;

        private readonly Vector3[] _corners = new Vector3[4];

        public event Action SkipRequested;

        private void Awake() => _skipButton.onClick.AddListener(() => SkipRequested?.Invoke());

        public void Show(string text, int step)
        {
            _stepText.text = text;
            _counterText.SetText("{0}/{1}", step, TutorialSteps.DisplayCount);
            HidePointer();
            _content.SetActive(true);
        }

        public void Hide() => _content.SetActive(false);

        /// <summary>Chỉ vào nút từ phía giữa màn hình; tính lại mỗi khung hình vì nút đổi bên theo tay cầm máy.</summary>
        public void PointAt(RectTransform button)
        {
            var parent = (RectTransform)_pointer.parent;
            button.GetWorldCorners(_corners);
            Vector3 min = parent.InverseTransformPoint(_corners[0]);
            Vector3 max = parent.InverseTransformPoint(_corners[2]);
            bool buttonOnRight = min.x + max.x > 2f * parent.rect.center.x;
            float away = _pointer.rect.width * 0.5f + _pointerGap;
            _pointer.localPosition = new Vector3(buttonOnRight ? min.x - away : max.x + away, (min.y + max.y) * 0.5f, 0f);
            _pointer.localRotation = Quaternion.Euler(0f, 0f, buttonOnRight ? 0f : 180f);
            float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * _pulsesPerSecond * 2f * Mathf.PI);
            _pointer.localScale = Vector3.one * (1f - _pulseDepth * wave);
            if (!_pointer.gameObject.activeSelf) _pointer.gameObject.SetActive(true);
        }

        public void HidePointer()
        {
            if (_pointer.gameObject.activeSelf) _pointer.gameObject.SetActive(false);
        }
    }
}
